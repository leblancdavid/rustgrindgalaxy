using Godot;
using System.Collections.Generic;

// One surface on the play plane. The mission clock owns both the pursuit and
// its animation, including pauses, respawns and the last frame of a failed run.
internal sealed class EscapeFront
{
    // Keep the two sets of indices in sync with EscapeFront.gdshader.
    private enum Form { Cloud, Fire, Flood, Fracture, Arc, Pulse, Exhaust, Rift, Thorns, Lava }
    private enum Spray { Sand, Sparks, Spores, Leaves, Snow, Bubbles, Rocks, Blocks, Shards, Metal, Meteors, Rain }
    private sealed class Hazard(string name, Form body, Spray particles, string shadow, string mid, string edge,
        float driftX, float driftY)
    {
        internal readonly string Name = name;
        internal readonly Vector4 Motion = new((int)body,(int)particles,driftX,driftY);
        internal readonly Color Shadow = new(shadow), Mid = new(mid), Edge = new(edge);
        internal readonly float Glow = body is Form.Fire or Form.Lava or Form.Arc or Form.Pulse or Form.Exhaust or Form.Rift ? 5 : 0;
    }

    private static readonly Dictionary<Biome,Hazard> Hazards = new()
    {
        [Biome.Industrial] = new("Furnace blast", Form.Fire, Spray.Sparks, "361629","fc5022","ffdf78", 108,78),
        [Biome.Station] = new("Hull breach", Form.Rift, Spray.Metal, "090b20","b13c69","ffb0a5", -174,24),
        [Biome.Jungle] = new("Spore cloud", Form.Cloud, Spray.Spores, "123439","74a731","edff6a", 48,46),
        [Biome.Hills] = new("Squall", Form.Cloud, Spray.Leaves, "223945","638d75","ddf897", 146,-22),
        [Biome.Desert] = new("Sandstorm", Form.Cloud, Spray.Sand, "693226","d7863e","ffe3a3", 195,10),
        [Biome.Mountain] = new("Avalanche", Form.Cloud, Spray.Snow, "314a73","98bddc","f5ffff", 81,-96),
        [Biome.Underwater] = new("Riptide", Form.Flood, Spray.Bubbles, "092653","068eb5","a4fff7", 54,83),
        [Biome.Caves] = new("Cave-in", Form.Fracture, Spray.Rocks, "1e1639","786099","d2a2ff", 44,-125),
        [Biome.Ruins] = new("Temple fall", Form.Fracture, Spray.Blocks, "422636","bd7740","ffe797", 35,-94),
        [Biome.City] = new("Grid surge", Form.Arc, Spray.Rain, "15215d","318eff","8effff", 111,-164),
        [Biome.Asteroid] = new("Meteor swarm", Form.Fire, Spray.Meteors, "171831","9b4463","ffbd74", 179,-92),
        [Biome.Barrens] = new("Ash storm", Form.Cloud, Spray.Rocks, "331d2b","986051","ffb578", 105,-35),
        [Biome.Outpost] = new("Relay pulse", Form.Pulse, Spray.Sparks, "381d2d","f08b2b","fff594", 146,8),
        [Biome.Hangar] = new("Jet wash", Form.Exhaust, Spray.Metal, "1e2250","3282e9","b4f5ff", 205,0),
        [Biome.GunDeck] = new("Ammo blast", Form.Fire, Spray.Metal, "310e23","e92f25","ffad52", 155,29),
        [Biome.Reactor] = new("Core breach", Form.Pulse, Spray.Shards, "062d3e","00bb99","cbffb5", 83,56),
        [Biome.Caldera] = new("Lava surge", Form.Lava, Spray.Sparks, "300f1d","ff430b","ffdb4b", 58,112),
        [Biome.Dynamo] = new("Arc storm", Form.Arc, Spray.Sparks, "28204c","f59125","fff884", 124,38),
        [Biome.SunDunes] = new("Glass storm", Form.Cloud, Spray.Shards, "874436","e8aa49","fffed5", 151,21),
        [Biome.Abyss] = new("Void rift", Form.Rift, Spray.Shards, "08041a","792bda","eab1ff", -93,-47),
        [Biome.IceFjord] = new("Ice surge", Form.Fracture, Spray.Shards, "103769","26aed5","ddffff", 74,34),
        [Biome.Wildwood] = new("Thorn surge", Form.Thorns, Spray.Leaves, "122a29","4a9b47","baff59", 73,24)
    };

    internal static string NameOf(Biome zone) => Hazards[zone].Name;

    private readonly ShaderMaterial _paint = SurfaceMaps.Effect("EscapeFront");
    private readonly MeshInstance3D _sheet;
    private readonly float _phase;
    private (Biome,Biome)? _zones;

    internal EscapeFront(Node3D view,long seed)
    {
        // Vary the gusts on a retry without advancing a random generator each frame.
        _phase = (seed & 4095)*.01f;
        _paint.RenderPriority = 2;
        _sheet = new MeshInstance3D
        {
            Name = "EscapeFront", MaterialOverride = _paint,
            Mesh = new QuadMesh { Size = new(2000,1600), CenterOffset = new(-760,0,0) },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        view.AddChild(_sheet);
    }

    internal void Update(World world, IReadOnlyList<LevelTile> tiles, Vector3 focus, float height,
        GameSettings settings, CombatLighting lights)
    {
        _sheet.Visible = !world.IsMissionComplete();
        if (!_sheet.Visible) return;
        float x = world.WaveX;
        int i = world.WaveSegment;
        var tile = tiles[i];
        var previous = tiles[Mathf.Max(i-1,0)].Zone;
        var current = tile.Zone;
        var a = Hazards[previous];
        var b = Hazards[current];
        if (_zones != (previous,current))
        {
            _zones = (previous,current);
            _paint.SetShaderParameter("motion",new[] { a.Motion,b.Motion });
            _paint.SetShaderParameter("shadow_tint",new[] { a.Shadow,b.Shadow });
            _paint.SetShaderParameter("mid_tint",new[] { a.Mid,b.Mid });
            _paint.SetShaderParameter("edge_tint",new[] { a.Edge,b.Edge });
        }
        float localX = x-tile.Position.X;
        float blend = previous == current ? 1 : Mathf.SmoothStep(0,128,localX);
        float ground = tile.GetGroundYAt(localX);
        float deck = -tile.Position.Y-(ground == -1 ? tile.LeftGroundY : ground);
        var rider = world.Player.Position;
        // Keep a few windblown particles in view when the danger is far away.
        // Only the mesh bounds follow the lens; the dense front stays at WaveX.
        float halfWidth = height*_sheet.GetViewport().GetVisibleRect().Size.Aspect()*.5f;
        _sheet.Position = new(Mathf.Clamp(x,focus.X-halfWidth,focus.X+halfWidth),focus.Y,0);
        _paint.SetShaderParameter("front",new Vector4(x,-rider.Y,deck,rider.X-x));
        _paint.SetShaderParameter("transition",blend);
        _paint.SetShaderParameter("clock",settings.ReducedMotion ? 0 : _phase-world.Remaining);
        _paint.SetShaderParameter("still",settings.ReducedMotion);
        _paint.SetShaderParameter("dim",settings.ReducedFlash);
        _paint.SetShaderParameter("contrast",settings.Contrast);
        if (!settings.ReducedFlash)
            lights.Offer(new(x,deck+42,0),a.Mid.Lerp(b.Mid,blend),175,Mathf.Lerp(a.Glow,b.Glow,blend));
    }
}
