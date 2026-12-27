using Godot;
using System;
using System.Collections.Generic;
using Surface = GrindRail.Surface;

public partial class GameAudio
{
    private readonly List<AudioStreamPlayer> _layers = new();
    private AudioStreamPlayer[] _rails, _regions, _warnings;
    private AudioStreamPlayer _ship, _rain, _wave, _charger, _flame, _prism, _overdrive;
    private float _beam, _torch, _duck, _speed, _chatter;
    private bool _charged;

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
        _wind = Layer("Air", "Ambience");
        _ship = Layer("Ship", "Ambience");
        _rain = Layer("Rain", "Ambience");
        _regions = Array.ConvertAll(Enum.GetNames<Biome>(), name => Layer(name, "Ambience"));
        _motor = Layer("Board");
        _overdrive = Layer("Overdrive");
        _charger = Layer("Charge");
        _wave = Layer("Wave");
        _prism = Layer("Beam");
        _flame = Layer("Torch");
        _rails = [Layer("Steel"), Layer("Chain"), Layer("Fiber"), Layer("Stone")];
        _warnings = [Layer("Warning"), Layer("Whistle"), Layer("Roots"), Layer("Lens"), Layer("Hollow")];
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
        float motorDb = -28 + drive*13 - (rail || !rider.IsOnFloor() ? 6 : 0);
        Blend(_motor, riding ? motorDb : -70, k, .78f + drive*.94f + charge*.24f);
        Blend(_overdrive, riding && rider.OverclockActive ? -18 - _duck : -70, k, .94f + .32f*_speed);
        Blend(_charger, charge > 0 ? -25 + charge*10 : -70, k, .7f + .86f*charge);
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
        float friction = -18 + _speed*7 - shake*(2 + 4*Mathf.Sin(_chatter)) - _duck;
        for (int i = 0; i < _rails.Length; i++)
            Blend(_rails[i], rail && i == surface && speed > .025f ? friction : -70, k, .7f + _speed*.71f);
        _torch = riding ? Mathf.Max(0, _torch-dt) : 0;
        _beam = riding ? Mathf.Max(0, _beam-dt) : 0;
        Blend(_flame, _torch > 0 ? -13 : -70, k);
        Blend(_prism, _beam > 0 ? -16 : -70, k);
        _duck = Mathf.MoveToward(_duck, 0, dt*9);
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
        foreach (var effect in _effects.Values)
            if (!effect.UI)
                foreach (var voice in effect.Takes) Pause(voice);
    }

    internal void StopRide()
    {
        foreach (var layer in _layers)
            if (layer != _ship) layer.Stop();
        _charged = false;
        _speed = _torch = _beam = _duck = 0;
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

    internal void Consider(EnemyBase enemy, Vector2 offset)
    {
        if (!_playback || !enemy.CanProcess() || enemy.CurrentHealth <= 0 || enemy.IsQueuedForDeletion()) return;
        bool strike = enemy is CombatDroneEnemy { PressWarning:true, Engaged:true };
        if (enemy is CombatDroneEnemy { IsGuardian:true, Engaged:false }) return;
        bool windingUp = enemy is RaiderEnemy raider ? raider.Windup > .08f : enemy.Telegraphing;
        if (!strike && !windingUp) return;
        // The muzzle stays lit through a volley. Once firing starts the shots
        // have their own sound, so another windup can take the warning channel.
        if (!strike && enemy is CombatDroneEnemy { BurstCharge: >= 1 }) return;
        float distance = offset.LengthSquared();
        if (!strike && distance > 440*440) return;
        // Keep a slight preference for the current voice so crossing enemies
        // don't alternately retrigger their attack cues on successive frames.
        float score = strike ? -1 : enemy.GetInstanceId() == _lastThreat ? distance*.8f : distance;
        if (_threat != null && _priority <= score) return;
        _priority = score;
        _threat = enemy;
    }

    internal void Landscape(PlayerController rider, WeatherState weather, Biome zone, float dt)
    {
        if (!_playback) return;
        var enemy = rider.IsDead ? null : _threat;
        _threat = null;
        if (!rider.CanProcess()) return;
        Warnings(enemy, rider.Position.X, dt);
        float k = 1 - Mathf.Exp(-2.2f*dt);
        for (int i = 0; i < _regions.Length; i++)
            Blend(_regions[i], i == (int)zone ? -19 - _duck : -70, k);
        Blend(_rain, weather.Rain > .01f ? -33 + weather.Rain*16 - _duck : -70, k);
        float wind = Mathf.Clamp(_speed + weather.Wind/310, 0, 1);
        Blend(_wind, -32 + wind*15 - _duck, k, .72f + wind*.48f + weather.Sand*.21f - weather.Snow*.16f);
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
        float k = 1 - Mathf.Exp(-38*dt);
        for (int i = 0; i < _warnings.Length; i++)
        {
            if (i == layer && start) _warnings[i].Bus = press ? "SFX" : Side(dx);
            Blend(_warnings[i], i == layer ? level : -70, k, pitch);
        }
    }
}
