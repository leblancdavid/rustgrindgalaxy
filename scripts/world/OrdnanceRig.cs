using Godot;

internal partial class OrdnanceRig : Node3D
{
    internal MeshInstance3D Eye;
    internal Node3D Wheel;
    internal readonly MeshInstance3D[] Gauge = new MeshInstance3D[5];
    internal readonly Node3D[] Pods = new Node3D[2];
    internal readonly MeshInstance3D[] Lenses = new MeshInstance3D[2];
    internal readonly float[] Kick = new float[2];
    private float _roll, _extension, _clock, _bank, _lift;
    private float _lastCharge = float.NaN;
    private bool _dim;
    private float? _lastX;
    private GroundStride _suspension;

    internal float Roll(BombBot bot, float dt, GameSettings settings)
    {
        _clock += dt;
        float travel = bot.GlobalPosition.X-(_lastX ?? bot.GlobalPosition.X);
        _lastX = bot.GlobalPosition.X;
        if (!settings.ReducedMotion && Mathf.Abs(travel)<12) _roll = Mathf.PosMod(_roll-travel/12,Mathf.Tau);
        Wheel.Rotation = Vector3.Back*_roll;
        _suspension.Advance(bot,1,1,.25f,55,dt);
        float remaining = Mathf.Clamp(bot.FuseRemaining/Mathf.Max(.01f,bot.SelfDestructTimer),0,1);
        for (int i=0;i<Gauge.Length;i++)
            Gauge[i].Visible = bot.FuseRemaining >= 0 && i <= remaining*Gauge.Length;
        float charge = bot.FuseRemaining < 0 ? 0 : 1-remaining;
        Eye.SetInstanceShaderParameter("windup",settings.ReducedFlash ? 0 : charge);
        float scan = settings.ReducedMotion ? 0 : Mathf.Sin(_clock*3+bot.MotionPhase)*(1-charge);
        Eye.Position = new(1.45f*scan,1+.53f*scan,13);
        Wheel.Position = settings.ReducedMotion ? default :
            new(0,.86f*_suspension.Air-.93f*_suspension.Land+.34f*charge*Mathf.Sin(_clock*21),0);
        return charge;
    }

    internal void Aim(CombatDroneEnemy drone, Vector2 target, float dt, GameSettings settings, float facing)
    {
        _clock += dt;
        // Hand off to the Keeper's marked strike once the press starts.
        bool armed = drone.BurstWarning && !drone.PressWarning && (!drone.IsGuardian || drone.Engaged);
        float charge = armed ? drone.BurstCharge : -1;
        _extension = Mathf.Lerp(_extension,armed ? 1 : 0,1-Mathf.Exp(-13*dt));
        if (_lastCharge!=charge || _dim!=settings.ReducedFlash)
        {
            _lastCharge = charge;
            _dim = settings.ReducedFlash;
            Eye.SetInstanceShaderParameter("windup",_dim || !armed ? 0 : .35f+.65f*charge);
            foreach (var lens in Lenses)
            {
                lens.SetInstanceShaderParameter("charge",charge);
                lens.SetInstanceShaderParameter("dim",_dim);
            }
        }
        float rise = Mathf.Clamp((drone.GlobalPosition.Y-target.Y)/90,-1,1);
        float scan = settings.ReducedMotion ? 0 : Mathf.Sin(_clock*3+drone.MotionPhase)*(1-_extension);
        _bank = Mathf.Lerp(_bank,Mathf.Clamp(drone.Velocity.X/110,-1,1),1-Mathf.Exp(-7*dt));
        _lift = Mathf.Lerp(_lift,Mathf.Clamp(-drone.Velocity.Y/110,-1,1),1-Mathf.Exp(-9*dt));
        Eye.Position = new(1.5f*facing+scan,rise,drone.IsGuardian ? 13 : 11);
        for (int i=0;i<2;i++)
        {
            int side = i*2-1;
            float open = _extension*(settings.ReducedMotion ? .35f : 1);
            Kick[i] = settings.ReducedMotion ? 0 : Kick[i]*Mathf.Exp(-17*dt);
            float trim = settings.ReducedMotion ? 0 : (_lift-.92f*side*_bank+.51f*side*scan)*(1-open);
            Pods[i].Position = new(side*(13+2*open-3*Kick[i]),-7-3*open+2*Kick[i]+trim,0);
            Pods[i].Rotation = Vector3.Back*(side*(.18f*open-.39f*Kick[i]+trim*.13f));
        }
    }
}

public sealed partial class PlaceholderModels
{
    private ArrayMesh _tread;
    private readonly ShaderMaterial _burstLens = new() { Shader = GD.Load<Shader>("res://scripts/world/BurstLens.gdshader") };
    private readonly ShaderMaterial _warning = new() {
        Shader = GD.Load<Shader>("res://scripts/world/AttackWarning.gdshader"), RenderPriority = 1 };

    internal MeshInstance3D AttackWarning(Node3D parent,bool path = false)
    {
        var cue = new MeshInstance3D {
            Name = path ? "AttackPath" : "WarningRing", Mesh = _halo, MaterialOverride = _warning,
            Visible = false, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(cue);
        if (path) cue.SetInstanceShaderParameter("path",true);
        return cue;
    }

    internal MeshInstance3D BurstLens(Node3D mount, int side, Vector3? optic = null)
    {
        // Pod lenses face inward along local +X. A sensor already has glass:
        // mount just the charge marks in front of it, on the same moving joint.
        var lens = new MeshInstance3D
        {
            Name = "BurstLens", Mesh = _halo, MaterialOverride = _burstLens,
            Position = optic+Vector3.Back*1.45f ?? new Vector3(0,-2,12),
            Scale = new(-side*24,12,1), Visible = optic==null,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        mount.AddChild(lens);
        if (optic!=null)
        {
            PairAcrossHull(lens);
            lens.SetInstanceShaderParameter("sensor",true);
        }
        return lens;
    }

    private OrdnanceRig Bomb(RobotPaint? colors)
    {
        var bot = new OrdnanceRig { Name = "Roller", Wheel = new Node3D { Name = "Tread" } };
        bot.AddChild(bot.Wheel);
        if (_tread == null)
        {
            using var rim = new ArmorDetails(paired:true);
            rim.Disc(ArmorDetails.Carbon,7,default,11.4f,14);
            for (int i=0;i<16;i++)
            {
                var axis = Vector2.FromAngle(i*Mathf.Tau/16);
                rim.Bar(i%4==0 ? ArmorDetails.Brass : ArmorDetails.Iron,8,axis*9,axis*12.5f,3.9f,16);
            }
            _tread = rim.Bake();
        }
        Fit(bot.Wheel,_tread);
        Plating(bot,default,new(19,19,19),colors?.Secondary ?? new Color("ae3827"),shape:MobShape.Orb);
        using var shell = new ArmorDetails(paired:true);
        shell.Disc(ArmorDetails.Iron,10,default,9.8f,4,ArmorDetails.Mark.Bezel);
        shell.Disc(colors?.Primary ?? new Color("bd452d"),10.6f,default,8.7f,1);
        shell.Bar(Ink,11.7f,new(-6.5f,-4),new(6.5f,-4),4.4f,2);
        for (int s=-1;s<=1;s+=2)
            shell.Hinge(new(s*8,1),11,2.2f);
        shell.Grille(colors?.Trim ?? ArmorDetails.Iron,11,1,new(0,5.9f),7.5f,3.1f);
        Fit(bot,shell.Bake());
        PairAcrossHull(Cowl(bot,new(0,1,11),new(13,5,3),Ink));
        bot.Eye = Cowl(bot,new(0,1,13),new(8,3,2),Red,profile:LensShell);
        PairAcrossHull(bot.Eye);
        bot.Eye.MaterialOverride = _optic;
        var gauge = new Node3D { Name = "Fuse" };
        bot.AddChild(gauge);
        for (int i=0;i<5;i++)
        {
            var cell = Box(gauge,new((i-2)*2.5f,-4,12),new(1.7f,2.8f,1),Ink,-.22f);
            PairAcrossHull(cell);
            cell.MaterialOverride = _lighting.Lens(i<2 ? Red : Gold);
            cell.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            bot.Gauge[i] = cell;
        }
        return bot;
    }
}
