using Godot;
using System;

public partial class GameAudio
{
    private const int Rate = 22050;
    private AudioStreamPlayer _score, _drums, _lead, _wind, _motor;
    private AudioEffectReverb _musicRoom;
    private float _phrase;
    private int _sector = -1;
    private readonly int[] _roots = { 38, 41, 36, 40, 35, 39 };

    private void PrepareMusic()
    {
        if (!_playback) return;
        int music = AudioServer.GetBusIndex("Music");
        // Focus the direct song like a nearby radio. Keep the bass notes,
        // roll off the cymbals, then let the room spread out around it.
        AudioServer.AddBusEffect(music, new AudioEffectStereoEnhance
            { PanPullout = .42f, TimePulloutMs = 0, Surround = 0 });
        AudioServer.AddBusEffect(music, new AudioEffectLowShelfFilter
            { CutoffHz = 180, Gain = .75f, Resonance = .5f, Db = AudioEffectFilter.FilterDB.Filter6Db });
        AudioServer.AddBusEffect(music, new AudioEffectLowPassFilter
            { CutoffHz = 3400, Resonance = .5f, Db = AudioEffectFilter.FilterDB.Filter6Db });
        _musicRoom = new AudioEffectReverb
        {
            Dry = .94f, Wet = 0, RoomSize = .30f, Damping = .28f,
            Hipass = .035f, Spread = .7f, PredelayFeedback = 0
        };
        AudioServer.AddBusEffect(music, _musicRoom);
    }

    private void SetMusicRoom(bool active)
    {
        if (_musicRoom == null) return;
        // Follow Reverb & echo and its preset trim, keeping the whole song
        // on Music so the SFX fader and biome echoes never affect it.
        _musicRoom.Wet = active && !AudioServer.IsBusMute(_reflectionBus)
            ? .25f * AudioServer.GetBusVolumeLinear(_reflectionBus) : 0;
    }

    // All stems wrap on a bar boundary. Generate once per sector, never on a hit.
    private static AudioStreamWav Loop(int count, Func<int,double> sample)
    {
        var bytes = new byte[2*count];
        for (int i=0;i<count;i++)
        {
            short value = (short)(Math.Clamp(sample(i),-1,1)*30000);
            bytes[2*i] = (byte)value;
            bytes[2*i+1] = (byte)(value >> 8);
        }
        return new AudioStreamWav { MixRate = Rate, Format = AudioStreamWav.FormatEnum.Format16Bits,
            Data = bytes, LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopEnd = count };
    }

    private AudioStreamPlayer Stem(string name, string bus)
    {
        var voice = new AudioStreamPlayer { Name = name, Bus = bus, VolumeDb = -60 };
        AddChild(voice);
        return voice;
    }

    internal void StartScore(int sector, bool ship)
    {
        if (!_playback) return;
        SetMusicRoom(true);
        _missionSector = ship ? -1 : sector;
        _lift = _phrase = 0;
        if (!ship)
        {
            PrepareRadio();
            if (RadioEnabled && PlayRecord()) return;
        }
        StartSynth(sector, ship);
    }

    private void StartSynth(int sector, bool ship)
    {
        if (_score == null)
        {
            _score = Stem("Orbit","Music");
            _drums = Stem("Pulse","Music");
            _lead = Stem("Rail","Music");
        }
        if (_sector != sector)
        {
            _sector = sector;
            int step = Rate*30/(104+sector*4);
            int[] chords = { 0,0,-5,-5,3,3,-2,-2,0,0,7,7,3,-5,-2,-2 };
            int[] melody = { 12,19,24,15,22,19,27,24,12,15,22,19,24,27,19,15 };
            double Tone(int note,double t) => Math.Sin(Math.Tau*440*Math.Pow(2,(note-69)/12d)*t);
            _score.Stream = Loop(step*128,i =>
            {
                int n = i/step;
                double t = (i%step)/(double)Rate;
                double env = Math.Min(1,t*180)*Math.Exp(-13*t)*Math.Min(1,(step-i%step)/120d);
                int bass = _roots[sector]+chords[n/8];
                int top = bass+melody[(n+sector*3+n/16)%16];
                return env*((n%8 is 0 or 3 or 4 or 6 ? .52*Tone(bass,t)+.12*Tone(bass+12,t) : 0)
                    + (n%8 is 1 or 4 or 7 ? .28*Tone(top,t)+.09*Tone(top+12,t) : 0));
            });
            var percussion = new Random(731);
            _drums.Stream = Loop(step*32,i =>
            {
                int n = i/step;
                double t = (i%step)/(double)Rate;
                double noise = percussion.NextDouble()-.5;
                double kick = n%8 is 0 or 3 or 5 ? .78*Math.Sin(Math.Tau*(48*t+2*(1-Math.Exp(-35*t))))*Math.Exp(-19*t) : 0;
                return kick + noise*(n%4 == 2 ? .65*Math.Exp(-29*t) : .21*Math.Exp(-95*t));
            });
            // Answer the original melody on the empty eighths. The lead runs
            // silently between combos so the next entrance stays on the beat.
            _lead.Stream = Loop(step*128,i =>
            {
                int n = i/step;
                if (n%8 is not (2 or 3 or 5 or 6)) return 0;
                double t = (i%step)/(double)Rate;
                double env = Math.Min(1,t*94)*Math.Exp(-9*t)*Math.Min(1,(step-i%step)/180d);
                int note = _roots[sector]+chords[n/8]+melody[(15-n%16+sector)%16]+12;
                return env*(.38*Tone(note,t)+.08*Tone(note+12,t));
            });
        }
        foreach (var voice in new[] { _score,_drums,_lead })
            if (!voice.Playing) voice.Play();
        _lead.VolumeDb = -60;
        _score.VolumeDb = ship ? -22 : -16;
        _drums.VolumeDb = ship ? -60 : -19;
        if (ship) Blend(_ship, -22, 1);
    }

    private float _lift;
    internal void Chain(int tricks)
    {
        _lift = Mathf.Max(_lift,Mathf.Min(4,tricks));
        _phrase = Mathf.Max(_phrase,1.2f);
    }
    internal void Landed(int tricks, bool perfect)
    {
        Chain(tricks+(perfect ? 1 : 0));
        _phrase = Mathf.Max(_phrase,1+tricks+(perfect ? 2 : 0));
    }

    internal void RideSound(PlayerController rider, bool boss, bool danger, float waveDistance, float dt)
    {
        if (!_playback || _missionSector < 0) return;
        float speed = Mathf.Clamp(Mathf.Abs(rider.Velocity.X)/360,0,1);
        float k = 1-Mathf.Exp(-6*dt);
        BoardSound(rider,dt);
        float wave = 1 - Mathf.SmoothStep(0,1200,waveDistance);
        Blend(_wave, wave > 0 && !rider.IsDead ? -30+wave*20 : -70,k,.74f+wave*.53f);
        _phrase = rider.IsDead ? 0 : Mathf.Max(0,_phrase-dt);
        if (_phrase<=0) _lift = 0;
        if (rider.IsGrinding && speed > .25f) _phrase = Mathf.Max(_phrase,1);
        if (_onAir) return;
        float momentum = 4*rider.MomentumFraction;
        if (momentum>0) Chain(Mathf.CeilToInt(momentum));
        _score.VolumeDb = Mathf.Lerp(_score.VolumeDb,-16-_duck,k);
        _lead.VolumeDb = Mathf.Lerp(_lead.VolumeDb,(_phrase > 0 ? -21+_lift*2 : boss ? -26 : -60)-_duck,k);
        _drums.VolumeDb = Mathf.Lerp(_drums.VolumeDb,(boss ? -11 : danger ? -14 : -23+speed*4+momentum)-_duck,k);
        _lead.PitchScale = _score.PitchScale = _drums.PitchScale =
            Mathf.Lerp(_score.PitchScale,boss ? 1.125f : danger ? 1.06f : 1,k);
    }

    private void StopSynth()
    {
        if (_score == null) return;
        _score.Stop();
        _lead.Stop();
        _drums.Stop();
        _lead.PitchScale = _score.PitchScale = _drums.PitchScale = 1;
    }

    internal void StopScore()
    {
        if (!_playback) return;
        SetMusicRoom(false);
        _missionSector = -1;
        StopRadio();
        StopSynth();
        StopRide();
        _ship.Stop();
        foreach (var (cue, effect) in _effects)
        {
            effect.Next = 0;
            if (effect.UI || cue == Cue.Extract) continue;
            foreach (var voice in effect.Takes) voice.Stop();
        }
    }
}
