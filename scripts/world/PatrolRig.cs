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

    internal float Advance(EnemyBase actor,float facing,float size,float rate,float speed,float dt)
    {
        float x = actor.GlobalPosition.X;
        float travel = (x-(_lastX ?? x))*facing/size;
        _lastX = x;
        if (Mathf.Abs(travel)>12) travel = 0; // Repositioned between samples.
        bool airborne = actor.CanProcess() && !actor.IsOnFloor();
        if (!airborne && _fallSpeed>50)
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
        Phase = Mathf.PosMod(Phase+travel*rate,Mathf.Tau);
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
    internal Node3D Arm, Head;
    internal float Kick;
    private float _phase, _follow, _look;
    private GroundStride _stride;

    internal void Pose(EnemyBase enemy, Vector2 target, float time, float delta, bool reduced, Vector2 push, float fall)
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
            float wind = raider.Windup;
            // Lift only the returning foot. Drop the hip as the leg swings
            // out so the planted boot stays on the deck.
            void Leg(Node3D leg,float side)
            {
                float angle = -side*(.19f+.49f*step+.23f*wind+.32f*land+.36f*push.Length())
                    -.32f*hit+air*(.48f*side-.54f*_stride.Rise)+down*(.53f*side-.21f);
                float swing = Mathf.Max(0,-side*Mathf.Cos(_phase));
                float y = 12*Mathf.Cos(angle)-Mathf.Sin(angle)+Mathf.Abs(4.5f*Mathf.Sin(angle))+2.5f*swing*swing*walk;
                leg.Position = new(-side*3,y+air*(2+side*_stride.Rise),side*3);
                leg.Rotation = Vector3.Back*angle;
            }
            Leg(Left,-1);
            Leg(Right,1);
            _follow = Mathf.Lerp(_follow,raider.Strike,1-Mathf.Exp(-16*delta));
            float lag = reduced ? 0 : _follow-raider.Strike;
            float swingArc = raider.Uppercut ? 1.64f : 1.22f;
            float aim = Mathf.Atan2(-target.Y+enemy.GlobalPosition.Y-23,Mathf.Max(30,Mathf.Abs(target.X-enemy.GlobalPosition.X)));
            _look = Mathf.Lerp(_look,Mathf.Clamp(aim,-.52f,.61f),1-Mathf.Exp(-9*delta));
            Head.Rotation = new(0,.11f*idle,.55f*_look+.057f*idle-.24f*hit+.13f*wind+.18f*land-.25f*down);
            Head.Position = new(0,23+.36f*idle-.9f*land-.6f*wind,0);
            Arm.Position = new(-6+10*raider.Strike+lag*3-1.9f*wind,
                19-2*raider.Strike+.62f*walk*Mathf.Cos(_phase*2)+.58f*idle-land,10);
            Arm.Rotation = Vector3.Back*(.24f-.34f*step+swingArc*raider.Strike+.51f*lag-.5f*wind
                +.12f*idle+.68f*air-.59f*hit+.49f*land+down*(1.14f-.52f*fall*raider.LookDirection));
        }
        else
        {
            float lift = Mathf.Clamp(-enemy.Velocity.Y/86,-1,1);
            _phase = reduced ? 0 : Mathf.PosMod(_phase+delta*(13+lift*5+Kick*6),Mathf.Tau);
            Left.Rotation = Vector3.Up*_phase;
            Right.Rotation = -Left.Rotation;
            Kick = reduced ? 0 : Kick*Mathf.Exp(-17*delta);
            float bank = reduced ? 0 : Mathf.Clamp(enemy.Velocity.X/46,-1,1)+.51f*Mathf.Sin(clock*4.6f);
            float y = reduced ? 10 : 10+Kick*4+lift*2;
            Left.Position = new(-15,y+bank,0);
            Right.Position = new(15,y-bank,0);
        }
    }
}

public sealed partial class PlaceholderModels
{
    private ArrayMesh _scrap, _raiderGlove;
    private readonly System.Collections.Generic.Dictionary<Color,ArrayMesh> _raiderArmor = new();

    private ArrayMesh ScrapGear()
    {
        if (_scrap == null)
        {
            using var gear = new ArmorDetails();
            for (int i=0;i<8;i++)
            {
                var axis = Vector2.FromAngle(i*Mathf.Pi/4);
                gear.Bar(ArmorDetails.Brass,2,axis*4,axis*8,3,4);
            }
            gear.Disc(ArmorDetails.Iron,2.4f,default,6,5);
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
        Strip(root,new(0,0,3.6f),new(3,3,1),Gold,.78f);
        Halo(root,Gold,27,27);
    }

    private static ArrayMesh RaiderArmor(Color rust)
    {
        using var armor = new ArmorDetails();
        armor.Plate(rust,7,3,new(-8,20),new(8,20),new(6,14),new(-4,12));
        armor.Bar(ArmorDetails.Brass,8,new(2,18),new(6,18),2);
        armor.Hinge(new(-6,19),9,4);
        armor.Hinge(new(-5,26),8,2.7f);
        armor.Bar(Ink,9,new(1,22),new(8,22),2.5f);
        for (int i=0;i<3;i++)
            armor.Bar(ArmorDetails.Alloy,9.4f,new(2+i*2,21),new(3+i*2,23),.82f);
        armor.Bar(Ink,8,new(-3,15),new(5,14),1);
        armor.Bar(ArmorDetails.Iron,8,new(-1,11),new(4,11),2);
        armor.Disc(ArmorDetails.Alloy,8,new(5,16),.7f);
        return armor.Bake();
    }

    private static ArrayMesh RaiderGlove()
    {
        using var gauntlet = new ArmorDetails();
        gauntlet.Bar(Ink,3,new(-.7f,-2),new(-.7f,-7),2);
        gauntlet.Bar(ArmorDetails.Brass,3.3f,new(-.7f,-2),new(-.7f,-7),1);
        gauntlet.Hinge(new(0,-8),4,2.4f);
        for (int i=0;i<2;i++)
            gauntlet.Bar(ArmorDetails.Alloy,4,new(-1+i*2,-14),new(i*2,-11),1);
        return gauntlet.Bake();
    }

    private PatrolRig Raider(RobotPaint? colors)
    {
        var bot = new PatrolRig { Name = "Raider" };
        var rust = colors?.Primary ?? new Color("b5482d");
        Plating(bot,new(0,16,0),new(16,13,12),colors?.Secondary ?? Ink);
        bot.Head = new Node3D { Name = "Head", Position = new(0,23,0) };
        bot.AddChild(bot.Head);
        Plating(bot.Head,new(1,3,0),new(17,12,14),rust);
        Hull(bot.Head,new(4,3,6),new(15,6,5),Ink);
        Hull(bot.Head,new(6,3,9),new(9,3,2),Red).MaterialOverride = _optic;
        Hull(bot.Head,new(2.5f,7.5f,8.5f),new(15,1.6f,1),ArmorDetails.Alloy,-.067f);
        Hull(bot.Head,new(-8,7.5f,2.5f),new(2,9.2f,1),ArmorDetails.Iron,.22f);
        if (!_raiderArmor.TryGetValue(rust,out var armor)) _raiderArmor[rust] = armor = RaiderArmor(rust);
        Fit(bot,armor);
        for (int s=-1;s<=1;s+=2)
        {
            var leg = s<0 ? bot.Left : bot.Right;
            leg.Name = s<0 ? "LeftLeg" : "RightLeg";
            bot.AddChild(leg);
            leg.Position = new(-s*3,12,s*3);
            Hull(leg,new(0,-5,0),new(6,10,6),Steel);
            Hull(leg,new(1,-10,0),new(9,4,7),Ink);
            Plating(leg,new(1,-5,3),new(6,5,2),rust);
        }
        bot.Arm = new Node3D { Name = "Gauntlet", Position = new(-6,19,10) };
        bot.AddChild(bot.Arm);
        Hull(bot.Arm,new(0,-6,0),new(5,11,5),Steel);
        Plating(bot.Arm,new(2,-11,0),new(9,8,7),rust);
        Hull(bot.Arm,new(6,-11,0),new(3,9,8),Ink);
        Fit(bot.Arm,_raiderGlove ??= RaiderGlove());
        Strip(bot.Arm,new(6,-11,4),new(2,6,1),colors?.Accent ?? Gold);
        return bot;
    }

    private PatrolRig Scout(RobotPaint? colors)
    {
        var bot = new PatrolRig { Name = "Scout" };
        Plating(bot,default,new(24,19,17),colors?.Primary ?? Steel,shape:MobShape.Orb);
        Hull(bot,new(0,0,7),new(15,10,4),Ink);
        Hull(bot,new(1,0,10),new(9,5,3),Red).MaterialOverride = _optic;
        using var shell = new ArmorDetails();
        shell.Plate(colors?.Trim ?? ArmorDetails.Alloy,9,3,new(-10,6),new(-6,9),new(6,9),new(10,6),new(6,4),new(-6,4));
        shell.Bar(Ink,9.5f,new(-5,6),new(5,6),2.5f);
        for (int j=-2;j<=2;j++) shell.Bar(Steel,10,new(j*2-1,5),new(j*2,7),1);
        shell.Bar(ArmorDetails.Iron,9,new(-6,-5),new(6,-5),2);
        shell.Bar(ArmorDetails.Brass,9.4f,new(-3,-5),new(3,-5),1);
        for (int s=-1;s<=1;s+=2)
        {
            var rotor = s<0 ? bot.Left : bot.Right;
            bot.AddChild(rotor);
            rotor.Position = new(s*15,10,0);
            Plating(bot,new(s*14,3,0),new(8,13,10),colors?.Secondary ?? Ink,-s*.22f,shape:MobShape.Cylinder);
            shell.Hinge(new(s*12,3),7,3.5f);
            Strip(bot,new(s*13,-4,0),new(5,2,6),colors?.Accent ?? Gold);
            Hull(rotor,default,new(5,5,5),Steel);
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
