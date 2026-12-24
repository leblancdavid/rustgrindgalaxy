using Godot;

public partial class CombatFeedback
{
    private enum ImpactKind { Metal, Arc, Shard, Spore, Splash, Fire, Rune }
    // Leave space for the health bar and status word above a living target.
    private readonly record struct Impact(ImpactKind Kind, Color Tint, float NumberHeight = 49);

    // Snapshot the material on contact; a lethal strike frees the target before the burst ends.
    private static Impact ImpactFor(EnemyBase enemy)
    {
        if (enemy is BiomeMob mob)
        {
            var kind = mob.Species.Body switch
            {
                MobBody.Wing or MobBody.Rotor or MobBody.Sentry => ImpactKind.Arc,
                MobBody.Crystal or MobBody.Beetle => ImpactKind.Shard,
                MobBody.Bloom or MobBody.Fungus or MobBody.Moth => ImpactKind.Spore,
                MobBody.Bell or MobBody.Ray or MobBody.Serpent or MobBody.Beast => ImpactKind.Splash,
                MobBody.Idol or MobBody.Mask => ImpactKind.Rune,
                MobBody.Cannon => ImpactKind.Fire,
                _ => ImpactKind.Metal
            };
            return new(kind, new Color(mob.Species.Shell), 17+32*mob.Species.Size);
        }
        return enemy switch
        {
            ShockDrone or DroneEnemy or CombatDroneEnemy or LaserTurret => new(ImpactKind.Arc, Colors.Cyan),
            BombBot or SuicideDrone or MineLayer or Grenadier => new(ImpactKind.Fire, Ember),
            _ => new(ImpactKind.Metal, Gold)
        };
    }

    private void DrawImpact(Vector2 point, Impact impact, float born, bool lethal)
    {
        float age = _time - born;
        if (lethal && age < .55f && !_settings.ReducedMotion)
            for (int i = 0; i < 9; i++)
            {
                var v = Vector2.FromAngle(i * 2.4f) * (52 + 14*(i%4)) + Vector2.Up * 56;
                Mote(point + v*age + Vector2.Down*200*age*age, (3+i%3)*(1-age/.55f),
                    Fade(i%2 == 0 ? impact.Tint : Gold,_settings.ReducedFlash ? .48f : 1));
            }
        float t = age / (impact.Kind == ImpactKind.Spore ? .38f : .26f);
        if (t >= 1) return;
        float size = (lethal ? 1.35f : 1)*(_settings.ReducedMotion ? .58f : .86f);
        float fade = (1 - t * t)*(_settings.ReducedFlash ? .46f : 1);
        var tint = Fade(impact.Tint, fade);
        var core = Fade(Hot, fade);
        if (!_settings.ReducedFlash && age < .09f) Mote(point, 6 * size * (1 - age / .09f), Hot);
        int count = impact.Kind == ImpactKind.Arc ? 5 : impact.Kind == ImpactKind.Rune ? 6 : 10;
        for (int i = 0; i < count; i++)
        {
            var dir = Vector2.FromAngle(i * Mathf.Tau / count + born * 7);
            var edge = point + dir * size * (5 + (i % 3 + 2) * 9 * t);
            float width = size * (1 - t);
            switch (impact.Kind)
            {
                case ImpactKind.Arc:
                    var tip = edge + dir * 15;
                    float phase = _settings.ReducedMotion || _settings.ReducedFlash ? 0 : Mathf.Floor(age * 12);
                    var bend = point.Lerp(tip, .55f) + dir.Orthogonal() * (8 * Mathf.Sin(i + phase));
                    Beam(point, bend, tint, 4 * width);
                    Beam(bend, tip, core, 2 * width);
                    Mote(tip, 3 * width, tint);
                    break;
                case ImpactKind.Shard:
                    var axis = dir.Rotated(t * (i % 2 == 0 ? 2 : -2));
                    Spike(edge, edge + axis * 14 * width, 3 * width, tint);
                    Spike(edge, edge - axis * 6 * width, 3 * width, core);
                    break;
                case ImpactKind.Spore:
                    edge += new Vector2(6 * Mathf.Sin(t * 5 + i), -23 * t * t);
                    Mote(edge, (i % 3 + 3) * size * fade, Fade(tint, .7f * fade));
                    Mote(edge + Vector2.Up * 2, width, core);
                    break;
                case ImpactKind.Splash:
                    edge.Y += 32 * t * t - 12 * t;
                    Mote(edge, (3 + i % 3) * width, tint);
                    Spike(edge, edge - dir * 12 * width, 2 * width, tint);
                    break;
                case ImpactKind.Fire:
                    edge.Y -= 18 * t;
                    Mote(edge, 7 * width, Fade(Ember, fade));
                    Spike(edge, edge + Vector2.Up * 19 * width, 5 * width, tint);
                    Mote(edge, 3 * width, core);
                    break;
                case ImpactKind.Rune:
                    var vertex = dir.Rotated(t) * size * (10 + 25 * t);
                    Beam(point + vertex, point + vertex.Rotated(Mathf.Tau / count), tint, 3 * width);
                    Mote(point + vertex, 3 * width, core);
                    break;
                default:
                    Spike(edge, edge + dir * (i % 2 == 0 ? 21 : 12) * width,
                        3 * width, i % 2 == 0 ? core : tint);
                    if (i % 2 == 1) Mote(edge + Vector2.Down * (18 * t * t), 2 * width, tint);
                    break;
            }
        }
    }
}
