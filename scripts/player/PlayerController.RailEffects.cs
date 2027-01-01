using Godot;
using System.Collections.Generic;
using static TrickEffect;

public partial class PlayerController
{
    [Export] public float SolarAcceleration = 410;
    [Export] public float VerdantRepairFraction = .02f;
    [Export] public float CinderSparkDamage = 1.5f;
    internal const float SparkRadius = 100, FrostRange = 200, FrostWidth = 62;
    internal sealed class FrostWave(Vector2 from,Vector2 axis)
    {
        internal readonly Vector2 From = from, Axis = axis;
        internal float Distance;
        private readonly Dictionary<ulong,Vector2> _previous = new();

        private Vector2 Coordinates(Vector2 delta) => new(delta.Dot(Axis),delta.Cross(Axis));
        internal void Track(EnemyBase enemy) => _previous[enemy.GetInstanceId()] = Coordinates(AimPoint(enemy)-From);

        // Track each target relative to the moving front. A charging rival can
        // pass the entire strip swept by the wave between two physics ticks.
        internal bool Crosses(EnemyBase enemy, float next)
        {
            var delta = AimPoint(enemy)-From;
            if (delta.LengthSquared()>4*FrostRange*FrostRange) return false;
            var id = enemy.GetInstanceId();
            var point = Coordinates(delta);
            var previous = _previous.GetValueOrDefault(id,point);
            if (previous.X<Distance) return false;
            _previous[id] = point;
            if (point.X>=next) return false;
            float before = previous.X-Distance;
            float t = before/(before+(next-point.X));
            // The wave can reach its range limit partway through the last tick.
            return Mathf.Lerp(Distance,next,t)<FrostRange && Mathf.Abs(Mathf.Lerp(previous.Y,point.Y,t))<=FrostWidth;
        }
    }
    private readonly List<FrostWave> _frostWaves = new();
    internal IReadOnlyList<FrostWave> FrostWaves => _frostWaves;
    internal event System.Action<Vector2> CinderBurst;
    private float _prismSeconds;
    private bool _onPrismLine;
    public bool PrismReady => _prismSeconds>0;
    private float _railCharge, _railPulse, _wakeDelay;
    private readonly List<(Vector2 Point, float Life)> _wake = new();

    private void StartRailEffects()
    {
        if (_activeRail?.Mineral==MineralType.Solar) _sounds?.Play(GameAudio.Cue.Boost,-4,1.2f);
        _railCharge = _wakeDelay = 0;
        _railPulse = 0.35f;
        _railArmorTimeRemaining = _resolvedEffects.RailEntryArmorSeconds;
        StartEvade(.2f * Power(VoltageBuffer));
        Guard(0.4f * Power(TemperedSparks));
        if (Power(CryoRailArc) > 0) CryoArc();
    }

    private void PulseMineral(GrindRail rail,MineralType mineral)
    {
        var contact = rail.GetPointAtProgress(_railProgress);
        switch (mineral)
        {
            case MineralType.Cinder:
                CinderBurst?.Invoke(contact);
                _sounds?.Play(GameAudio.Cue.Ignite,-6,1.24f);
                foreach (var node in GetTree().GetNodesInGroup("mobs"))
                    if (node is EnemyBase target && contact.DistanceSquaredTo(AimPoint(target))<=SparkRadius*SparkRadius)
                        HitMob(target,CinderSparkDamage,MineralType.Cinder,ability:"cinder_rail",family:ModuleType.Grind);
                break;
            case MineralType.Azure:
                var wave = new FrostWave(contact+Vector2.Up*15,rail.Tangent*Mathf.Sign(_railSpeed));
                foreach (var enemy in Nearby(FrostRange,wave.From)) wave.Track(enemy);
                _frostWaves.Add(wave);
                _sounds?.Play(GameAudio.Cue.IceTrail,-5);
                break;
            case MineralType.Verdant:
                Repair(_capacity*VerdantRepairFraction);
                _sounds?.Play(GameAudio.Cue.BloomPop,-7,1.28f);
                break;
            case MineralType.Lumen:
                _prismSeconds = 1;
                _onPrismLine = true;
                _sounds?.Play(GameAudio.Cue.Light,-3);
                break;
        }
    }

    private void MoveFrostWaves(float dt)
    {
        if (_frostWaves.Count==0) return;
        var mobs = GetTree().GetNodesInGroup("mobs");
        for (int i=_frostWaves.Count-1;i>=0;i--)
        {
            var wave = _frostWaves[i];
            float next = wave.Distance+dt*840;
            foreach (var node in mobs)
            {
                if (node is not EnemyBase enemy || enemy.CurrentHealth<=0 || enemy.IsQueuedForDeletion()) continue;
                if (wave.Crosses(enemy,next)) Chill(enemy,2*(1+Stats["chill_duration"]));
            }
            if (next>=FrostRange) _frostWaves.RemoveAt(i);
            else wave.Distance = next;
        }
    }

    private void CryoArc()
    {
        CombatPulse?.Invoke(RiderCenter, 108, Colors.SkyBlue);
        foreach (var node in GetTree().GetNodesInGroup("mobs"))
            if (node is EnemyBase target && target.AirTarget && GlobalPosition.DistanceTo(target.GlobalPosition) <= 108)
                HitMob(target, Mathf.Max(1, 1.5f * Power(CryoRailArc)), MineralType.Azure, family:ModuleType.Grind);
    }

    private void TickRailEffects(float dt)
    {
        if (!_onPrismLine) _prismSeconds = _prismSeconds>dt+.00001f ? _prismSeconds-dt : 0;
        MoveFrostWaves(dt);
        if (IsGrinding)
        {
            _threat = Mathf.Max(_threat, Power(ThreatBlur) * 0.6f);
            if (TravellingRail)
            {
                Repair(Power(RailRepair) * dt * 0.4f);
                if (Mathf.Abs(_railSpeed) >= 120)
                    _railCharge = Mathf.Min(_railCharge + 3 * dt * Power(OverchargeRail), 4 * Power(OverchargeRail));
                if ((_railPulse -= dt) <= 0)
                {
                    _railPulse = 0.65f;
                    if (Mathf.Abs(GrindBalance) < GrindGreen)
                        Burst(1.5f * Power(RadiantEdgeRail), 72, Colors.LightYellow, MineralType.Lumen, family:ModuleType.Grind);
                    if (Power(CryoRailArc) > 0) CryoArc();
                }
                if (Power(CorrosiveRailWake) > 0 && (_wakeDelay -= dt) <= 0)
                {
                    _wakeDelay = 0.14f;
                    _wake.Add((GlobalPosition, 0.7f));
                    CombatPulse?.Invoke(GlobalPosition, 24, Colors.YellowGreen);
                }
            }
        }
        if (_wake.Count == 0) return;
        var mobs = GetTree().GetNodesInGroup("mobs");
        for (int i = _wake.Count - 1; i >= 0; i--)
        {
            var (point, life) = _wake[i];
            if (life <= dt) { _wake.RemoveAt(i); continue; }
            _wake[i] = (point, life - dt);
            foreach (var node in mobs)
                if (node is EnemyBase enemy && point.DistanceTo(enemy.GlobalPosition) <= 24)
                    enemy.ApplyCorrosion(null,1,Mathf.Max(1, Mathf.RoundToInt(Power(CorrosiveRailWake) * 2)),.35f,ModuleType.Grind);
        }
    }

    private void RailHit(EnemyBase enemy)
    {
        enemy.Weaken(1.5f * Power(VoidShredLine));
        Guard(0.55f * Power(SiphonRailGuard));
    }
}
