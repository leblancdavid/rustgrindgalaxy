using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private readonly List<(Vector2 Item, Color Tint, float Scan)> _tractors = new();

    internal void BreakSalvage(Vector3 center, Node2D source)
    {
        var material = source switch {
            ShockHazard => new Impact(ImpactKind.Arc, Ion),
            LootProp { Type:LootType.MineralPatch } ore => new Impact(ImpactKind.Shard, ore.OreColor(0)),
            _ => new Impact(ImpactKind.Metal, Gold)
        };
        AddImpact(null,Plane(center),Vector2.Down,null,material,.88f,lethal:true);
    }

    internal void Tractor(Vector3 item, Color tint, float scan = 0) =>
        _tractors.Add((Plane(item),tint,scan));

    private void DrawTractors()
    {
        if (_tractors.Count == 0) return;
        var pack = Plane(_rider.Pack);
        float strength = (_settings.ReducedFlash ? .45f : 1) / Mathf.Sqrt(_tractors.Count);
        foreach (var (item,tint,scan) in _tractors)
        {
            var axis = item.DirectionTo(pack);
            var side = axis.Orthogonal();
            float length = item.DistanceTo(pack);
            float alpha = .72f*strength*Mathf.SmoothStep(6,24,length)*(1-Mathf.SmoothStep(185,290,length));
            if (alpha > 0)
            {
                // A broad, translucent mouth tapers to the pack. The curved
                // bands travel inward at a constant speed as the cone closes.
                Paint(item,pack,side*11,side*2,Fade(Ion,.19f*alpha),Fade(Ion,.36f*alpha),Brush.Ribbon);
                for (int s=-1;s<=1;s+=2)
                    Strip(item+side*(s*8),pack+side*s,side*.55f,side*.24f,
                        Fade(tint,.37f*alpha),Fade(Ion,.66f*alpha));
                for (float d=Mathf.PosMod(_time*113,22);d<length;d+=22)
                {
                    float u = d/length;
                    var p = item.Lerp(pack,u);
                    float width = 8-6*u;
                    float fade = Mathf.Sin(Mathf.Pi*u)*alpha;
                    Crescent(p,axis,2,width*2,1.3f,Fade(Ion,.65f*fade));
                    Filament(p-axis*6,p,.72f,Fade(Hot,.75f*fade));
                }
            }
            if (scan <= 0) continue;
            // Follow the same rising cut as Transport.gdshader. Bright grains
            // lift from the cut and converge on the live pack socket.
            float glow = strength*Mathf.Sin(scan*Mathf.Pi);
            var front = item + Vector2.Up*Mathf.Lerp(-14,14,scan);
            Glow(front-Vector2.Right*9,front+Vector2.Right*9,Vector2.Up*3,Fade(Ion,.58f*glow));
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
