using Godot;

internal partial class OrdnanceRig : Node3D
{
    internal MeshInstance3D Eye;
    internal Node3D Wheel;
    internal readonly MeshInstance3D[] Gauge = new MeshInstance3D[5];
    internal readonly Node3D[] Pods = new Node3D[2];
    internal readonly float[] Kick = new float[2];
    private float _roll, _extension;

    internal void Roll(BombBot bot, float dt, GameSettings settings)
    {
        if (!settings.ReducedMotion)
        {
            _roll = Mathf.PosMod(_roll-bot.Velocity.X*dt/12,Mathf.Tau);
            Wheel.Rotation = Vector3.Back*_roll;
        }
        float remaining = Mathf.Clamp(bot.FuseRemaining/Mathf.Max(.01f,bot.SelfDestructTimer),0,1);
        for (int i=0;i<Gauge.Length;i++)
            Gauge[i].Visible = bot.FuseRemaining >= 0 && i <= remaining*Gauge.Length;
        float charge = bot.FuseRemaining < 0 ? 0 : 1-remaining;
        Eye.SetInstanceShaderParameter("windup",settings.ReducedFlash ? 0 : charge);
    }

    internal void Aim(CombatDroneEnemy drone, Vector2 target, float dt, GameSettings settings)
    {
        float load = drone.BurstWarning ? 1 : 0;
        _extension = Mathf.Lerp(_extension,load,1-Mathf.Exp(-13*dt));
        Eye.SetInstanceShaderParameter("windup",settings.ReducedFlash ? 0 : _extension);
        float rise = Mathf.Clamp((drone.GlobalPosition.Y-target.Y)/90,-1,1);
        Eye.Position = new(1.5f,rise,drone.IsGuardian ? 13 : 11);
        for (int i=0;i<2;i++)
        {
            int side = i*2-1;
            float open = _extension*(settings.ReducedMotion ? .35f : 1);
            Kick[i] = settings.ReducedMotion ? 0 : Kick[i]*Mathf.Exp(-17*dt);
            Pods[i].Position = new(side*(13+2*open-3*Kick[i]),-7-3*open+2*Kick[i],6);
            Pods[i].Rotation = Vector3.Back*(side*(.18f*open-.39f*Kick[i]));
        }
    }
}

public sealed partial class PlaceholderModels
{
    private ArrayMesh _tread;

    private OrdnanceRig Bomb(RobotPaint? colors)
    {
        var bot = new OrdnanceRig { Name = "Roller", Wheel = new Node3D { Name = "Tread" } };
        bot.AddChild(bot.Wheel);
        if (_tread == null)
        {
            using var rim = new ArmorDetails();
            rim.Disc(ArmorDetails.Carbon,7,default,11.4f,14);
            for (int i=0;i<16;i++)
            {
                var axis = Vector2.FromAngle(i*Mathf.Tau/16);
                rim.Bar(i%4==0 ? ArmorDetails.Brass : ArmorDetails.Iron,8,axis*9,axis*12.5f,3.9f,16);
                var tooth = axis.Orthogonal();
                rim.Bar(ArmorDetails.Carbon,8.22f,axis*10.5f-tooth,axis*11.5f+tooth,.72f,1);
                if (i%4==0) rim.Bar(ArmorDetails.Alloy,8.4f,axis*11-tooth,axis*12+tooth,.53f);
            }
            _tread = rim.Bake();
        }
        Fit(bot.Wheel,_tread);
        Plating(bot,default,new(19,19,19),colors?.Secondary ?? new Color("ae3827"),shape:MobShape.Orb);
        using var shell = new ArmorDetails();
        shell.Disc(ArmorDetails.Iron,10,default,9.8f,2);
        shell.Disc(colors?.Primary ?? new Color("bd452d"),10.6f,default,8.7f,1);
        shell.Bar(Ink,11,new(-6,-4),new(6,-4),4);
        for (int s=-1;s<=1;s+=2)
        {
            shell.Hinge(new(s*8,1),11,2.2f);
            shell.Bar(ArmorDetails.Carbon,11,new(s*3,6),new(s*7,3),1.42f);
            shell.Bar(ArmorDetails.Brass,11.3f,new(s*4,5.3f),new(s*6,3.8f),.74f);
            shell.Bar(ArmorDetails.Iron,11.3f,new(s*6,-2),new(s*5,-6),1.5f);
        }
        shell.Bar(ArmorDetails.Carbon,11,new(-3,-7),new(3,-7),1);
        shell.Bar(colors?.Trim ?? ArmorDetails.Alloy,11,new(-4,6),new(4,6),1.3f);
        Fit(bot,shell.Bake());
        Hull(bot,new(0,1,11),new(13,5,3),Ink);
        bot.Eye = Hull(bot,new(0,1,13),new(8,3,2),Red);
        bot.Eye.MaterialOverride = _optic;
        var gauge = new Node3D { Name = "Fuse" };
        bot.AddChild(gauge);
        for (int i=0;i<5;i++)
        {
            var cell = Box(gauge,new((i-2)*2.5f,-4,12),new(1.7f,2.8f,1),Ink,-.22f);
            cell.MaterialOverride = _lighting.Lens(i<2 ? Red : Gold);
            cell.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            bot.Gauge[i] = cell;
        }
        return bot;
    }
}
