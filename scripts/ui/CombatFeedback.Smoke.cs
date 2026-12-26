using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    // Each emission detaches in world space. Exhaust, dust and shell fragments
    // share this budget and a single lit surface behind the actors.
    private const int SmokeLimit = 96;
    private readonly record struct Plume(Vector2 Start, Vector2 Velocity, Color Tint,
        float Born, float Life, float Radius, float Rise, float Seed);
    private readonly List<Plume> _clouds = new(SmokeLimit);
    private readonly ImmediateMesh _smoke = new();
    private readonly ShaderMaterial _vapor = SurfaceMaps.Effect("Plume");
    private static readonly Color Soot = new("615869"), Ash = new("8b8691");
    private float _previousTime;

    // Emit on elapsed time, independent of the render rate. Never use a combat
    // random roll or the shader's wall clock to advance a visual effect.
    private bool EmitAt(float hz,float phase = 0) => !_settings.ReducedMotion &&
        Mathf.FloorToInt(_time*hz+phase) != Mathf.FloorToInt(_previousTime*hz+phase);

    private void Smoke(Vector2 point,Vector2 velocity,Color tint,float radius,float life,float rise,bool hot = false)
    {
        if (_settings.ReducedMotion) return;
        float seed = .01f+Mathf.PosMod(point.X*.063f+point.Y*.121f+velocity.X*.047f+_time*.73f,1);
        if (_clouds.Count==SmokeLimit) _clouds.RemoveAt(0);
        _clouds.Add(new(point,velocity,tint,_time,life,radius,rise,hot ? -seed : seed));
    }

    private void ContactSmoke(Vector2 at,Vector2 direction,MineralType? element,ImpactKind kind,float strength)
    {
        bool fire = element==MineralType.Cinder || element==null && kind==ImpactKind.Fire;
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
            float size = (fire ? 19 : 14)*strength*(.82f+f*.46f);
            var velocity = axis*(65+71*f)+Vector2.Up*(fire ? 56 : 27);
            Smoke(at+axis*5,velocity,Fade(tint,fire ? .86f : .6f),size,
                (fire ? .72f : .48f)+f*.16f,fire ? 50 : element==MineralType.Azure ? 9 : 27,fire);
        }
    }

    private void BlastSmoke(Vector2 at)
    {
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
        var behind = new Vector3(0,-31*_depthSlope,-31);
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
            var center = Point(p)+behind;
            float radius = cloud.Radius*(.39f+.89f*Mathf.Sqrt(t));
            float turn = seed*6.28f+(seed-.5f)*t*1.83f;
            var across = Vector2.FromAngle(turn)*radius;
            var right = new Vector3(across.X,-across.Y,0);
            var down = new Vector3(-across.Y,-across.X,0)*(.76f+.43f*seed);
            Quad(center-right-down,center-right+down,center+right+down,center+right-down,
                cloud.Tint,cloud.Tint,0,1,new(t,cloud.Seed));
        }
        if (_building) _effects.SurfaceEnd();
    }
}
