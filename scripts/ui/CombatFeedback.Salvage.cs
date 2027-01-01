using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private readonly List<(Vector3 Item, Color Tint, float Scan, float Height)> _tractors = new();

    internal void BreakSalvage(Vector3 center, Node2D source)
    {
        var material = source switch {
            ShockHazard => new Impact(ImpactKind.Arc, Ion),
            LootProp { Type:LootType.MineralPatch } ore => new Impact(ImpactKind.Shard, ore.OreColor(0)),
            _ => new Impact(ImpactKind.Metal, Gold)
        };
        AddImpact(null,Plane(center),Vector2.Down,null,material,.88f,lethal:true);
    }

    internal void Tractor(Vector3 item, Color tint, float scan = 0, float height = 0) =>
        _tractors.Add((item,tint,scan,height));

    private void DrawTractors()
    {
        if (_tractors.Count == 0) return;
        var port = _rider.Pack;
        var pack = Plane(port);
        var socket = MissionView3D.AtDepth(_camera,port,-15);
        float strength = (_settings.ReducedFlash ? .45f : 1) / Mathf.Sqrt(_tractors.Count);
        foreach (var (item,tint,scan,height) in _tractors)
        {
            // Project both ends behind the suit. The visor occludes the beam
            // even when a crystal crosses the rider during a turn.
            var mouth = MissionView3D.AtDepth(_camera,item,-15);
            float length = mouth.DistanceTo(socket);
            float alpha = .72f*strength*Mathf.SmoothStep(6,24,length)*(1-Mathf.SmoothStep(185,290,length));
            if (alpha > 0)
            {
                var side = mouth.DirectionTo(socket).Cross(Vector3.Back);
                // Keep the UVs rectangular. Apply the taper in the shader
                // so the bands have no diagonal crease through the quad.
                Quad(mouth-side*12,mouth+side*12,socket+side*12,socket-side*12,
                    Fade(tint.Lerp(Ion,.31f),alpha),Fade(Ion,alpha),0,1,new((float)Brush.Tractor,length));
            }
            if (scan <= 0) continue;
            // Follow the same rising cut as Transport.gdshader. Bright grains
            // lift from the cut and converge on the live pack socket.
            float glow = strength*Mathf.Sin(scan*Mathf.Pi);
            var front = Plane(item+_camera.GlobalBasis.Y*height);
            Stamp(Brush.Optical,front,new(14,3),Fade(Ion,.68f*glow));
            for (int i=0;i<13;i++)
            {
                float t = Mathf.PosMod(i*.618f + scan*1.4f,1);
                var start = front + new Vector2((i-6)*1.55f,5-i*7%11);
                var grain = start.Lerp(pack,t*t) + Vector2.Up*(12*t*(1-t));
                float fade = glow*Mathf.Sin(Mathf.Pi*t);
                Filament(grain+Vector2.Down*(6+i%6),grain,.89f,Fade(i%2==0 ? Ion : tint,fade));
                if (i%3==0) Glint(grain,2.8f,Fade(Hot,fade));
            }
        }
    }
}
