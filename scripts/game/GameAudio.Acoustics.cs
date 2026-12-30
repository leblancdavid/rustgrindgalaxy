using Godot;

public partial class GameAudio
{
    // Near and Far are linear reflection gains. Crossfade fixed delay taps:
    // moving a delay head during a jump would bend its pitch or click.
    private readonly record struct Room(float Near, float Far, float Size, float Wet, float CutoffHz)
    {
        public Room Blend(Room b, float t) => new(
            Mathf.Lerp(Near, b.Near, t), Mathf.Lerp(Far, b.Far, t), Mathf.Lerp(Size, b.Size, t),
            Mathf.Lerp(Wet, b.Wet, t), Mathf.Lerp(CutoffHz, b.CutoffHz, t));
    }

    private static Room Acoustics(Biome zone) => MissionRoute.Habitat(zone) switch
    {
        //                         Near   Far    Size  Wet   Low-pass
        Biome.Industrial => new(.23f, .055f, .24f, .33f, 7200),
        Biome.Station    => new(.31f, .105f, .53f, .47f, 6400),
        Biome.Jungle     => new(.09f, .022f, .16f, .28f, 2300),
        Biome.Hills      => new(.04f, .012f, .08f, .16f, 3800),
        Biome.Desert     => new(.025f,.008f, .06f, .12f, 3100),
        Biome.Mountain   => new(.07f, .245f, .37f, .18f, 4600),
        Biome.Underwater => new(.17f, .045f, .55f, .84f, 1200),
        Biome.Caves      => new(.32f, .225f, .72f, .63f, 4100),
        Biome.Ruins      => new(.19f, .14f,  .48f, .48f, 5200),
        Biome.City       => new(.16f, .07f,  .23f, .28f, 5900),
        Biome.Asteroid   => new(.01f, .002f, .04f, .06f, 1900),
        Biome.Barrens    => new(.05f, .125f, .48f, .15f, 3600),
        Biome.Outpost    => new(.17f, .045f, .29f, .25f, 5200),
        Biome.Hangar     => new(.23f, .18f,  .75f, .52f, 5700),
        Biome.GunDeck    => new(.34f, .08f,  .28f, .46f, 6700),
        Biome.Reactor    => new(.38f, .21f,  .52f, .62f, 4200),
        _ => default
    };

    private Room _room;
    private int _reflectionBus;
    private AudioStreamPlayer _reflections;
    private AudioEffectLowPassFilter _tone;
    private AudioEffectDelay _echo;
    private AudioEffectReverb _reverb;

    private void PrepareReflections()
    {
        _reflectionBus = AudioServer.GetBusIndex(GameSettings.ReflectionsBus);
        AudioServer.SetBusSend(_reflectionBus, "SFX");
        if (!_playback) return;
        _reflections = Stem("Reflections", GameSettings.ReflectionsBus);
        _reflections.Stream = new AudioStreamPolyphonic { Polyphony = 12 };
        _reflections.VolumeDb = 0;

        // One shared, fully wet return. Filter the reflections only. The first
        // audible sample here is 47 ms late, so the direct sound never doubles.
        _tone = new AudioEffectLowPassFilter { Resonance = .7f };
        _echo = new AudioEffectDelay
        {
            Dry = 0, FeedbackActive = false,
            Tap1Active = true, Tap1DelayMs = 47, Tap1Pan = -.27f,
            Tap2Active = true, Tap2DelayMs = 191, Tap2Pan = .38f
        };
        _reverb = new AudioEffectReverb { Dry = 0, Wet = 0, PredelayFeedback = 0, Spread = 1 };
        AudioServer.AddBusEffect(_reflectionBus, new AudioEffectHighPassFilter { CutoffHz = 155, Resonance = .7f });
        AudioServer.AddBusEffect(_reflectionBus, _tone);
        AudioServer.AddBusEffect(_reflectionBus, _echo);
        AudioServer.AddBusEffect(_reflectionBus, _reverb);
    }

    private void Reflect(Cue cue, AudioStreamPlayer voice)
    {
        if (_room == default) return;
        // Keep timing cues, shield and hull feedback, pickups and radio dry.
        float send = cue switch
        {
            Cue.Jump or Cue.Land or Cue.Grind or Cue.Snap or Cue.Crash or Cue.Spring or
                Cue.Blast or Cue.Press or Cue.Break or Cue.Ultimate => 0,
            Cue.Hit or Cue.Crack or Cue.MortarBurst or Cue.Crate or Cue.Quartz or Cue.Boost or Cue.PulseHit => -3,
            Cue.Shot or Cue.Catch or Cue.Leave or Cue.Snarl or Cue.Sputter => -6,
            _ when IsWeapon(cue) => -8,
            _ => -80
        };
        if (send <= -80 || AudioServer.IsBusMute(_reflectionBus)) return;
        if (!_reflections.Playing) _reflections.Play();
        var playback = (AudioStreamPlaybackPolyphonic)_reflections.GetStreamPlayback();
        playback.PlayStream(voice.Stream, 0, voice.VolumeDb + send, voice.PitchScale);
    }

    private static Room LocalRoom(Room open, LevelTile tile, PlayerController rider)
    {
        var p = rider.Position - tile.Position;
        var spans = tile.FloorSegments;
        if (spans == null || spans.Length == 0) return open;
        if (tile is PassageTile passage)
        {
            if (passage.HasField || passage.Kind is Passage.ZeroG or Passage.Rapids or Passage.PowderFalls) return open;
            var lip = spans[0];
            if (passage.Kind == Passage.Hatch)
            {
                // The upper route passes over the same X coordinates as the tunnel.
                float depth = Mathf.SmoothStep(lip.EndY+12, spans[1].StartY-25, p.Y);
                return open.Blend(new(.39f,.16f,.48f,.78f,3100), depth);
            }
            if (passage.Kind == Passage.Falls || (passage.BigDrop && p.X > passage.Lip.EndX))
            {
                var pool = passage.Basin;
                float basin = Mathf.SmoothStep(passage.Lip.EndY, pool.StartY, p.Y)
                    * (1-Mathf.SmoothStep(pool.EndX, pool.EndX+160,p.X));
                return open.Blend(new(.18f,.26f,.69f,.52f,3900), basin);
            }
            float shaft = 1-Mathf.SmoothStep(70,245,Mathf.Abs(p.X-lip.EndX));
            return open.Blend(new(.31f,.13f,.51f,.57f,5300), shaft);
        }
        if (spans.Length == 3 && tile.HasNode("UpperPlatform"))
        {
            var slab = spans[1];
            float inside = Mathf.SmoothStep(0,65,Mathf.Min(p.X-slab.StartX, slab.EndX-p.X));
            if (p.Y > slab.StartY+10)
                return open.Blend(new(.37f,.04f,.22f,.42f,4100), inside);
            return open.Blend(new(.08f,.13f,.32f,.18f,6300), inside);
        }
        bool exposed = rider.OnSuspension;
        for (int i=1; !exposed && i<spans.Length; i++)
            exposed = p.X > spans[i-1].EndX && p.X < spans[i].StartX;
        return exposed ? open.Blend(new(.035f,.18f,.34f,.14f,4900),.7f) : open;
    }

    // In station order: furnace, padded bench, bridge, scanner and cargo bay.
    private static readonly Room[] DeckRooms =
    [
        new(.26f,.07f,.35f,.4f,3500), new(.14f,.025f,.18f,.21f,2700),
        new(.21f,.06f,.33f,.3f,5900), new(.29f,.045f,.27f,.37f,4900),
        new(.28f,.16f,.62f,.55f,4600)
    ];

    internal void DeckAcoustics(float bay, float dt)
    {
        int i = Mathf.FloorToInt(bay);
        UpdateReflections(DeckRooms[i].Blend(DeckRooms[Mathf.Min(i+1,DeckRooms.Length-1)],bay-i), dt);
    }

    private void UpdateReflections(Room target, float dt)
    {
        // The spatial blend handles ordinary travel. Also ease abrupt moves
        // across the map, such as a respawn or a return from the locked gate.
        _room = _room == default ? target : _room.Blend(target, 1 - Mathf.Exp(-9*dt));
        _tone.CutoffHz = _room.CutoffHz;
        _echo.Tap1LevelDb = Mathf.LinearToDb(_room.Near);
        _echo.Tap2LevelDb = Mathf.LinearToDb(_room.Far);
        _reverb.RoomSize = _room.Size;
        float level = Mathf.DbToLinear(-_duck);
        _reverb.Dry = level;
        _reverb.Wet = level * _room.Wet;
    }

    // Bus effects continue to mix buffered samples while the tree is paused.
    // Inventory pauses ride sounds separately and keeps the music playing.
    public override void _Notification(int what)
    {
        if (what == NotificationPaused)
        {
            if (_reverb != null) SilenceReflections();
            SetMusicRoom(false);
        }
        else if (what == NotificationUnpaused) SetMusicRoom(true);
    }

    private void SilenceReflections() => _reverb.Dry = _reverb.Wet = 0;

    private void StopReflections()
    {
        if (!_playback) return;
        _room = default;
        _reflections.Stop();
        SilenceReflections();
    }
}
