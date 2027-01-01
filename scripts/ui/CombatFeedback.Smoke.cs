using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    // Each emission detaches in world space. Exhaust, dust and shell fragments
    // share this budget and a single lit surface behind the actors.
    private const int SmokeLimit = 96;
    private readonly record struct Plume(Vector2 Start, Vector2 Velocity, Color Tint,
        float Born, float Life, float Radius, float Rise, float Seed, Vector2 SurfaceNormal);
    private readonly List<Plume> _clouds = new(SmokeLimit);
    private readonly ImmediateMesh _smoke = new();
    private readonly ShaderMaterial _vapor = SurfaceMaps.Effect("Plume");
    private static readonly Color Soot = new("615869"), Ash = new("8b8691");
    private float _previousTime;
    private float _steamReady;

    // The visible hot stroke is on the front effects plane. Sample the deck
    // beneath that sightline, including its real slope and any gap in the span.
    private bool Steam(Vector2 hot,float reach)
    {
        if (_settings.ReducedMotion || RideWeather.Rain<.15f || _time<_steamReady ||
            _clouds.Count>SmokeLimit-6 || _player.GetParent() is not World world) return false;
        var source = MissionView3D.AtDepth(_camera,MissionView3D.Point(hot,FrontDepth),0);
        var tiles = world.ActiveLevel.TileGenerator.ActiveTiles;
        int index = Mathf.FloorToInt(source.X/MissionRoute.Width);
        if (index<0 || index>=tiles.Count) return false;
        var tile = tiles[index];
        float x = source.X-tile.Position.X;
        if (tile.NaturalGround || tile is PassageTile passage && passage.OnChannel(x)) return false;
        float y = tile.GetGroundYAt(x);
        if (y==-1 || Mathf.Abs(source.Y+tile.Position.Y+y)>reach) return false;
        var at = Plane(new(source.X,1-tile.Position.Y-y,0));
        var up = Vector2.Up.Rotated(tile.GetGroundAngleAt(x));
        for (int i=-1;i<=1;i++)
        {
            var along = up.Orthogonal()*i;
            Smoke(at+along*8,up*(102-26*Mathf.Abs(i))+along*108,Fade(Foam,.92f*RideWeather.Rain),
                i==0 ? 23 : 18,.72f+.07f*i,63,false,up);
        }
        _steamReady = _time+.1f;
        return true;
    }

    // Emit on elapsed time, independent of the render rate. Never use a combat
    // random roll or the shader's wall clock to advance a visual effect.
    private bool EmitAt(float hz,float phase = 0) => !_settings.ReducedMotion &&
        Mathf.FloorToInt(_time*hz+phase) != Mathf.FloorToInt(_previousTime*hz+phase);

    private void Smoke(Vector2 point,Vector2 velocity,Color tint,float radius,float life,float rise,
        bool hot = false, Vector2 surfaceNormal = default)
    {
        if (_settings.ReducedMotion) return;
        float seed = .01f+Mathf.PosMod(point.X*.063f+point.Y*.121f+velocity.X*.047f+_time*.73f,1);
        if (_clouds.Count==SmokeLimit) _clouds.RemoveAt(0);
        _clouds.Add(new(point,velocity,tint,_time,life,radius,rise,hot ? -seed : seed,surfaceNormal));
    }

    private void ContactSmoke(Vector2 at,Vector2 direction,MineralType? element,ImpactKind kind,float strength)
    {
        bool fire = element==MineralType.Cinder || element==null && kind==ImpactKind.Fire;
        if (fire) Steam(at,23*strength);
        var tint = element switch
        {
            MineralType.Azure => new Color("abdef6"),
            MineralType.Verdant => new Color("a7cb56"),
            MineralType.Umbra => new Color("775296"),
            MineralType.Lumen => new Color("e4c899"),
            _ => fire ? Soot : Ash
        };
        int count = strength<.7f ? 1 : fire ? 5 : element is MineralType.Solar or MineralType.Lumen ? 2 : 3;
        for (int i=0;i<count;i++)
        {
            float f = Mathf.PosMod(i*.618f+_time*.44f,1);
            var axis = direction.Rotated((f-.5f)*2.5f)*(i%2==0 ? -1 : 1);
            float size = (fire ? 16 : 14)*strength*(.82f+f*.46f);
            var velocity = axis*(65+71*f)+Vector2.Up*(fire ? 56 : 27);
            Smoke(at+axis*5,velocity,Fade(tint,fire ? .65f : .6f),size,
                (fire ? .72f : .48f)+f*.16f,fire ? 50 : element==MineralType.Azure ? 9 : 27,fire);
        }
    }

    private void BlastSmoke(Vector2 at)
    {
        Steam(at,39);
        for (int i=0;i<7;i++)
        {
            var axis = Vector2.FromAngle(3.35f+i*.49f);
            Smoke(at+axis*6,axis*(97+33*(i%3)),i%2==0 ? Ash : Soot,
                24+i%3*5,.79f+i%4*.066f,34+i%3*9,true);
        }
    }

    internal void FragmentSmoke(Vector3 panel,Vector3 velocity)
    {
        Smoke(Plane(panel),new(velocity.X*.21f,-velocity.Y*.21f),Fade(Soot,.8f),9,.43f,26,true);
    }

    private void DrawSmoke()
    {
        _effects = _smoke;
        _effects.ClearSurfaces();
        _building = false;
        if (_settings.ReducedMotion) _clouds.Clear();
        if (_clouds.Count==0) return;
        _vapor.SetShaderParameter("dim",_settings.ReducedFlash);
        // Slide along the sightline from the effects plane at Z=16 to Z=-15.
        // Opaque armor occludes the cloud without hiding the contact flash.
        for (int i=_clouds.Count-1;i>=0;i--)
        {
            var cloud = _clouds[i];
            float age = _time-cloud.Born;
            if (age>=cloud.Life) { _clouds.RemoveAt(i); continue; }
            float t = age/cloud.Life;
            float drag = .19f*(1-Mathf.Exp(-age/.19f));
            float seed = Mathf.Abs(cloud.Seed);
            float wisp = Mathf.Sin(t*5+seed*13)*cloud.Radius*t*.29f;
            var p = cloud.Start+cloud.Velocity*drag+new Vector2(
                wisp+RideWeather.Wind*(age-drag)*.48f,-cloud.Rise*age*(.48f+.52f*t));
            float radius = cloud.Radius*(.39f+.89f*Mathf.Sqrt(t));
            float turn = seed*6.28f+(seed-.5f)*t*1.83f;
            float aspect = .76f+.43f*seed;
            if (cloud.SurfaceNormal != Vector2.Zero)
            {
                // Dust rolls out along the deck before lifting into the wind.
                // Keep the original tangent even after crossing onto a new tile.
                float settle = 1-Mathf.SmoothStep(.09f,.8f,t);
                turn = cloud.SurfaceNormal.Orthogonal().Angle()+(seed-.5f)*(1-settle);
                aspect = Mathf.Lerp(aspect,.34f,settle);
                p += cloud.SurfaceNormal*(radius*.13f*settle);
                radius *= 1+.48f*settle;
            }
            var center = MissionView3D.AtDepth(_camera,Point(p),-15);
            var axis = Vector2.FromAngle(turn);
            var tangent = new Vector3(axis.X,-axis.Y,0);
            var right = tangent*radius;
            var down = new Vector3(right.Y,-right.X,0)*aspect;
            if (!_building) BeginSurface();
            _effects.SurfaceSetTangent(new Plane(tangent,1));
            _effects.SurfaceSetNormal(Vector3.Back);
            Quad(center-right-down,center-right+down,center+right+down,center+right-down,
                cloud.Tint,cloud.Tint,0,1,new(t,cloud.Seed));
        }
        if (_building) _effects.SurfaceEnd();
    }
}
