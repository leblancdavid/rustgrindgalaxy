using Godot;
using System.Collections.Generic;
using static TrickEffect;

public partial class PlayerController
{
    private float _railCharge, _railPulse, _wakeDelay;
    private readonly List<(Vector2 Point, float Life)> _wake = new();

    private void StartRailEffects()
    {
        _railCharge = _wakeDelay = 0;
        _railPulse = 0.35f;
        _railArmorTimeRemaining = _resolvedEffects.RailEntryArmorSeconds;
        _evade = Mathf.Max(_evade, 0.2f * Power(VoltageBuffer));
        Guard(0.4f * Power(TemperedSparks));
        if (Power(CryoRailArc) > 0) CryoArc();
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
        if (IsGrinding)
        {
            _threat = Mathf.Max(_threat, Power(ThreatBlur) * 0.6f);
            if (Mathf.Abs(_railSpeed) >= MinimumRailEntrySpeed)
            {
                Repair(Power(RailRepair) * dt * 0.4f);
                if (Mathf.Abs(_railSpeed) >= 120)
                    _railCharge = Mathf.Min(_railCharge + 3 * dt * Power(OverchargeRail), 4 * Power(OverchargeRail));
                if ((_railPulse -= dt) <= 0)
                {
                    _railPulse = 0.65f;
                    if (Mathf.Abs(GrindBalance) < 0.5f)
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
