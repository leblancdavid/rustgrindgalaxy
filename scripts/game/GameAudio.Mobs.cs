using Godot;
using System.Collections.Generic;

public partial class GameAudio
{
    private const float MobRange = 620;
    private AudioListener3D _listener;
    private MobVoice _groundMob, _airMob;
    private AudioStreamWav[] _steps, _skitters;
    private AudioStreamOggVorbis _rotor, _flutter, _roll, _servo;
    private readonly HashSet<ulong> _noticed = new();
    private EnemyBase _spot, _damaged;
    private float _spotDistance, _damageDistance, _sputterDelay;

    internal void Listen(MissionView3D view, List<(Vector3 Point, Biome Zone)> sites, long seed)
    {
        if (!_playback) return;
        // The camera looks ahead and sits far off the play plane. Listen
        // just behind Ren instead, with a stable left/right axis during flips.
        _listener = new AudioListener3D { Name = "RiderListener" };
        view.AddChild(_listener);
        _listener.MakeCurrent();
        _groundMob = new(view, "GroundMob");
        _airMob = new(view, "AirMob");
        RoutePatrol();
        PrepareScenery(view, sites, seed.GetHashCode());
        if (_steps != null) return;
        AudioStreamWav[] Feet(string name) => [GD.Load<AudioStreamWav>($"{Folder}{name}.wav"),
            GD.Load<AudioStreamWav>($"{Folder}{name}2.wav"), GD.Load<AudioStreamWav>($"{Folder}{name}3.wav")];
        AudioStreamOggVorbis Motor(string name)
        {
            var stream = GD.Load<AudioStreamOggVorbis>($"{Folder}{name}.ogg");
            stream.Loop = true;
            return stream;
        }
        _steps = Feet("Step");
        _skitters = Feet("Skitter");
        _rotor = Motor("Rotor");
        _flutter = Motor("Flutter");
        _roll = Motor("Roll");
        _servo = Motor("Servo");
    }

    private void UpdateMobs(PlayerController rider, float dt)
    {
        if (_listener == null) return;
        var ear = rider.RiderCenter;
        _listener.Position = new(ear.X, -ear.Y, 95);
        _groundMob.Update(this, rider, dt);
        _airMob.Update(this, rider, dt);
        _sputterDelay -= dt;
        if (_lastThreat == 0 && !rider.IsDead && _duck < 1)
        {
            if (_spot != null)
                Reaction(Cue.Spot, _spot, ear);
            else if (_damaged != null)
            {
                Reaction(Cue.Sputter, _damaged, ear);
                _sputterDelay = 2.2f + _variation.NextSingle()*2;
            }
        }
        _spot = _damaged = null;
    }

    private void ConsiderVoice(EnemyBase enemy, float distanceSquared)
    {
        if (enemy is CombatDroneEnemy { IsGuardian:true }) return;
        // An entire pack can wake on the same frame. Only its nearest member
        // calls, once, as the pack first comes within earshot.
        if (distanceSquared < 460*460 && enemy.CurrentState is EnemyState.Alert or EnemyState.Chase or EnemyState.Attack
            && _noticed.Add(enemy.GetInstanceId()) && (_spot == null || distanceSquared < _spotDistance))
        {
            _spot = enemy;
            _spotDistance = distanceSquared;
        }
        if (_sputterDelay <= 0 && distanceSquared < 340*340 && enemy.CurrentHealth*3 <= enemy.MaxHealth &&
            !enemy.Telegraphing && (_damaged == null || distanceSquared < _damageDistance))
        {
            _damaged = enemy;
            _damageDistance = distanceSquared;
        }
    }

    private void Reaction(Cue cue, EnemyBase enemy, Vector2 ear)
    {
        var offset = enemy.GlobalPosition - ear;
        float size = enemy is BiomeMob mob ? mob.Species.Size : enemy.Scale.Y;
        float pitch = (enemy is DroneEnemy or CombatDroneEnemy or BiomeMob { IsFlyer:true } ? 1.12f : 1)/Mathf.Sqrt(size);
        Play(cue, -4*Mathf.SmoothStep(120, 460, offset.Length()), pitch, offset.X);
    }

    internal void AttackReleased(EnemyBase enemy, PlayerController rider)
    {
        // The windup can be cancelled. Only a real release earns this accent.
        if (!_playback || _listener == null || _press || rider.IsDead ||
            enemy.GlobalPosition.DistanceSquaredTo(rider.RiderCenter) > 365*365) return;
        Reaction(Cue.Snarl, enemy, rider.RiderCenter);
    }

    internal void GuardianAlarm(CombatDroneEnemy boss)
    {
        Play(Cue.Alarm, boss.IsWarden ? -2 : 0);
        if (!boss.IsWarden || boss.PressWarning) return;
        Cue signature = boss.Sector switch
        {
            0 => Cue.KeeperDrive, 1 => Cue.FangDrive, 2 => Cue.SporeDrive,
            3 => Cue.SunDrive, 4 => Cue.HollowDrive, _ => Cue.CrownDrive
        };
        Play(signature, pitch:boss.Enraged ? 1.14f : 1);
    }

    private void StopMobs()
    {
        if (IsInstanceValid(_listener))
        {
            _groundMob.Stop();
            _airMob.Stop();
        }
        _groundMob = _airMob = null;
        _listener = null;
        _noticed.Clear();
        _spot = _damaged = null;
        _sputterDelay = 0;
    }

    // Probe only the selected pair, on the collision clock. The 3D scenery
    // is decorative; the same layer that blocks targeting blocks direct sound.
    public override void _PhysicsProcess(double delta)
    {
        if (!IsInstanceValid(_listener) || !_listener.CanProcess()) return;
        var ear = _listener.Position;
        _groundMob.Probe(new(ear.X,-ear.Y), (float)delta);
        _airMob.Probe(new(ear.X,-ear.Y), (float)delta);
    }

    // One ground and one airborne selection. Keep one outgoing player each
    // so a handoff never teleports a looping motor to the other side of Ren.
    private sealed class MobVoice
    {
        private AudioStreamPlayer3D _source, _outgoing;
        private AudioStreamPlayer _send, _outgoingSend;
        private EnemyBase _candidate;
        private ulong _current;
        private float _best, _stepDelay, _fade, _oldLevel, _oldSend, _level;
        private float _probeDelay, _cover;
        private bool _footfall, _blocked;
        private int _take;

        public MobVoice(MissionView3D view, string name)
        {
            (AudioStreamPlayer3D, AudioStreamPlayer) Pair(string label)
            {
                var direct = new AudioStreamPlayer3D
                {
                    Name = label, Bus = "SFX", AreaMask = 0,
                    AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled
                };
                var send = new AudioStreamPlayer { Name = label+"Room", Bus = GameSettings.ReflectionsBus };
                view.AddChild(direct);
                view.AddChild(send);
                return (direct, send);
            }
            (_source, _send) = Pair(name);
            (_outgoing, _outgoingSend) = Pair(name+"B");
        }

        public bool Active => _current != 0;
        public void Route(string bus) => _source.Bus = _outgoing.Bus = bus;

        public void Probe(Vector2 ear, float dt)
        {
            if (_current == 0 || !_source.CanProcess() || (_probeDelay -= dt) > 0) return;
            _probeDelay = .1f;
            var point = _source.Position;
            using var ray = PhysicsRayQueryParameters2D.Create(ear, new(point.X,-point.Y), 1);
            using var hit = _source.GetViewport().World2D.DirectSpaceState.IntersectRay(ray);
            _blocked = hit.Count > 0;
        }

        public void Consider(EnemyBase enemy, float distanceSquared, bool footfall)
        {
            // A motionless pair of boots shouldn't hide an approaching walker.
            bool walker = enemy is RaiderEnemy or BiomeMob { IsFlyer:false, Rooted:false, Species.Body:not MobBody.Tread };
            if (walker && (!footfall || _stepDelay > 0) && (enemy.GetInstanceId() != _current || !_source.Playing)) return;
            // A small lead keeps two pack members from trading places every frame.
            float score = distanceSquared * (enemy.GetInstanceId() == _current ? .72f : 1);
            if (_candidate != null && score >= _best) return;
            _best = score;
            _candidate = enemy;
            _footfall = footfall;
        }

        public void Pause(bool paused)
        {
            PauseSpatial(_source, paused);
            PauseSpatial(_outgoing, paused);
            _send.StreamPaused = paused;
            _outgoingSend.StreamPaused = paused;
        }

        public void Stop()
        {
            _source.Stop();
            _send.Stop();
            _outgoing.Stop();
            _outgoingSend.Stop();
            _current = 0;
        }

        private void Select(ulong id, float dt)
        {
            if (id != _current)
            {
                if (_source.Playing)
                {
                    _outgoing.Stop();
                    _outgoingSend.Stop();
                    (_outgoing, _source) = (_source, _outgoing);
                    (_outgoingSend, _send) = (_send, _outgoingSend);
                    _oldLevel = _outgoing.VolumeLinear;
                    _oldSend = _outgoingSend.VolumeLinear;
                    _fade = 1;
                }
                _current = id;
                _probeDelay = _cover = 0;
                _blocked = false;
            }
            if (_fade <= 0) return;
            _fade = Mathf.Max(0, _fade - dt/.12f);
            if (_fade == 0)
            {
                _outgoing.Stop();
                _outgoingSend.Stop();
                return;
            }
            float gain = Mathf.Sin(_fade*Mathf.Pi/2);
            _outgoing.VolumeLinear = _oldLevel*gain;
            _outgoingSend.VolumeLinear = _oldSend*gain;
        }

        public void Update(GameAudio audio, PlayerController rider, float dt)
        {
            var mob = _candidate;
            _candidate = null;
            _stepDelay -= dt;
            Select(IsInstanceValid(mob) && !rider.IsDead ? mob.GetInstanceId() : 0, dt);
            if (_current == 0) return;

            var point = PlayerController.AimPoint(mob);
            _source.Position = new(point.X, -point.Y, 0);
            _source.PanningStrength = audio.Headphones ? 1.95f : 1.5f;
            var offset = point - rider.RiderCenter;
            float distance = offset.Length();
            float depth = Mathf.Clamp((distance - 55) / 480, 0, 1);
            float speed = Mathf.Clamp(mob.Velocity.Length()/155, 0, 1);
            float size = mob is BiomeMob unit ? unit.Species.Size : mob.Scale.Y;
            var (loop, gain) = mob switch
            {
                CombatDroneEnemy { IsTurret:true } or BiomeMob { Rooted:true } => (audio._servo, -24f),
                BiomeMob { IsFlyer:true, Species.Body:MobBody.Wing or MobBody.Moth or MobBody.Ray or MobBody.Bell or MobBody.Serpent }
                    => (audio._flutter, -17f),
                CombatDroneEnemy or DroneEnemy or BiomeMob { IsFlyer:true } => (audio._rotor, -16f),
                BombBot or BiomeMob { Species.Body:MobBody.Tread } => (audio._roll, -24f + 8*speed),
                _ => (null, size < 1 ? -18f : -16f)
            };
            // Include the listener's depth so radial speed glides through zero
            // at closest approach. Scale pixels to a modest ±10% pitch bend.
            float z = audio._listener.Position.Z;
            var radial = offset / Mathf.Sqrt(offset.LengthSquared() + z*z);
            const float propagation = 4900;
            float doppler = (propagation + rider.Velocity.Dot(radial)) /
                Mathf.Max(propagation*.5f, propagation + mob.Velocity.Dot(radial));
            float pitch = Mathf.Clamp(doppler,.9f,1.1f)*(1 + .03f*Mathf.Sin(mob.MotionPhase)
                + (loop != null ? .19f*speed : 0)) / Mathf.Sqrt(size);
            float db = gain - 12*depth - 36*Mathf.SmoothStep(480, MobRange, distance) - audio._duck;
            if (mob.Telegraphing) db -= 5;
            _cover = Mathf.Lerp(_cover, _blocked ? 1 : 0, 1-Mathf.Exp(-16*dt));
            _source.AttenuationFilterDb = -10 - 12*_cover;
            _source.AttenuationFilterCutoffHz = Mathf.Lerp(Mathf.Lerp(9400, 1450, depth), 820, _cover);
            bool start = loop != null ? !_source.Playing : _footfall && _stepDelay <= 0;
            if (start)
            {
                var feet = size < 1 ? audio._skitters : audio._steps;
                AudioStream clip = loop;
                if (clip == null)
                {
                    clip = feet[_take++ % feet.Length];
                    _stepDelay = .115f;
                }
                _source.Stream = _send.Stream = clip;
            }
            if (!start && !_source.Playing) return;
            float k = start ? 1 : 1 - Mathf.Exp(-18*dt);
            _source.PitchScale = _send.PitchScale = Mathf.Lerp(_source.PitchScale, pitch, k);
            _level = Mathf.Lerp(_level, db, k);
            float fade = Mathf.LinearToDb(Mathf.Max(.0001f, Mathf.Cos(_fade*Mathf.Pi/2)));
            _source.VolumeDb = _level + fade - 8*_cover;
            _send.VolumeDb = _level + fade - 7 + 9*depth - 3*_cover;
            if (!start) return;
            _source.Play();
            _send.Play();
        }
    }
}
