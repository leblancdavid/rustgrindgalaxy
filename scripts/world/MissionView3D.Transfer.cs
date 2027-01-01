using Godot;

public partial class MissionView3D
{
    private MissionTransfer? _transfer;
    private float _intro;
    private bool _metGuardian;
    private Vector3 _defeatCenter;
    private float _defeatTime = 1;
    private bool _beamingUp;

    internal void BeamUp()
    {
        var beam = _models.SignalBeam(_rider.Position + new Vector3(0,-26,15));
        beam.Name = "TugBeam";
        beam.Scale = new(5,1,1);
        beam.SetInstanceShaderParameter("dim",_preferences.ReducedFlash);
        AddChild(beam);
        CreateTween().TweenMethod(Callable.From<float>(age =>
        {
            beam.SetInstanceShaderParameter("age",age);
            _beamingUp = age > .10f;
        }),0f,.6f,.6);
    }

    // No elapsed time is taken from the controller, even on timed routes.
    // Frame the handoff while the existing landing/results prompt is active.
    private void FrameMission(float dt,CombatDroneEnemy? boss,bool playing,ref Vector3 target,ref float zoom)
    {
        if (_transfer==null) return;
        bool steady = _preferences.ReducedMotion;
        _transfer.Illuminate(_preferences,_combatLights);
        if (_transfer.Leaving)
        {
            if (!steady) _transfer.Frame(ref target,ref zoom);
            return;
        }
        if (_defeatTime<.9f)
        {
            if (playing) _defeatTime += dt;
            if (!steady && !_world.Player.IsDead)
            {
                float focus = 1-Mathf.SmoothStep(.3f,.9f,_defeatTime);
                var center = _rider.Position+((_defeatCenter-_rider.Position)*.55f).LimitLength(115);
                target = target.Lerp(center,focus);
                zoom = -55*focus;
            }
        }
        if (boss!=null && !_metGuardian)
        {
            _metGuardian = true;
            _feedback.IntroduceGuardian();
        }
        if (_metGuardian && playing) _intro += dt;
        if (boss!=null && !_world.Events.Locked)
        {
            if (boss.IsWarden)
            {
                // Frame the full patrol above the flat arena floor. Basing
                // clearance on the last takeoff would move the camera every
                // time Ren caught the upper rail. The fixed lens needs more
                // headroom than the wider shot.
                var arena = _world.ActiveLevel.TileGenerator.ActiveTiles[^1];
                float headroom = steady ? 96 : boss.IsCrown ? 80 : 63;
                target.Y = Mathf.Max(target.Y,headroom-arena.Position.Y-arena.RightGroundY);
                if (!steady) zoom += 26;
            }
            if (_intro<1.32f && !_world.Player.IsDead && !boss.Enraged && !boss.PressWarning)
            {
                float sight = 1-Mathf.SmoothStep(.48f,1.32f,_intro);
                float rider = _world.Player.Position.X;
                float side = Mathf.Sign(boss.Position.X-rider);
                if (boss.IsWarden && !_preferences.ReducedFlash)
                {
                    // Rake a light over the armor from the outer edge inward.
                    // Leave the press countdown and shot lamps in charge once
                    // an attack begins. Share the six ordinary combat lights.
                    float sweep = steady ? .5f : Mathf.SmoothStep(0,.92f,_intro);
                    var key = Point(boss.GlobalPosition)+new Vector3(side*(65-113*sweep),38-34*sweep,15);
                    var tint = PlaceholderModels.TrophyLight(boss.Sector);
                    _combatLights.Offer(key,tint,143,sight*4.2f*Mathf.SmoothStep(0,.16f,_intro));
                }
                if (steady) return;
                float wide = 1-Mathf.SmoothStep(.22f,1.05f,_intro);
                zoom += (boss.IsCrown ? 53 : 36)*wide;
                float margin = Mathf.Max(0,_camera.Size*GetViewport().GetVisibleRect().Size.Aspect()*.5f-73);
                float reveal = Mathf.Clamp((boss.Position.X-rider)*(.5f+.086f*wide),-margin,margin);
                target.X = Mathf.Lerp(target.X,rider+reveal,sight);
            }
        }
        if (!steady && !_metGuardian && !_world.Events.Locked) _transfer.Frame(ref target,ref zoom);
    }
}

// One orbital transfer, played down to the starting deck and back up at the exit.
internal sealed class MissionTransfer
{
    private const float Duration = 1.35f;
    private readonly MeshInstance3D _column, _mark;
    private readonly Color? _discovery;
    private readonly ShaderMaterial _beam = new() { Shader = GD.Load<Shader>("res://scripts/world/OrbitalBeam.gdshader") };
    private float _age;
    internal bool Leaving { get; private set; }
    internal float Lift { get; private set; }

    internal MissionTransfer(Node3D view,LevelTile start,float x,Color? discovery)
    {
        _discovery = discovery;
        _column = new MeshInstance3D {
            Name = "OrbitalBeam", Basis = MissionView3D.RideBasis,
            Mesh = new QuadMesh { Size = new(156,720), CenterOffset = Vector3.Up*360 },
            MaterialOverride = _beam, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        view.AddChild(_column);
        _mark = new MeshInstance3D {
            Name = "LandingMark", Mesh = new PlaneMesh { Size = new(136,42) },
            MaterialOverride = _beam, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        _column.AddChild(_mark);
        _mark.SetInstanceShaderParameter("ground",true);
        Place(start,x);
    }

    private void Place(LevelTile tile,float x)
    {
        // Project straight up the screen but seat the ellipse on the actual deck,
        // including when the player crosses the extraction plane in midair.
        float local = x-tile.GlobalPosition.X;
        float y = tile.GetGroundYAt(local);
        _column.Position = new(x,1-tile.GlobalPosition.Y-(y == -1 ? tile.RightGroundY : y),0);
        _mark.Basis = _column.Basis.Inverse()*new Basis(Vector3.Back,-tile.GetGroundAngleAt(local));
    }

    internal void Extract(LevelTile tile,float x)
    {
        Leaving = true;
        Place(tile,x);
        _age = Duration;
    }

    internal bool Advance(bool playing,float dt,GameSettings settings)
    {
        // Extraction continues while the results prompt holds the controller.
        if (Leaving) _age = Mathf.Max(0,_age-dt);
        else if (playing) _age = Mathf.Min(Duration,_age+dt);
        bool visible = !settings.ReducedMotion && (Leaving ? _age>0 : _age<Duration);
        if (_column.Visible!=visible) _column.Visible = visible;
        if (visible)
        {
            _beam.SetShaderParameter("age",_age);
            _beam.SetShaderParameter("dim",settings.ReducedFlash);
        }
        // On entry Ren falls under live physics. Play the last part of that
        // movement upward with the pulse and carry both models out of frame.
        float launch = Leaving && visible ? Mathf.Max(0,1-_age/.38f) : 0;
        Lift = 345*launch*launch;
        return Leaving && _age<=0 && !settings.ReducedMotion;
    }

    internal void Illuminate(GameSettings settings,CombatLighting lights)
    {
        if (!_column.Visible || settings.ReducedFlash) return;
        float strength = Mathf.SmoothStep(.06f,.34f,_age)*(1-Mathf.SmoothStep(.44f,1.13f,_age));
        lights.Offer(_column.Position+Vector3.Up*16,new("54e6ff"),87,3.6f*strength);
        if (!Leaving && _discovery is { } tint)
        {
            float scan = Mathf.SmoothStep(.05f,Duration,_age);
            var position = _column.Position+new Vector3(58+224*scan,17,8);
            lights.Offer(position,tint,127,3.7f*Mathf.Sin(scan*Mathf.Pi));
        }
    }

    internal void Frame(ref Vector3 target,ref float zoom)
    {
        float wide = 1-Mathf.SmoothStep(.12f,Duration,_age);
        target.Y += 31*wide;
        zoom += 45*wide;
        if (!Leaving && _discovery.HasValue)
        {
            target.X += 38*wide;
            zoom += 53*wide;
        }
    }
}
