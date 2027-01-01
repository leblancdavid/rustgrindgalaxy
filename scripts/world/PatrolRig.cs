using Godot;

// Walk with the simulation body. Knockback can leave velocity on a blocked
// patrol or a stationary target. Neither should keep stepping in place.
internal struct GroundStride
{
    private float? _lastX;
    private float _pace, _fallSpeed, _landAge, _impact;
    internal float Phase { get; private set; }
    internal float Air { get; private set; }
    internal float Rise { get; private set; }
    internal float Land { get; private set; }
    internal bool Footfall { get; private set; }

    internal float Advance(EnemyBase actor,float facing,float size,float rate,float speed,float dt)
    {
        float x = actor.GlobalPosition.X;
        float travel = (x-(_lastX ?? x))*facing/size;
        _lastX = x;
        if (Mathf.Abs(travel)>12) travel = 0; // Repositioned between samples.
        bool airborne = actor.CanProcess() && !actor.IsOnFloor();
        Footfall = !airborne && _fallSpeed>50;
        if (Footfall)
        {
            _impact = Mathf.Clamp((_fallSpeed-50)/215,0,1);
            _landAge = 0;
        }
        _fallSpeed = airborne ? actor.Velocity.Y : 0;
        _landAge += dt;
        Land = _impact*Mathf.Sin(_landAge*23)*Mathf.Exp(-_landAge*11)*1.8f;
        Air = Mathf.Lerp(Air,airborne ? 1 : 0,1-Mathf.Exp(-25*dt));
        Rise = Mathf.Lerp(Rise,Mathf.Clamp(-_fallSpeed/220,-1,1),1-Mathf.Exp(-18*dt));
        if (airborne || actor.CanProcess() && actor.CurrentState==EnemyState.Stagger) travel = 0;
        // Opposite soles plant on alternate zero crossings of the lift.
        float before = Phase;
        Phase = Mathf.PosMod(Phase+travel*rate,Mathf.Tau);
        if (travel != 0 && Mathf.Cos(before)*Mathf.Cos(Phase) < 0) Footfall = true;
        // Smooth before clamping: a fast renderer can sample the same
        // physics position several times between consecutive steps.
        float pace = Mathf.Abs(travel)/Mathf.Max(.001f,speed*dt);
        _pace = Mathf.Lerp(_pace,pace,1-Mathf.Exp(-15*dt));
        return Mathf.Min(1,_pace);
    }
}

internal partial class PatrolRig : Node3D
{
    internal readonly Node3D Left = new(), Right = new();
    internal Node3D Head;
    internal readonly Node3D[] Boots = new Node3D[2];
    internal readonly (Node3D Shoulder, Node3D Fist, MeshInstance3D Light)[] Arms = new (Node3D,Node3D,MeshInstance3D)[2];
    internal Vector3 Knuckles(float side) => Arms[side<0 ? 0 : 1].Light.GlobalPosition;
    internal float Kick;
    internal float Windup { get; private set; }
    private float _phase, _follow, _look, _lift, _bank;
    private GroundStride _stride;
    internal bool Footfall => _stride.Footfall;

    internal void Pose(EnemyBase enemy, Vector2 target, float time, float delta, bool reduced, Vector2 push, float fall, FacingTurn turn)
    {
        float clock = enemy.MotionPhase+time;
        if (enemy is RaiderEnemy raider)
        {
            float pace = _stride.Advance(enemy,raider.LookDirection,1,.25f,42,delta);
            _phase = _stride.Phase;
            float hit = push.X*raider.LookDirection;
            float down = Mathf.Abs(fall);
            float air = reduced ? 0 : _stride.Air;
            float land = reduced ? 0 : _stride.Land;
            float walk = reduced ? 0 : pace*(1-raider.Strike)*(1-air)*(1-down);
            float step = Mathf.Sin(_phase)*walk;
            float idle = reduced ? 0 : (1-walk)*(1-down)*Mathf.Sin(clock*3.4f+.4f*Mathf.Sin(clock*1.7f));
            float wind = Windup = reduced ? raider.Windup : Mathf.Lerp(Windup,raider.Windup,1-Mathf.Exp(-22*delta));
            // Pivot at the ankle. A planted sole stays flat while the shin
            // swings over it; the toe rolls forward only during the return.
            void Leg(Node3D leg,Node3D boot,float side)
            {
                float angle = -side*(.19f+.49f*step+.23f*wind+.32f*land+.36f*push.Length())
                    -.32f*hit+air*(.48f*side-.54f*_stride.Rise)+down*(.53f*side-.21f);
                float swing = Mathf.Max(0,-side*Mathf.Cos(_phase));
                float pivot = Mathf.Max(0,side*turn.Lead)*(1-down)*(1-air);
                float lift = Mathf.Max(swing*swing*walk,.85f*pivot);
                float toe = .52f*lift*step*side+air*(.27f*side-.36f*_stride.Rise)+down*angle;
                float ankle = 3*Mathf.Cos(toe)-Mathf.Sin(toe)+4.5f*Mathf.Abs(Mathf.Sin(toe));
                float y = 9*Mathf.Cos(angle)+ankle+2.65f*lift+air*(2+side*_stride.Rise);
                leg.Position = new(-side*3,y,side*4.3f);
                leg.Rotation = Vector3.Back*angle;
                boot.Rotation = Vector3.Back*(toe-angle);
            }
            Leg(Left,Boots[0],-1);
            Leg(Right,Boots[1],1);
            _follow = Mathf.Lerp(_follow,raider.Strike,1-Mathf.Exp(-16*delta));
            float lag = reduced ? 0 : _follow-raider.Strike;
            float swingArc = raider.Uppercut ? 1.64f : 1.22f;
            float aim = Mathf.Atan2(-target.Y+enemy.GlobalPosition.Y-23,Mathf.Max(30,Mathf.Abs(target.X-enemy.GlobalPosition.X)));
            _look = Mathf.Lerp(_look,Mathf.Clamp(aim,-.52f,.61f),1-Mathf.Exp(-9*delta));
            Head.Rotation = new(0,.11f*idle+.32f*turn.Lead,.55f*_look+.057f*idle-.24f*hit+.13f*wind+.18f*land-.25f*down);
            Head.Position = new(0,23+.36f*idle-.9f*land-.6f*wind,0);
            // Transfer the guard between the two shoulders as the raider pivots.
            // Swing the near fist so the torso cannot hide a leftward punch.
            float shoulder = 19+.62f*walk*Mathf.Cos(_phase*2)+.58f*idle-land;
            float strike = raider.Strike;
            float punch = -.22f+(swingArc+.46f)*strike+.51f*lag-.5f*wind
                +.12f*idle+.68f*air-.59f*hit+.49f*land+down*(1.14f-.52f*fall*raider.LookDirection);
            float guard = .48f+.42f*wind-1.12f*strike+.42f*air;
            float wrist = .35f*wind+.28f*lag-.18f*land-.32f*hit+strike*(raider.Uppercut ? -.65f : -.83f);
            for (int i=0;i<2;i++)
            {
                float side = i*2-1;
                float near = .5f+.5f*side*turn.Side;
                float reach = Mathf.Lerp(-2*strike,5*strike+lag*3-1.9f*wind,near);
                var (arm,fist,_) = Arms[i];
                arm.Position = new(-1+reach,shoulder-2*strike*near,side*10);
                arm.Rotation = Vector3.Back*(Mathf.Lerp(guard,punch,near)+side*.34f*step);
                fist.Rotation = Vector3.Back*(Mathf.Lerp(.21f,wrist,near)-side*.15f*step);
            }
        }
        else
        {
            float ease = 1-Mathf.Exp(-10*delta);
            _lift = Mathf.Lerp(_lift,Mathf.Clamp(-enemy.Velocity.Y/86,-1,1),ease);
            _bank = Mathf.Lerp(_bank,Mathf.Clamp(enemy.Velocity.X/46,-1,1)+.51f*Mathf.Sin(clock*4.6f),ease);
            _phase = reduced ? 0 : Mathf.PosMod(_phase+delta*(13+_lift*5+Kick*6),Mathf.Tau);
            Left.Rotation = Vector3.Up*_phase;
            Right.Rotation = -Left.Rotation;
            Kick = reduced ? 0 : Kick*Mathf.Exp(-17*delta);
            float bank = reduced ? 0 : _bank;
            float y = reduced ? 12 : 12+Kick*2.6f+_lift*1.6f;
            Left.Position = new(-15,Mathf.Clamp(y+bank,10.7f,16),0);
            Right.Position = new(15,Mathf.Clamp(y-bank,10.7f,16),0);
        }
    }
}

public sealed partial class PlaceholderModels
{
    private ArrayMesh _scrap, _raiderGlove, _raiderBoot, _raiderHead, _raiderArm;
    private readonly System.Collections.Generic.Dictionary<Color,(ArrayMesh Chest,ArrayMesh Shin)> _raiderArmor = new();

    private ArrayMesh ScrapGear()
    {
        if (_scrap == null)
        {
            using var gear = new ArmorDetails(paired:true);
            for (int i=0;i<8;i++)
            {
                var axis = Vector2.FromAngle(i*Mathf.Pi/4);
                var across = axis.Orthogonal();
                gear.Plate(ArmorDetails.Brass,2,4,axis*5-across*1.83f,axis*7.56f-across*1.36f,
                    axis*8-across,axis*8+across,axis*7.56f+across*1.36f,axis*5+across*1.83f);
                if (i%2==1) gear.Disc(ArmorDetails.Brass,2.62f,axis*4.87f,.41f,.45f);
            }
            gear.Disc(ArmorDetails.Iron,2.4f,default,6,5,ArmorDetails.Mark.Bezel);
            gear.Disc(Ink,2.58f,default,4.44f,1);
            gear.Disc(ArmorDetails.Alloy,2.9f,default,4,1);
            gear.Disc(Ink,3.2f,default,2.8f,1);
            _scrap = gear.Bake();
        }
        return _scrap;
    }

    private void BuildScrap(Node3D root)
    {
        root.Name = "ScrapGear";
        Fit(root,ScrapGear());
        PairAcrossHull(Strip(root,new(0,0,3.5f),new(3.8f,3.8f,1),Gold,.78f));
    }

    // Batch plates by joint. Only the chest and shin fittings need a paint variant.
    private static (ArrayMesh Chest,ArrayMesh Shin) RaiderArmor(Color rust)
    {
        using var armor = new ArmorDetails(paired:true);
        armor.Panel(rust,7,4,ArmorDetails.Mark.Runner,new(.6f,16.7f),new(3.4f,2.8f),
            new(-7.6f,18.5f),new(-6,20),new(6.4f,20),new(7.5f,18.4f),new(6,15),
            new(4.5f,13.7f),new(-3,12.3f),new(-5,13.3f));
        armor.Bar(ArmorDetails.Iron,7,new(-4,11),new(4,11),2,7);
        using var shin = new ArmorDetails(paired:true);
        shin.Plate(Steel,3,6,new(-3,0),new(3,0),new(3,-7),new(2,-9),new(-2,-9),new(-3,-7));
        shin.Panel(rust,4,2,ArmorDetails.Mark.Runner,new(1,-3.76f),new(1.62f,1.14f),
            new(-2.4f,-3.4f),new(-1.3f,-2.2f),new(2.6f,-2.2f),new(4,-3.8f),
            new(3.6f,-6.3f),new(2.6f,-7.3f),new(-1.4f,-6.6f),new(-2.4f,-5.5f));
        shin.Bar(Ink,4.1f,new(-.8f,-5.2f),new(2,-5.6f),.85f,.52f);
        return (armor.Bake(),shin.Bake());
    }

    private static ArrayMesh RaiderHead()
    {
        using var head = new ArmorDetails(paired:true);
        head.Hinge(new(-5,3),8,2.7f);
        head.Solid(Bracer,new(3,-1.61f,0),new(14.5f,4.6f,14.7f),ArmorDetails.Iron,Ink);
        head.Grille(ArmorDetails.Iron,8.4f,4,new(4.6f,-1.1f),9,3.5f);
        head.Plate(ArmorDetails.Iron,1.6f,2,new(-5,3),new(-7.24f,3),new(-9.84f,11.3f),
            new(-9.54f,12.4f),new(-8.7f,12.4f),new(-7.67f,11.25f));
        head.Bar(ArmorDetails.Brass,1.7f,new(-9.4f,10),new(-7.8f,10.45f),.68f,2);
        return head.Bake();
    }

    private static ArrayMesh RaiderArm()
    {
        using var arm = new ArmorDetails(paired:true);
        arm.Plate(Steel,2.5f,5,new(-2.5f,1),new(2.5f,1),new(2.5f,-7),new(1,-9),new(-2,-9));
        arm.Disc(Ink,3.8f,default,3.8f,4);
        arm.Hinge(default,4,3.6f);
        return arm.Bake();
    }

    private static ArrayMesh RaiderBoot()
    {
        using var boot = new ArmorDetails(paired:true);
        boot.Plate(Ink,3.5f,7,new(-3.5f,.48f),new(-2.6f,1.13f),new(1.5f,1.8f),new(4.5f,.6f),
            new(5.5f,-.5f),new(5.4f,-1.96f),new(4.8f,-2.5f),new(-2.9f,-2.5f),new(-3.5f,-1.83f));
        boot.Plate(ArmorDetails.Iron,3.8f,7.6f,new(2.3f,1.5f),new(4.42f,.71f),new(5.24f,.1f),
            new(5.5f,-.42f),new(5.5f,-1.2f),new(2,-.8f));
        // Leave a narrow notch between the four rubber ribs at full stride.
        for (int i=0;i<4;i++)
        {
            float x = -2.35f+2.18f*i;
            boot.Plate(ArmorDetails.Carbon,3.52f,7,new(x-1.15f,-1.97f),new(x+1.08f,-1.97f),
                new(x+.77f,-3),new(x-.98f,-3));
        }
        boot.Hinge(default,4,2.1f);
        return boot.Bake();
    }

    private static ArrayMesh RaiderGlove()
    {
        using var fist = new ArmorDetails(paired:true);
        fist.Solid(Knuckle,new(5.68f,-3,0),new(3.65f,9,8.25f),Ink,ArmorDetails.Seal);
        fist.Hinge(default,4,2.4f);
        for (int i=-1;i<=1;i++)
            fist.Solid(Knuckle,new(i==0 ? 6.24f : 5.92f,-3+i*3,0),new(3.85f,2.5f,8.8f),
                ArmorDetails.Iron,ArmorDetails.Carbon);
        return fist.Bake();
    }

    private PatrolRig Raider(RobotPaint? colors)
    {
        var bot = new PatrolRig { Name = "Raider" };
        var rust = colors?.Primary ?? new Color("b5482d");
        Plating(bot,new(0,16,0),new(16,13,13),colors?.Secondary ?? Ink,shape:MobShape.Chest)
            .PrintPanel(end:PanelPrint.Pack);
        bot.Head = new Node3D { Name = "Head", Position = new(0,23,0) };
        bot.AddChild(bot.Head);
        Plating(bot.Head,new(1,3,0),new(18,13,15),rust,shape:MobShape.Helmet)
            .PrintPanel(end:PanelPrint.Fairing,top:PanelPrint.Raider);
        Cowl(bot.Head,new(4,3,0),new(15.5f,6.5f,17.6f),Ink,profile:LensShell);
        var lens = Cowl(bot.Head,new(6.25f,3,0),new(12,3.1f,19),Red,profile:LensShell);
        lens.MaterialOverride = _optic;
        lens.SetInstanceShaderParameter("aperture_kind",5);
        Fit(bot.Head,_raiderHead ??= RaiderHead());
        if (!_raiderArmor.TryGetValue(rust,out var armor)) _raiderArmor[rust] = armor = RaiderArmor(rust);
        Fit(bot,armor.Chest);
        for (int s=-1;s<=1;s+=2)
        {
            int i = (s+1)/2;
            var leg = s<0 ? bot.Left : bot.Right;
            leg.Name = s<0 ? "LeftLeg" : "RightLeg";
            bot.AddChild(leg);
            leg.Position = new(-s*3,12,s*4.3f);
            Fit(leg,armor.Shin);
            var boot = bot.Boots[i] = new MeshInstance3D { Name="Boot", Position=Vector3.Down*9,
                Mesh=_raiderBoot ??= RaiderBoot(), MaterialOverride=_hardware };
            leg.AddChild(boot);

            var arm = new Node3D { Name=s<0 ? "Guard" : "Gauntlet", Position=new(-1,19,s*10) };
            bot.AddChild(arm);
            Fit(arm,_raiderArm ??= RaiderArm());
            var fist = new Node3D { Name="Fist", Position=Vector3.Down*8 };
            arm.AddChild(fist);
            Plating(fist,new(2,-3,0),new(9.6f,8.5f,7.7f),rust,shape:MobShape.Bracer)
                .PrintPanel(PanelPrint.Fist,PanelPrint.Vent);
            Fit(fist,_raiderGlove ??= RaiderGlove());
            var light = Strip(fist,new(6,-3,s*4.4f),new(1.7f,6,1),colors?.Accent ?? Gold);
            light.Name = "Knuckles";
            light.Mesh = LensShell;
            bot.Arms[i] = (arm,fist,light);
        }
        return bot;
    }

    private PatrolRig Scout(RobotPaint? colors)
    {
        var bot = new PatrolRig { Name = "Scout" };
        Plating(bot,default,new(24,19,17),colors?.Primary ?? Steel,shape:MobShape.Orb)
            .PrintPanel(end:PanelPrint.Fairing,top:PanelPrint.Engine);
        Cowl(bot,default,new(15,10,19),Ink);
        var lens = Cowl(bot,new(1,0,10),new(9,5,3),Red,profile:LensShell);
        PairAcrossHull(lens);
        lens.MaterialOverride = _optic;
        using var shell = new ArmorDetails(paired:true);
        shell.Panel(colors?.Trim ?? ArmorDetails.Alloy,9,6,ArmorDetails.Mark.Intake,new(0,6.45f),new(5,1.98f),
            new(-10,6),new(-6,9),new(6,9),new(10,6),new(6,4),new(-6,4));
        shell.Bar(ArmorDetails.Iron,9,new(-6,-5),new(6,-5),2,4);
        for (int s=-1;s<=1;s+=2)
        {
            var rotor = s<0 ? bot.Left : bot.Right;
            rotor.Name = s<0 ? "PortRotor" : "StarboardRotor";
            bot.AddChild(rotor);
            rotor.Position = new(s*15,12,0);
            Plating(bot,new(s*14,3,0),new(8,13,10),colors?.Secondary ?? Ink,-s*.22f,shape:MobShape.Cylinder);
            shell.Hinge(new(s*12,3),5.8f,3.5f);
            Strip(bot,new(s*13,-4,0),new(5,2,6),colors?.Accent ?? Gold);
            // The spindle telescopes into a fixed bearing even at full recoil.
            Plating(bot,new(s*15,8,0),new(6,3,7),ArmorDetails.Iron,shape:MobShape.Cylinder);
            Plating(rotor,new(0,-4,0),new(2.9f,8,2.9f),ArmorDetails.Alloy,shape:MobShape.Cylinder).Name = "Spindle";
            Plating(rotor,default,new(5,4,5),Steel,shape:MobShape.Cylinder);
            Plating(rotor,Vector3.Up*2,new(3,1.4f,3),ArmorDetails.Brass,shape:MobShape.Cylinder);
            for (int i=0;i<3;i++)
            {
                float a = i*Mathf.Tau/3;
                var blade = Hull(rotor,new(6*Mathf.Cos(a),0,-6*Mathf.Sin(a)),new(9,1.4f,3),ArmorDetails.Brass);
                blade.Rotation = new(.25f,a,0);
            }
        }
        Fit(bot,shell.Bake());
        return bot;
    }
}
