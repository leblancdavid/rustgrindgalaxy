using Godot;

public partial class CombatFeedback
{
    private void ArcSegments(Vector2 center, float radius, int count, float coverage, Color color, float width)
    {
        float step = Mathf.Tau / count;
        for (int i = 0; i < count; i++)
        {
            float angle = i * step + (_settings.ReducedMotion ? 0 : _time * 1.8f);
            var p = center + Vector2.FromAngle(angle) * radius;
            for (int j = 1; j <= 5; j++)
            {
                var next = center + Vector2.FromAngle(angle + step * coverage * j / 5) * radius;
                Beam(p, next, color, width);
                p = next;
            }
            Mote(p, width * .8f, Fade(Hot, color.A));
        }
    }

    private void Shield(Vector2 center, float radius, Color color)
    {
        // Faceted translucent panels with open seams and a bright outer rim.
        for (int i = 0; i < 10; i++)
        {
            float angle = i * Mathf.Tau / 10;
            var left = Vector2.FromAngle(angle - .28f);
            var right = Vector2.FromAngle(angle + .28f);
            var a = center + left * radius;
            var b = center + right * radius;
            var c = center + right * (radius - 6);
            var d = center + left * (radius - 6);
            Face(Point(a), Point(b), Point(c), Fade(color, color.A * .36f));
            Face(Point(c), Point(d), Point(a), Fade(color, color.A * .16f));
            Beam(a, b, color, 2.4f);
            Beam(a, a.Lerp(b, .45f), Fade(Colors.White, color.A), 1);
        }
    }

    private void DrawActivation(PlayerController.AttackCue cue, Vector2 center, float t, Color color)
    {
        float expand = 1 - (1 - t) * (1 - t);
        float size = cue.Ultimate ? 1.3f : 1;
        float radius = (17 + 23 * expand) * size;
        var core = Fade(Hot, color.A);
        switch (SubmoduleCatalog.Active(cue.Id).Role)
        {
            case SubmoduleRole.Defense:
                if (cue.Id is "repair_nanites" or "purge")
                {
                    for (int i = 0; i < 5; i++)
                    {
                        var p = center + Vector2.FromAngle(i * Mathf.Tau / 5) * 26 + Vector2.Up * (t * 26 - 8);
                        Beam(p + Vector2.Left * 5, p + Vector2.Right * 5, color, 3);
                        Beam(p + Vector2.Up * 5, p + Vector2.Down * 5, color, 3);
                        Mote(p, 1.6f, core);
                    }
                }
                else
                    Shield(center, (21 + 12 * Mathf.Sin(Mathf.Pi * expand) + 6 * expand) * size, color);
                if (cue.Id is "cold_snap" or "dread_field" or "heat_screen" or "sanctuary")
                    ArcSegments(center, radius * 1.6f, 6, .85f, color, 2);
                break;
            case SubmoduleRole.Movement:
                if (cue.Id is "gyroscope" or "balance_servo" or "guide_rails")
                {
                    ArcSegments(center, 27, 2, .8f, color, 2);
                    for (int i = -1; i <= 1; i += 2)
                        Spike(center + Vector2.Right * i * 24, center + Vector2.Right * i * 48, 4, core);
                    break;
                }
                var dir = cue.From.DirectionTo(cue.To);
                if (cue.Id is "blast_lift" or "updraft" or "spring_tendon" or "rebound" or "ghost_descent") dir = Vector2.Up;
                if (cue.Id == "air_brake") dir = -dir;
                var side = dir.Orthogonal();
                for (int i = -1; i <= 1; i += 2)
                {
                    var root = center + side * i * 24;
                    Spike(root, root - dir * radius * 1.65f, 4 * size, color);
                    Spike(root, root - dir * radius, 1.6f, core);
                    for (int j = 0; j < 2; j++)
                    {
                        var tip = root + dir * (radius - 17 - j * 10);
                        Beam(tip, tip - dir * 6 + side * 5, color, 2.5f);
                        Beam(tip, tip - dir * 6 - side * 5, color, 2.5f);
                    }
                }
                break;
            case SubmoduleRole.Utility:
                bool pull = cue.Id is "salvage_magnet" or "rail_magnet" or "reclaimer";
                ArcSegments(center, pull ? 72 - radius : radius * 1.4f, 4, .66f, color, 2);
                for (int i = 0; i < 4; i++)
                {
                    var axis = Vector2.FromAngle(i * Mathf.Pi / 2);
                    var p = center + axis * (pull ? 58 - 36 * t : radius);
                    Spike(p, p + axis * 6, 3, color);
                    Spike(p, p - axis * 6, 3, core);
                }
                break;
            case SubmoduleRole.Offense:
                ArcSegments(center, radius, 3, .64f, color, 3);
                break;
        }
    }
}
