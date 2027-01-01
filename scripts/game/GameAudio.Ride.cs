using Godot;
using System;
using System.Collections.Generic;
using Surface = GrindRail.Surface;

public partial class GameAudio
{
    private readonly List<AudioStreamPlayer> _layers = new();
    private AudioStreamPlayer[] _rails, _regions, _warnings;
    private AudioStreamPlayer _ship, _rain, _current, _wave, _charger, _flame, _prism, _overdrive, _turbulence;
    private AudioStreamPlayer _strain, _coils, _unsteady, _rattle;
    private readonly AudioEffectPanner _gust = new();
    private float _beam, _torch, _duck, _speed, _chatter, _chargeHold, _railHold;
    private bool _charged;

    // Share the existing recordings. Each biome still has its own reflections.
    private static Biome Soundscape(Biome zone) => zone switch
    {
        Biome.Asteroid => Biome.Caves, Biome.Barrens => Biome.Desert,
        Biome.Outpost or Biome.GunDeck => Biome.Industrial,
        Biome.Hangar or Biome.Reactor => Biome.Station,
        _ => MissionRoute.Habitat(zone)
    };

    private void PrepareLayers()
    {
        AudioStreamPlayer Layer(string name, string bus = "SFX")
        {
            var stream = GD.Load<AudioStreamOggVorbis>($"{Folder}{name}.ogg");
            stream.Loop = true;
            var voice = Stem(name, bus);
            voice.Stream = stream;
            _layers.Add(voice);
            return voice;
        }
        int gust = AddBus("Wind");
        AudioServer.SetBusSend(gust, "Ambience");
        AudioServer.AddBusEffect(gust, _gust);
        _wind = Layer("Air", "Wind");
        _turbulence = Layer("Turbulence", "Ambience");
        _ship = Layer("Ship", "Ambience");
        _rain = Layer("Rain", "Ambience");
        _current = Stem("Current","Ambience");
        _current.Stream = _rain.Stream;
        _layers.Add(_current);
        _regions = Array.ConvertAll(Array.FindAll(Enum.GetValues<Biome>(), z => Soundscape(z)==z),
            z => Layer(z.ToString(), "Ambience"));
        _motor = Layer("Board", GameSettings.BoardBus);
        _strain = Layer("Strain", GameSettings.BoardBus);
        _coils = Layer("Coils", GameSettings.BoardBus);
        _unsteady = Layer("Unsteady", GameSettings.BoardBus);
        _rattle = Layer("Rattle", GameSettings.BoardBus);
        _overdrive = Layer("Overdrive", GameSettings.BoardBus);
        _charger = Layer("Charge", GameSettings.BoardBus);
        _wave = Layer("Wave");
        _prism = Layer("Beam");
        _flame = Layer("Torch");
        _rails = [Layer("Steel", GameSettings.BoardBus), Layer("Chain", GameSettings.BoardBus),
            Layer("Fiber", GameSettings.BoardBus), Layer("Stone", GameSettings.BoardBus)];
        _warnings = [Layer("Warning"), Layer("Whistle"), Layer("Roots"), Layer("Lens"), Layer("Hollow")];
    }

    internal void Touchdown(PlayerController rider, float impact)
    {
        Biome zone = Biome.Station;
        bool splash = false;
        if (rider.GetParent() is World world)
        {
            var tiles = world.ActiveLevel.TileGenerator.ActiveTiles;
            int index = world.SegmentIndex;
            var tile = tiles[index];
            splash = tile is PassageTile { Surface:FlowSurface.Water } pool && pool.OnSurface(rider.Position);
            zone = tile.Transition && index > 0 && rider.Position.X - tile.Position.X < MissionRoute.Width/2
                ? tiles[index-1].Zone : tile.Zone;
        }
        var cue = splash ? Cue.LandReef : zone switch
        {
            Biome.Jungle or Biome.Hills => Cue.LandLeaf,
            Biome.Mountain or Biome.IceFjord => Cue.LandSnow,
            Biome.Underwater => Cue.LandReef,
            Biome.Desert or Biome.SunDunes => Cue.LandSand,
            Biome.Caldera or Biome.Abyss => Cue.LandRock,
            Biome.Wildwood => Cue.LandLeaf,
            Biome.Ruins or Biome.Caves or Biome.Asteroid or Biome.Barrens => Cue.LandRock,
            _ => Cue.Land
        };
        Play(cue, -9 + 9*impact, 1.15f - .22f*impact);
        if (impact>.58f && !_press)
        {
            float weight = Mathf.SmoothStep(.58f,1,impact);
            Play(Cue.Suspension,-12*(1-weight)-(splash || cue is Cue.LandSnow or Cue.LandSand ? 4 : 0),1.13f-.19f*weight);
        }
    }

    internal void RailJoint(Surface finish, float velocity)
    {
        if (_press) return;
        float speed = Mathf.Clamp(Mathf.Abs(velocity)/400, 0, 1);
        bool soft = finish is Surface.Vine or Surface.Rope or Surface.Timber;
        float pitch = finish switch
        {
            Surface.Chain or Surface.Cable => 1.18f,
            Surface.Stone or Surface.Wall or Surface.Geode or Surface.IceShelf or Surface.Spine => .74f,
            _ => 1
        };
        Play(soft ? Cue.JointSoft : Cue.Joint, -7 + 7*speed, pitch*(.9f + .22f*speed));
    }

    internal void NearMiss(Vector2 closest, Vector2 relativeVelocity)
    {
        if (_press) return;
        float pitch = .83f + .37f*Mathf.Clamp(relativeVelocity.Length()/600, 0, 1);
        // Pan toward the exit. For a nearly vertical drop, use the side it passed on.
        float side = Mathf.Abs(relativeVelocity.Normalized().X) > .35f ? relativeVelocity.X : closest.X;
        Play(Cue.Whiz, -8*Mathf.SmoothStep(21, 52, closest.Length()), pitch, Mathf.Sign(side)*90);
    }

    // Blend amplitudes instead of decibels so a short contact is audible right away.
    // Stop silent Vorbis decoders, including the previous region after a crossfade.
    private static void Blend(AudioStreamPlayer voice, float db, float k, float pitch = 1)
    {
        bool silent = db <= -60;
        if (!voice.Playing)
        {
            if (silent) return;
            voice.VolumeDb = -72;
            voice.PitchScale = pitch;
            voice.Play();
        }
        float level = Mathf.Lerp(voice.VolumeLinear, silent ? 0 : Mathf.DbToLinear(db), k);
        if (silent && level < .0008f) { voice.Stop(); return; }
        voice.VolumeLinear = level;
        voice.PitchScale = Mathf.Lerp(voice.PitchScale, pitch, k);
    }

    internal void BoardSound(PlayerController rider, float dt)
    {
        if (!_playback) return;
        bool riding = !rider.IsDead && !rider.IsRecovering;
        bool rail = riding && rider.IsGrinding;
        float speed = riding ? Mathf.Clamp((rail ? rider.Velocity.Length() : Mathf.Abs(rider.Velocity.X)) / 360, 0, 1) : 0;
        float charge = riding ? rider.JumpCharge : 0;
        float k = 1 - Mathf.Exp(-16*dt);
        _speed = Mathf.Lerp(_speed, speed, k);
        float drive = rider.OverclockActive ? 1 : _speed;
        float motorDb = -29 + drive*13 - (rail || !rider.IsOnFloor() ? 6 : 0) - _duck;
        float tuning = rider.DriveTuning;
        // Practice can swap boards mid-ride. Ease down by up to one semitone
        // at full speed, keeping idle pitch and motor level unchanged.
        float board = (rider.Loadout?.GetModule(ModuleType.Board)?.Level ?? 0) / (float)RiderGear.MaxLevel;
        float pitch = .78f + drive*(.94f - .1f*tuning) + charge*.24f;
        Blend(_motor, riding ? motorDb - tuning : -70, k, pitch*(1 - .056f*board*drive));
        float motion = Mathf.SmoothStep(.07f, .55f, speed);
        float rise = rail || rider.IsWallRiding ? -rider.Velocity.Y : rider.IsOnFloor() ? -rider.GetRealVelocity().Y : 0;
        float climb = motion * Mathf.SmoothStep(12, 155, rise);
        Blend(_strain, climb > .01f ? -22 + Mathf.LinearToDb(climb) - _duck : -70, k, .86f + drive*.42f);
        bool magnetic = rail && rider.StickyGrind;
        Blend(_coils, magnetic ? -19 - _duck : tuning*motion > .01f ? -25 + Mathf.LinearToDb(motion*Mathf.Sqrt(tuning)) - _duck : -70,
            k, magnetic ? .82f+.35f*drive+.38f*_railHold+.18f*charge : .8f + .39f*drive + .16f*tuning);
        bool damaged = riding && rider.Life <= rider.Capacity*.25f && !_press;
        Blend(_rattle, damaged && motion > .01f ? -27 + Mathf.LinearToDb(motion) - _duck : -70, k, .73f + .55f*drive);
        Blend(_overdrive, riding && rider.OverclockActive ? -18 - _duck : -70, k, .94f + .32f*_speed);
        // Keep the attack, then let the sustained note settle under the music.
        _chargeHold = charge >= 1 ? Mathf.Min(1, _chargeHold + dt*2) : 0;
        Blend(_charger, charge > 0 ? -25 + charge*9 - 4*_chargeHold - _duck : -70, k, .7f + .86f*charge);
        // During the Keeper's press the normal lock click would fall just
        // before his third tick. Leave that beat clear for the jump cue.
        if (!_charged && charge >= 1 && !_press) Play(Cue.Charged);
        _charged = charge >= 1;
        int surface = rider.GrindFinish switch
        {
            Surface.Chain or Surface.Cable => 1,
            Surface.Vine or Surface.Rope or Surface.Timber => 2,
            Surface.Stone or Surface.Wall or Surface.Geode or Surface.IceShelf or Surface.Spine => 3,
            _ => 0
        };
        _chatter = Mathf.PosMod(_chatter + dt * (38 + 32*_speed), Mathf.Tau);
        float shake = Mathf.SmoothStep(.47f, .93f, Mathf.Abs(rider.GrindBalance));
        Blend(_unsteady, (rail || rider.IsManual) && !_press && shake > .01f ? -21 + Mathf.LinearToDb(shake) - _duck : -70,
            k, .8f + shake*.48f);
        _railHold = rail ? Mathf.Min(1, _railHold + dt) : 0;
        float friction = -19 + _speed*6 - 2*_railHold - shake*(2 + 4*Mathf.Sin(_chatter)) - _duck;
        if (magnetic) friction -= 4;
        for (int i = 0; i < _rails.Length; i++)
            Blend(_rails[i], rail && i == surface && speed > .025f ? friction : -70, k, .7f + _speed*.71f);
        _torch = riding ? Mathf.Max(0, _torch-dt) : 0;
        _beam = riding ? Mathf.Max(0, _beam-dt) : 0;
        Blend(_flame, _torch > 0 ? -17 - _duck : -70, k);
        Blend(_prism, _beam > 0 ? -19 - _duck : -70, k);
        _duck = Mathf.MoveToward(_duck, 0, dt*9);
    }

    private static void PauseSpatial(AudioStreamPlayer3D voice, bool paused)
    {
        // Play() queues a 3D source for the next physics tick. Freeze that
        // pending start as well as playback already running in the mixer.
        voice.ProcessMode = paused ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
        voice.StreamPaused = paused;
    }

    internal void PauseRide(bool paused)
    {
        if (!_playback) return;
        // The audio server can report Playing=false once a pause has actually
        // reached the mixer. On resume, check the paused flag itself.
        void Pause(AudioStreamPlayer voice)
        {
            if (paused ? voice.Playing : voice.StreamPaused) voice.StreamPaused = paused;
        }
        foreach (var layer in _layers)
            Pause(layer);
        _groundMob?.Pause(paused);
        _airMob?.Pause(paused);
        if (_local != null)
        {
            PauseSpatial(_local, paused);
            PauseSpatial(_pass, paused);
        }
        Pause(_reflections);
        if (paused) SilenceReflections();
        foreach (var effect in _effects.Values)
            if (!effect.UI)
                foreach (var voice in effect.Takes) Pause(voice);
    }

    internal void StopRide()
    {
        foreach (var layer in _layers)
            if (layer != _ship) layer.Stop();
        _charged = false;
        _speed = _torch = _beam = _duck = _chargeHold = _railHold = 0;
        _gust.Pan = 0;
        StopMobs();
        StopScenery();
        StopReflections();
        _threat = null;
        _lastThreat = 0;
        _press = false;
    }

    // MissionView3D already visits visible actors. Only the most pressing
    // attack gets a sustained warning, even during a whole flock's windup.
    private EnemyBase? _threat;
    private float _priority;
    private ulong _lastThreat;
    private bool _press;
    private int _step;

    internal void Consider(EnemyBase enemy, Vector2 offset, bool footfall)
    {
        if (!_playback || !enemy.CanProcess() || enemy.CurrentHealth <= 0 || enemy.IsQueuedForDeletion()) return;
        bool strike = enemy is CombatDroneEnemy { PressWarning:true, Engaged:true };
        if (enemy is CombatDroneEnemy { IsGuardian:true, Engaged:false }) return;
        float distance = offset.LengthSquared();
        if (distance < MobRange*MobRange && enemy.CurrentState != EnemyState.Stagger &&
            enemy.DistractionRemaining <= 0 && enemy is not RaiderEnemy { MoveSpeed:0, ChaseSpeed:0 })
        {
            bool flying = enemy is DroneEnemy or CombatDroneEnemy { IsTurret:false } or BiomeMob { IsFlyer:true };
            (flying ? _airMob : _groundMob)?.Consider(enemy, distance, footfall);
            ConsiderVoice(enemy, distance);
        }
        bool windingUp = enemy is RaiderEnemy raider ? raider.Windup > .08f : enemy.Telegraphing;
        if (!strike && !windingUp) return;
        // The muzzle stays lit through a volley. Once firing starts the shots
        // have their own sound, so another windup can take the warning channel.
        if (!strike && enemy is CombatDroneEnemy { BurstCharge: >= 1 }) return;
        if (!strike && distance > 440*440) return;
        // Keep a slight preference for the current voice so crossing enemies
        // don't alternately retrigger their attack cues on successive frames.
        float score = strike ? -1 : enemy.GetInstanceId() == _lastThreat ? distance*.8f : distance;
        if (_threat != null && _priority <= score) return;
        _priority = score;
        _threat = enemy;
    }

    internal void Landscape(PlayerController rider, WeatherState weather, Biome previous, LevelTile tile, float blend, float dt)
    {
        if (!_playback) return;
        var enemy = rider.IsDead ? null : _threat;
        _threat = null;
        if (!rider.CanProcess()) return;
        Warnings(enemy, rider.Position.X, dt);
        Biome zone = tile.Zone;
        var room = Acoustics(previous).Blend(Acoustics(zone), blend);
        UpdateReflections(LocalRoom(room, tile, rider), dt);
        UpdateMobs(rider, dt);
        // Equal power across the same transition as the sky, in either direction.
        previous = Soundscape(previous);
        zone = Soundscape(zone);
        float k = 1 - Mathf.Exp(-7*dt);
        for (int i = 0; i < _regions.Length; i++)
        {
            float power = (i == (int)previous ? 1-blend : 0) + (i == (int)zone ? blend : 0);
            Blend(_regions[i], power > .0001f ? -20 - _duck + Mathf.LinearToDb(Mathf.Sqrt(power)) : -70, k);
        }
        k = 1 - Mathf.Exp(-2.2f*dt);
        Blend(_rain, weather.Rain > .01f ? -35 + weather.Rain*15 - _duck : -70, k);
        // Pitch down the spray loop as a separate voice. Keep the sound
        // near the waterfall or chute even if the rider stops or jumps.
        float current = 0, pitch = .61f;
        if (tile is PassageTile { HasPool:true, Surface:FlowSurface.Water or FlowSurface.Lava } passage)
        {
            float x = rider.Position.X-tile.Position.X;
            float lip = passage.BigDrop ? passage.PoolX : PassageTile.CurrentStart;
            current = Mathf.SmoothStep(lip-118,lip+25,x)*(1-Mathf.SmoothStep(passage.PoolX+55,passage.PoolEnd,x));
            if (passage.Surface == FlowSurface.Lava) pitch = .36f;
        }
        Blend(_current, current > .01f ? -21+Mathf.LinearToDb(current)-_duck : -70,1-Mathf.Exp(-7*dt),pitch);
        // Weather drifts toward +X. Crossing into a headwind brings the air
        // up on the approaching side; a tailwind softens it.
        float airflow = rider.Velocity.X - weather.Wind;
        float wind = Mathf.Clamp(Mathf.Abs(airflow)/360 + Mathf.Abs(weather.Wind)/650, 0, 1);
        _gust.Pan = Mathf.Lerp(_gust.Pan, .22f*Mathf.Clamp(airflow/270,-1,1), k);
        float rush = Mathf.SmoothStep(.64f, 1, _speed);
        Blend(_wind, -35 + wind*14 - 2*rush - _duck, k, .72f + wind*.48f + weather.Sand*.21f - weather.Snow*.16f);
        // MoveAndSlide can zero vertical velocity while following a slope.
        float fall = rider.IsOnFloor() && !rider.IsGrinding ? rider.GetRealVelocity().Y : rider.Velocity.Y;
        float descent = Mathf.Clamp(fall/240, 0, 1);
        Blend(_turbulence, rush > .01f ? -27 + 3*descent + Mathf.LinearToDb(rush) - _duck : -70,
            1 - Mathf.Exp(-8*dt), .87f + .22f*rush + .16f*descent);
        UpdateScenery(rider, weather, dt);
    }

    private void Warnings(EnemyBase? enemy, float x, float dt)
    {
        ulong id = enemy?.GetInstanceId() ?? 0;
        bool press = enemy is CombatDroneEnemy { PressWarning:true };
        bool start = id != _lastThreat || _press != press;
        if (start) _step = -1;
        _lastThreat = id;
        _press = press;
        float dx = (enemy?.GlobalPosition.X ?? x) - x;
        int layer = -1;
        float level = -18, pitch = 1;
        switch (enemy)
        {
            case CombatDroneEnemy { PressWarning:true } boss:
                _duck = 5;
                // The first tick can coincide with a full-band downbeat. Make
                // space in that same audio block, then ease into the usual dip.
                if (start && RadioMix)
                {
                    _musicDip = 12;
                    ApplyRadioLevel();
                }
                float t = boss.PressProgress;
                if (boss.StrikePattern == 0)
                {
                    // Last click leaves ~350 ms to release a charged starter jump.
                    int step = t < .31f ? 0 : t < .63f ? 1 : 2;
                    if (step != _step) Play(Cue.Tick, step == 2 ? 1 : -2, .76f + step*.23f);
                    _step = step;
                }
                else
                {
                    layer = boss.StrikePattern;
                    level = -16 + 6*t;
                    pitch = layer == 1 ? 1.24f - .45f*t : .66f + .66f*t;
                }
                break;
            case CombatDroneEnemy drone:
                layer = 0;
                level = -22 + drone.BurstCharge*7;
                pitch = .76f + drone.BurstCharge*.94f;
                break;
            case BombBot bomb:
                float fuse = 1 - bomb.FuseRemaining / Mathf.Max(.01f, bomb.SelfDestructTimer);
                int pulse = (int)(fuse * (3 + 5*fuse));
                if (pulse != _step) Play(Cue.Fuse, 0, .74f + fuse, dx);
                _step = pulse;
                break;
            case BiomeMob mob:
                var species = mob.Species;
                if (start && species.Role == MobRole.Heavy) Play(Cue.Tread, dx:dx);
                if (species.Attack is MobAttack.Dive or MobAttack.Sweep or MobAttack.Backflip)
                {
                    if (start) Play(Cue.Dive, -2, 1 / Mathf.Sqrt(species.Size), dx);
                }
                else if (species.Attack is MobAttack.Pounce or MobAttack.Ram or MobAttack.RushShot or MobAttack.Stomp)
                {
                    if (start) Play(Cue.Pounce, -2, 1 / Mathf.Sqrt(species.Size), dx);
                }
                else
                {
                    layer = 0;
                    level = -25 + mob.Charge*8;
                    pitch = (.68f + mob.Charge*.7f) / Mathf.Sqrt(species.Size);
                }
                break;
            case RaiderEnemy when start:
                Play(Cue.Pounce, -4, .91f, dx);
                break;
        }
        if (!press) level -= 5 * Mathf.SmoothStep(90, 440, Mathf.Abs(dx));
        if (!press && enemy != null)
            _duck = Mathf.Max(_duck, CombatFocus ? 3.5f : 1.5f);
        float k = 1 - Mathf.Exp(-38*dt);
        for (int i = 0; i < _warnings.Length; i++)
        {
            if (i == layer && start) _warnings[i].Bus = press ? "SFX" : Side(dx);
            Blend(_warnings[i], i == layer ? level : -70, k, pitch);
        }
    }
}
