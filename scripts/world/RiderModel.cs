using Godot;

// The two controller anchors supply position and facing only. All visible parts are meshes.
internal sealed class RiderModel
{
    private readonly Node2D _body, _deck;
    private readonly Node3D _rider = new() { Name = "Rider" };
    private readonly Node3D _torso = new(), _head = new(), _antenna = new();
    private readonly Node3D[] _arms = { new(), new() }, _elbows = { new(), new() };
    private readonly MeshInstance3D[] _rings = new MeshInstance3D[3];
    private readonly ShaderMaterial _field = new() { Shader = GD.Load<Shader>("res://scripts/world/EnergyBoard.gdshader") };
    private readonly MeshInstance3D _board = new()
    {
        Name = "EnergyBoard", Mesh = BoardMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
    };
    private readonly OmniLight3D _light = new()
    {
        Name = "BoardLight", LightColor = new("16eeff"), OmniRange = 39,
        OmniAttenuation = .52f, LightSpecular = .35f
    };
    private float _lean, _crouch, _reach, _lift;
    public Vector3 Position => _rider.Position;

    public RiderModel(Node3D view, PlayerController player, PlaceholderModels model) : this(view, model)
    {
        _body = player.GetNode<Node2D>("VisualContainer/PlayerSprite");
        _deck = player.GetNode<Node2D>("VisualContainer/BoardSprite");
    }

    public static void Preview(Node3D view)
    {
        var model = new RiderModel(view, new PlaceholderModels());
        model._board.Position = new(0,-27,0);
        model._field.SetShaderParameter("power",1f);
        model._field.SetShaderParameter("opacity",1f);
        model._arms[0].Rotation = new(0,0,-.55f);
        model._arms[1].Rotation = new(0,0,.45f);
        model._elbows[0].Rotation = new(0,0,.7f);
        model._antenna.Rotation = new(0,0,.26f);
        model._light.LightEnergy = .7f;
        for (int i=0;i<3;i++)
        {
            model._rings[i].Position = new(0,-18-i*2,0);
            model._rings[i].Scale = new(3+i,2,3+i);
        }
    }

    private RiderModel(Node3D view, PlaceholderModels model)
    {
        view.AddChild(_rider);
        view.AddChild(_board);
        _board.MaterialOverride = _field;
        _board.AddChild(_light);
        _rider.AddChild(_torso);
        _torso.AddChild(_head);
        _head.AddChild(_antenna);
        Color rust = new("dc5134"), shadow = new("842e29"), edge = new("ff9662"),
            steel = new("7387a1"), ink = new("182135"), ice = new("ffe9af"), teal = new("33eeff");
        var visor = new StandardMaterial3D { AlbedoColor = new("ffb32d"), EmissionEnabled = true,
            Emission = new("ff9711"), EmissionEnergyMultiplier = 2.6f };
        _head.Position = new(1,10,0);
        model.Hull(_head,default,new(18,14,14),shadow);
        model.Hull(_head,new(0,2,0),new(19,12,15),rust);
        model.Hull(_head,new(1,5,7),new(12,1,1),edge);
        model.Hull(_head,new(4,0,2),new(15,7,14),ink);
        model.Hull(_head,new(5,.6f,3),new(14,2.8f,13),ice).MaterialOverride = visor;
        model.Box(_head,new(8,1,10),new(5,.85f,1),ice);
        model.Hull(_head,new(5,-4,3),new(10,5,12),steel);
        for (int i=0;i<3;i++)
            model.Box(_head,new(4+i*2,-4,9),new(1,2,1),ink,-.2f);
        model.Hull(_head,new(-6,0,7),new(7,9,5),ink);
        model.Hull(_head,new(-6,0,9),new(5,6,3),rust);
        model.Box(_head,new(-6,0,11),new(2,2,1),ice,.78f);
        _antenna.Position = new(-9,2,0);
        model.Box(_antenna,new(0,6,0),new(1.4f,12,1.4f),ink);
        model.Hull(_antenna,new(0,12,0),new(2.6f,2.6f,3),teal);
        model.Hull(_torso,new(-2,-3,0),new(15,18,12),ink);
        model.Hull(_torso,new(1,-1,0),new(17,12,14),rust,-.09f);
        model.Hull(_torso,new(4,-2,7),new(7,9,3),shadow);
        model.Hull(_torso,new(4,-1,9),new(4,5,1),ink);
        model.Box(_torso,new(4,0,10),new(2,2,1),teal);
        model.Hull(_torso,new(-1,-9,0),new(14,6,14),steel);
        model.Hull(_torso,new(-1,-10,6),new(9,4,4),shadow);
        model.Hull(_torso,new(-1,-13,0),new(11,4,11),ink);
        model.Hull(_torso,new(-1,-15,0),new(8,2,9),teal);
        for (int i=0;i<2;i++)
        {
            var arm = _arms[i];
            var elbow = _elbows[i];
            _torso.AddChild(arm);
            arm.Position = i==0 ? new(-7,1,8) : new(8,1,-6);
            model.Hull(arm,new(0,-4,0),new(5,10,6),ink);
            model.Hull(arm,default,new(9,9,8),shadow);
            model.Hull(arm,new(0,1,1),new(9,7,8),rust);
            model.Box(arm,new(0,2,5),new(5,1,1),edge);
            arm.AddChild(elbow);
            elbow.Position = new(0,-6,0);
            model.Hull(elbow,default,new(5,5,7),steel);
            model.Hull(elbow,new(0,-4,0),new(7,8,7),rust);
            model.Box(elbow,new(0,-5,4),new(6,1,1),shadow);
            model.Hull(elbow,new(0,-8,0),new(6,4,6),ink);
            for (int j=-1;j<=1;j++) model.Hull(elbow,new(j*1.8f,-8,3),new(1.4f,3,1),steel);
        }
        var ring = new TorusMesh { InnerRadius = .74f,OuterRadius = 1,Rings = 24,RingSegments = 6 };
        var beam = new StandardMaterial3D { AlbedoColor = new("43ffff"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        for (int i=0;i<_rings.Length;i++)
        {
            _rings[i] = new MeshInstance3D { Mesh = ring, MaterialOverride = beam,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _rider.AddChild(_rings[i]);
        }
    }

    // Closed, curved elliptical cross-sections taper into a raised nose and tail.
    private static ArrayMesh BoardMesh()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Point(int row,int side)
        {
            float u = row/16f-1, angle = side*Mathf.Tau/20;
            float tip = Mathf.Pow(Mathf.Abs(u),6);
            float radius = Mathf.Sqrt(1-tip);
            return new(22*u,3.3f*tip+2.65f*radius*Mathf.Cos(angle),8*radius*Mathf.Sin(angle));
        }
        for (int i=0;i<32;i++)
        for (int j=0;j<20;j++)
        {
            var a = Point(i,j); var b = Point(i+1,j);
            var c = Point(i+1,j+1); var d = Point(i,j+1);
            if (i<31) { mesh.AddVertex(a); mesh.AddVertex(b); mesh.AddVertex(c); }
            if (i>0) { mesh.AddVertex(c); mesh.AddVertex(d); mesh.AddVertex(a); }
        }
        mesh.Index();
        mesh.GenerateNormals();
        return mesh.Commit();
    }

    public void Update(PlayerController player,float time)
    {
        var pose = _body.GlobalTransform;
        var carrier = new Basis(Vector3.Back,-_deck.GetParent<Node2D>().GlobalRotation);
        var center = player.RiderCenter;
        _rider.Position = new Vector3(center.X,-center.Y,5);
        _rider.Basis = new Basis(new(pose.X.X,-pose.X.Y,0),new(-pose.Y.X,pose.Y.Y,0),Vector3.Back);
        _rider.Visible = player.IsDead || player.InvulnerabilityTimeRemaining <= 0 || (int)(time*15)%2 == 0;
        float ease = 1-Mathf.Exp(-16*(float)_rider.GetProcessDeltaTime());
        float speed = Mathf.Clamp(Mathf.Abs(player.Velocity.X)/350,0,1);
        _lean = Mathf.Lerp(_lean,speed,ease);
        _lift = Mathf.Lerp(_lift,Mathf.Clamp(-player.Velocity.Y/380,-1,1),ease);
        _reach = Mathf.Lerp(_reach,player.IsGrabbing ? 1 : 0,ease);
        _crouch = Mathf.Lerp(_crouch,player.IsGrinding ? .65f : Mathf.Max(player.JumpCharge,_reach),ease);
        float sway = .09f*Mathf.Sin(time*5);
        _torso.Position = new(_lean,1-2*_crouch,0);
        _torso.Rotation = new(0,0,-.17f*_lean-.17f*_crouch);
        _head.Rotation = new(0,-.16f,.12f*_lift+.1f*_lean+sway*.32f);
        _antenna.Rotation = new(0,0,.18f+.42f*_lean+sway);
        _arms[0].Rotation = new(0,0,-.44f-.57f*_lean+sway+.74f*_reach);
        _arms[1].Rotation = new(0,0,.21f+.47f*_lean-.32f*_lift);
        _elbows[0].Rotation = new(0,0,.62f+.18f*_lean-.74f*_reach);
        _elbows[1].Rotation = new(0,0,.53f+.52f*_crouch);
        _board.Position = new Vector3(_deck.GlobalPosition.X,-_deck.GlobalPosition.Y,5) + carrier.Y*6;
        _board.Basis = carrier * new Basis(Vector3.Back,-_deck.Rotation)
            * new Basis(Vector3.Up,player.BoardFlipAngles.Y) * new Basis(Vector3.Right,player.BoardFlipAngles.X);
        var nozzle = _torso.Transform * new Vector3(-1,-15,0);
        var contact = _rider.ToLocal(_board.GlobalPosition);
        for (int i=0;i<_rings.Length;i++)
        {
            float t = Mathf.PosMod(time*2.8f+i/3f,1);
            float r = 2.5f+3.3f*t;
            _rings[i].Position = nozzle.Lerp(contact,t);
            _rings[i].Scale = new(r,3,r);
            _rings[i].Transparency = t*t;
        }
        float power = (player.IsGrinding ? 1.32f : 1) + .06f*Mathf.Sin(time*16);
        _field.SetShaderParameter("clock",time);
        _field.SetShaderParameter("power",power*player.BoardGlowStrength);
        _field.SetShaderParameter("opacity",player.BoardOpacity);
        _light.LightEnergy = power*player.BoardGlowStrength*player.BoardOpacity*2;
    }
}
