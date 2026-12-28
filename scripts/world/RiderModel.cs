using Godot;
using System.Collections.Generic;

// The two controller anchors supply position and facing only. All visible parts are meshes.
internal sealed partial class RiderModel
{
    private readonly Node2D _body, _deck;
    private readonly GameSettings _settings;
    private readonly RayCast2D _floor;
    private readonly Decal _contact;
    private readonly Node3D _rider = new() { Name = "Rider" };
    private readonly Node3D _torso = new() { Name = "Torso" }, _head = new(), _antenna = new();
    private readonly Node3D _pack = new() { Name = "Pack" };
    private readonly Node3D[] _arms = { new(), new() }, _elbows = { new(), new() };
    private readonly Node3D[] _hands = { new(), new() }, _vanes = { new(), new() };
    private readonly Node3D[] _fingers = { new(), new() };
    private const float UpperArm = 7.6f, Forearm = 9;
    private readonly MeshInstance3D[] _rings = new MeshInstance3D[3];
    private readonly MeshInstance3D[] _glow = new MeshInstance3D[3];
    private readonly List<MeshInstance3D> _debris = new();
    private readonly List<MeshInstance3D> _painted = new();
    private SubViewport _portrait;
    private PlayerLoadout _shown;
    private (Color Visor, Color Hull, Color Board)? _palette;
    internal Color BoardTint => _light.LightColor;
    private readonly ShaderMaterial _field = new() { Shader = GD.Load<Shader>("res://scripts/world/EnergyBoard.gdshader") };
    private readonly ShaderMaterial _visor = new() { Shader = GD.Load<Shader>("res://scripts/world/Visor.gdshader") };
    private readonly MeshInstance3D _board = new()
    {
        Name = "EnergyBoard", Mesh = BoardMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
    };
    private readonly OmniLight3D _light = new()
    {
        Name = "BoardLight", LightColor = Colors.White, OmniRange = 39,
        OmniAttenuation = .41f, LightSpecular = .43f
    };
    private float _lean, _crouch, _reach, _lift, _balance, _tuck, _compression, _fallSpeed;
    private float _landing, _landAge, _pace, _drive, _brace, _helmetLag, _aerialLag;
    private Vector2 _drift, _driftRate, _rock, _rockRate;
    private Transform3D _lastFloat = Transform3D.Identity;
    private float _freePitch, _freeTime = -1, _packSwing;
    private bool _supported;
    private float _glance;
    internal float Facing => Mathf.Sign(_rider.Basis.X.X);

    // Apply after the normal pose so the ghost records the same helmet movement.
    internal void LookAhead(Vector2? threat, float dt)
    {
        float pitch = 0;
        if (threat is { } point)
        {
            var delta = new Vector3(point.X,-point.Y,0) - _head.GlobalPosition;
            pitch = Mathf.Clamp(Mathf.Atan2(delta.Y,Mathf.Max(45,Mathf.Abs(delta.X))),-.28f,.42f);
        }
        _glance = Mathf.Lerp(_glance,pitch,1-Mathf.Exp(-9*dt));
        _head.Rotation += Vector3.Back*_glance;
    }
    public Vector3 Position => _rider.Position;
    internal Node3D Frame => _rider;
    internal Transform3D BoardPose => _board.GlobalTransform;
    internal Vector4 BoardReflection { get; private set; }
    internal Vector3 Palm(int hand) => _hands[hand].ToGlobal(new(0,-3.6f,2));
    internal Vector3 Pack => _pack.ToGlobal(new(-17.1f,1.6f,7.3f));
    internal Vector3 Vent => _torso.ToGlobal(new(-1,-15,0));
    internal Vector3 Visor => _head.ToGlobal(new(8,0,6));
    internal Vector3 SuitEmitter(Vector2 target) =>
        _torso.ToLocal(new(target.X,-target.Y,5)).X>0 ? _head.ToGlobal(new(12,0,6)) : Pack;

    // Layer casts over the trick, keeping the mounted frame and board pivot intact.
    // Work in shoulder space: the same solution aims through a flip or a reversal.
    internal void Perform(string id, SubmoduleRole role, Vector2 target, int hand, float weight, float kick)
    {
        // A cast is a wrist or vane accent during a trick. The grip is solved
        // last, after both this pose and any impact have moved the shoulders.
        weight *= _doingTrick ? .17f : .64f;
        kick *= _doingTrick ? .21f : .68f;
        if (role == SubmoduleRole.Movement)
        {
            float lift = id is "blast_lift" or "updraft" or "spring_tendon" or "rebound" or "ghost_descent" ? 1 : 0;
            float lean = id is "air_brake" or "quickshift" ? -.9f : 1-lift;
            _torso.Rotation -= Vector3.Back*(weight*.23f*lean);
            _torso.Position += new Vector3(lean,-1.8f*lift,0)*weight;
            for (int i=0;i<2;i++)
            {
                float s = i*2-1;
                _vanes[i].Rotation += Vector3.Back*((s*.44f-lean*.51f)*weight);
                _arms[i].Rotation += Vector3.Back*((s*.75f*lift-.55f*lean)*weight);
            }
            return;
        }
        bool guard = role == SubmoduleRole.Defense;
        bool spread = id is "blast_furnace" or "frost_nova" or "shatter" or "void_rupture" or "burst"
            or "sanctuary" or "dread_field" or "purge" or "cold_snap" or "heat_screen";
        var local = _torso.ToLocal(new(target.X,-target.Y,5));
        float side = hand*2-1;
        _fingers[hand].Rotation -= Vector3.Right*(.55f*weight);
        float pitch = Mathf.Atan2(local.Y,Mathf.Max(18,Mathf.Abs(local.X)));
        _head.Rotation += Vector3.Back*((guard ? -.22f : pitch*.48f)*weight);
        _torso.Rotation += Vector3.Back*((guard ? -.2f : .12f*side)*weight+.16f*side*kick);
        _torso.Position += new Vector3(-2.4f*side*kick,guard ? -weight : .6f*kick,0);
        _antenna.Rotation -= Vector3.Back*(.45f*kick);
        if (spread || guard || id is "halo_blades" && local.Length()<30)
        {
            for (int i=0;i<2;i++)
            {
                float s = i*2-1;
                Bend(i,s*(spread ? 1.55f : -.16f),s*(spread ? .36f : -1.94f),-.38f*s,weight);
            }
            return;
        }
        var shoulder = _arms[hand].Position;
        float aim = Mathf.Atan2(local.Y-shoulder.Y,local.X-shoulder.X)+Mathf.Pi*.5f;
        float fold = side*(.38f+.93f*kick+(role == SubmoduleRole.Utility ? .65f : 0));
        Bend(hand,aim-fold*.66f,fold,-fold*.34f,weight);
        _arms[1-hand].Rotation -= Vector3.Back*(side*weight*.42f);
    }

    private void Bend(int hand, float arm, float elbow, float wrist, float blend)
    {
        _arms[hand].Rotation = Vector3.Back*Mathf.LerpAngle(_arms[hand].Rotation.Z,arm,blend);
        _elbows[hand].Rotation = Vector3.Back*Mathf.LerpAngle(_elbows[hand].Rotation.Z,elbow,blend);
        _hands[hand].Rotation = Vector3.Back*Mathf.LerpAngle(_hands[hand].Rotation.Z,wrist,blend);
    }

    internal void Flinch(Vector2 push)
    {
        if (push == Vector2.Zero) return;
        var local = _rider.Basis.Inverse()*new Vector3(push.X,-push.Y,0);
        _torso.Position += local*3.7f;
        _torso.Rotation += new Vector3(0,local.X*.15f,-local.X*.31f);
        _head.Rotation -= Vector3.Back*(local.X*.18f+.25f*local.Y);
        for (int i=0;i<2;i++)
        {
            float brace = i==0 ? -1 : 1;
            _arms[i].Rotation -= Vector3.Back*(local.X*.38f-brace*local.Y*.32f);
            _elbows[i].Rotation += Vector3.Back*(brace*push.Length()*.37f-local.X*.26f);
        }
    }

    internal void ReflectSky(Color tint)
    {
        _visor.SetShaderParameter("sky_tint",tint);
        _visor.SetShaderParameter("travel",_settings.ReducedMotion ? 0 : Position.X*.0016f);
    }

    public RiderModel(Node3D view, PlayerController player, PlaceholderModels model) : this(view, model)
    {
        _settings = view.GetNode<GameState>("/root/GameState").Settings;
        _body = player.GetNode<Node2D>("VisualContainer/PlayerSprite");
        _deck = player.GetNode<Node2D>("VisualContainer/BoardSprite");
        // This probe follows the upright collision body, independent of airborne spins.
        _floor = new RayCast2D { Name = "PoseClearance", TargetPosition = Vector2.Down*54, CollisionMask = 1 };
        player.AddChild(_floor);
        _contact = model.Contact(view,58,"RiderContact");
        // Overlapping round halos follow the board's axis even during flips.
        for (int i=0; i<_glow.Length; i++)
        {
            _glow[i] = model.Halo(_board, _light.LightColor, 33, 29);
            _glow[i].Position = new((i-1)*15, 0, 0);
        }
        // Halo materials are shared with scenery. Only the rider's copy can be repainted.
        var halo = (StandardMaterial3D)_glow[0].MaterialOverride.Duplicate();
        foreach (var glow in _glow) glow.MaterialOverride = halo;
        ApplyGear(player.Loadout);
    }

    // Preview, ship and ride share the same mineral swatches. Keep colors local
    // to this rider so a swap never changes nearby machines or the race ghost.
    internal void ApplyGear(PlayerLoadout kit)
    {
        _shown = kit;
        var visor = EquipmentArt.RiderColor(kit,ModuleType.Visor);
        var hull = EquipmentArt.RiderColor(kit,ModuleType.Hull);
        var board = EquipmentArt.RiderColor(kit,ModuleType.Board);
        if (_palette == (visor,hull,board)) return;
        _palette = (visor,hull,board);
        _visor.SetShaderParameter("mineral",visor);
        var paint = hull.SrgbToLinear();
        foreach (var part in _painted)
            part.SetInstanceShaderParameter("hull_tint",new Vector3(paint.R,paint.G,paint.B));
        _field.SetShaderParameter("mineral",board);
        foreach (var part in _debris)
            ((ShaderMaterial)part.MaterialOverride).SetShaderParameter("mineral",board);
        _light.LightColor = board;
        ((StandardMaterial3D)_rings[0].MaterialOverride).AlbedoColor = board;
        if (_glow[0] != null)
            ((StandardMaterial3D)_glow[0].MaterialOverride).AlbedoColor = new(BoardTint,.17f);
        if (_portrait != null) _portrait.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    internal readonly record struct ArmPose(float Arm, Quaternion Elbow, float Length, float Wrist, float Fingers, float Vane);
    internal readonly record struct RacePose(Vector2 Center, Basis Body, Transform3D Deck,
        Transform3D Torso, Vector3 Head, float Antenna, float Pack, ArmPose Left, ArmPose Right, bool Powered);

    private Basis BodyBasis()
    {
        var pose = _body.GlobalTransform;
        return new(new(pose.X.X,-pose.X.Y,0),new(-pose.Y.X,pose.Y.Y,0),Vector3.Back);
    }

    // Small independent suspension travel in the board carrier's plane. The
    // physical contact point and the angle judged on landing stay on the rider.
    private void FloatDeck(PlayerController player, Basis carrier, float dt, ref Vector3 position, ref Basis basis)
    {
        if (_settings.ReducedMotion || player.IsDead || player.IsRecovering ||
            player.IsGrabbing || player.IsFlipping || player.IsGrinding)
        {
            _drift = _driftRate = _rock = _rockRate = default;
            if (_settings.ReducedMotion || player.IsDead || player.IsRecovering || player.IsGrinding) _freeTime = -1;
            return;
        }
        bool ground = player.IsOnFloor();
        float facing = player.RideFacing;
        float drive = Mathf.Clamp((player.Velocity.X-_pace)/104,-1,1);
        float turn = player.TurnThrust;
        float rise = Mathf.Clamp(-player.Velocity.Y/Mathf.Max(1,player.AirTiltSpeedRef),-1,1);
        float clearance = !ground && rise<0 && _floor.IsColliding()
            ? Mathf.SmoothStep(3,47,_floor.GetCollisionPoint().Y-player.GlobalPosition.Y) : 1;
        if (ground!=_supported)
        {
            float kick = ground ? -Mathf.Clamp(_fallSpeed/400,0,1) : Mathf.Max(0,rise);
            _driftRate += new Vector2(-18*facing,-62)*kick;
            _rockRate += new Vector2(2.5f*facing,3.6f)*kick;
        }
        // Pop the nose, let the deck separate near the apex, then catch it
        // before touchdown. Steering loads one edge and lags behind the turn.
        float air = ground ? 0 : clearance;
        var offset = new Vector2(-drive*(.7f+2.3f*air)+turn*2.8f,
            -air*(1.2f+1.55f*(1-rise*rise)));
        var tilt = new Vector2(.029f*drive+air*(facing*(.061f*rise-.036f*player.GravityScale)+.094f*turn),
            .042f*drive+air*(.147f*turn+.065f*rise));
        // Limit the integration step so the spring also settles at low render rates.
        for (float left=Mathf.Min(dt,.1f); left>0; left-=1f/120)
        {
            float h = Mathf.Min(left,1f/120);
            _driftRate += ((offset-_drift)*271-17*_driftRate)*h;
            _rockRate += ((tilt-_rock)*338-15*_rockRate)*h;
            _drift += _driftRate*h;
            _rock += _rockRate*h;
        }
        float weight = ground ? 1 : clearance;
        var travel = new Vector3(Mathf.Clamp(_drift.X,-4,4),
            Mathf.Clamp(_drift.Y,ground ? -.28f : -4,ground ? .7f : 2),0)*weight;
        // Fade the controller's airborne pitch as well as the added travel
        // during the catch. Keep charge and authored trick rotations intact.
        float catchWeight = ground ? (player.JumpCharge>0 ? 0 : _landing*(1-Mathf.SmoothStep(0,.16f,_landAge)))
            : 1-clearance;
        float pitch = Mathf.Clamp(_rock.X,-.13f,.13f)*weight + _deck.Rotation*catchWeight;
        var rock = new Basis(Vector3.Back,pitch) * new Basis(Vector3.Up,_drift.X*.035f*weight)
            * new Basis(Vector3.Right,Mathf.Clamp(_rock.Y,-.19f,.19f)*weight);
        _freePitch = -_deck.Rotation;
        _freeTime = _clock;
        _lastFloat = new(rock,travel);
        position += carrier*travel;
        basis *= rock;
    }

    private (Vector2 Center, Transform3D Deck) MountedPose(PlayerController player, float dt)
    {
        var center = player.RiderCenter;
        var carrier = new Basis(Vector3.Back,-_deck.GetParent<Node2D>().GlobalRotation);
        var position = new Vector3(_deck.GlobalPosition.X,-_deck.GlobalPosition.Y,5) + carrier.Y*6;
        var basis = carrier * new Basis(Vector3.Back,-_deck.Rotation)
            * new Basis(Vector3.Up,player.BoardFlipAngles.Y) * new Basis(Vector3.Right,player.BoardFlipAngles.X);
        FloatDeck(player,carrier,dt,ref position,ref basis);
        if (player.IsGrinding)
            return (center,GrindDeck(player,carrier,center));
        if (player.IsFlipping && player.VisualForm(ModuleType.Flip).Z!=0)
        {
            // Let an end-over-end spin pass in front of the nozzle.
            float sweep = Mathf.Sin(_deck.Rotation);
            position.Z += 16*sweep*sweep;
        }
        if (player.IsGrabbing)
        {
            var grab = player.VisualForm(ModuleType.Grab).Grip;
            float grip = player.Grip;
            basis = carrier * new Basis(Vector3.Back,player.RideFacing*player.GrabTilt*grip)
                * new Basis(Vector3.Up,grab.Yaw*grip*player.RideFacing)
                * new Basis(Vector3.Right,grab.Roll*grip);
            position += (carrier.Y*grab.Lift+carrier.X*(player.RideFacing*grab.Shift))*grip;
        }
        // Carry the last free pose into the first few frames of the trick.
        // Keep the authored spin clock and finish before the fingers close.
        if ((player.IsFlipping || player.IsGrabbing) && _clock-_freeTime<.095f)
        {
            float blend = 1-Mathf.SmoothStep(0,.095f,_clock-_freeTime);
            var rock = _lastFloat.Basis;
            if (player.IsGrabbing)
            {
                blend *= 1-player.Grip;
                rock = new Basis(Vector3.Back,_freePitch)*rock;
            }
            position += carrier*_lastFloat.Origin*blend;
            basis *= Basis.Identity.Slerp(rock,blend);
        }
        // An inverted helmet can reach the floor before the controller's foot does.
        // Translate both meshes together until the recovery pose takes over.
        if (carrier.Y.Y < .5f && !player.IsOnFloor() && !player.IsGrinding && !player.IsRecovering && _floor.IsColliding())
        {
            float clearance = 12+7*Mathf.Max(0,-carrier.Y.Y);
            float lift = Mathf.Max(0,center.Y+clearance-_floor.GetCollisionPoint().Y);
            center.Y -= lift;
            position.Y += lift;
        }
        var deck = new Transform3D(basis,position);
        if (_release>0)
        {
            var start = new Transform3D(carrier,new(center.X,-center.Y,5))*_railPose;
            deck = deck.InterpolateWith(start,_release);
        }
        return (center,deck);
    }

    internal RacePose Record(PlayerController player)
    {
        ArmPose Side(int i) => new(_arms[i].Rotation.Z,_elbows[i].Quaternion,-_hands[i].Position.Y,
            _hands[i].Rotation.Z,_fingers[i].Rotation.X,_vanes[i].Rotation.Z);
        // Keep the articulated grip and deck from the same rendered frame even
        // when two physics ticks fall between render ticks.
        return new(new(Position.X,-Position.Y),_rider.Basis,_board.Transform,_torso.Transform,_head.Rotation,
            _antenna.Rotation.Z,_packSwing,Side(0),Side(1),player.BoardCharge>0);
    }

    internal static RiderModel Hologram(Node3D root, PlaceholderModels parts)
    {
        var model = new RiderModel(root,parts);
        var projection = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/Hologram.gdshader") };
        foreach (MeshInstance3D mesh in root.FindChildren("*","MeshInstance3D",true,false))
        {
            mesh.MaterialOverride = projection;
            if (mesh == model._board || mesh.Name == "Visor")
                mesh.SetInstanceShaderParameter("accent",1f);
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        foreach (var ring in model._rings) ring.Visible = false;
        model._light.Visible = false;
        return model;
    }

    internal void Playback(RacePose pose, Vector2 localRider)
    {
        _rider.Basis = pose.Body;
        _board.Visible = pose.Powered;
        _board.Transform = new(pose.Deck.Basis,pose.Deck.Origin-new Vector3(pose.Center.X,-pose.Center.Y,5));
        _torso.Transform = pose.Torso;
        _head.Rotation = pose.Head;
        _antenna.Rotation = Vector3.Back*pose.Antenna;
        SwingPack(pose.Pack);
        for (int i=0;i<2;i++)
        {
            var side = i==0 ? pose.Left : pose.Right;
            _arms[i].Rotation = Vector3.Back*side.Arm;
            _elbows[i].Quaternion = side.Elbow;
            Extend(i,side.Length);
            _hands[i].Rotation = Vector3.Back*side.Wrist;
            _fingers[i].Rotation = Vector3.Right*side.Fingers;
            _vanes[i].Rotation = Vector3.Back*side.Vane;
        }
        float separation = Mathf.SmoothStep(4,40,pose.Center.DistanceTo(localRider));
        ((ShaderMaterial)_board.MaterialOverride).SetShaderParameter("strength",.09f+.91f*separation);
    }

    // Render the same suit and board for the inventory and title, once per view.
    internal static Texture2D Portrait(Node parent, bool title = false) => Portrait(parent, out _, title);

    internal static Texture2D Portrait(Node parent, out RiderModel model, bool title = false)
    {
        var viewport = GameUi.PortraitView(parent,title ? new(768,768) : new(570,840));
        var view = new Node3D { RotationDegrees = title ? new(0,-27,14) : new(0,-29,0) };
        viewport.AddChild(view);
        viewport.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = title ? 63 : 72,
            Position = title ? new(2,12,100) : new(0,9,100), RotationDegrees = new(title ? -10 : -6,0,0),
            Environment = new Godot.Environment {
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("accbea"),
                AmbientLightEnergy = .65f } });
        viewport.AddChild(new DirectionalLight3D { RotationDegrees = new(-35,25,0), LightEnergy = 1.6f });
        model = new RiderModel(view, new PlaceholderModels()) { _portrait = viewport };
        model.ApplyGear(null);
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
        if (title)
        {
            model._torso.Rotation = new(0,0,-.51f);
            model._torso.Position = new(5,-2,0);
            model._head.Rotation = new(0,-.17f,.26f);
            model._arms[0].Rotation = new(0,0,-.72f);
            model._elbows[0].Rotation = new(0,0,1.48f);
            model._arms[1].Rotation = new(0,0,1.42f);
            model._elbows[1].Rotation = new(0,0,.45f);
            model._antenna.Rotation = new(0,0,.65f);
            model._light.LightEnergy = 2;
            viewport.AddChild(new DirectionalLight3D { RotationDegrees = new(-15,-114,0),
                LightColor = new("64dfff"), LightEnergy = 2.5f });
        }
        return viewport.GetTexture();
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
        // The three red swatches encode paint coverage and shading for rider_paint.
        Color rust = new("bc4929"), shadow = new("622925"), edge = new("e48955"),
            steel = new("697885"), ink = ArmorDetails.Carbon, ice = new("e4d6b4"), teal = new("33eeff");
        _head.Position = new(1.6f,10.9f,0);
        _head.Scale = new(.83f,.88f,.88f);
        model.Hull(_head,default,new(18,14,14),shadow);
        model.Hull(_head,new(0,2,0),new(19,12,15),rust,finish:FinishMap.Armor);
        model.Hull(_head,new(1,5,7),new(12,1,1),edge);
        // Twin courier stripes wrap over the crown and repeat on the gauntlet.
        foreach (float x in new[] { -3f, .2f })
        {
            model.Box(_head,new(x,8,0),new(1.9f,.5f,12),ice);
            model.Box(_head,new(x,6.6f,7),new(1.9f,2.7f,1.6f),ice,-.18f);
        }
        model.Hull(_head,new(4,0,2),new(15,7,14),ink);
        var glass = model.Hull(_head,new(5,.35f,3),new(14,4.1f,13),ice,-.065f);
        glass.Name = "Visor";
        glass.MaterialOverride = _visor;
        model.Hull(_head,new(5,-4,2),new(10,5,12),ink);
        using var helmet = new ArmorDetails();
        helmet.Plate(shadow,9.6f,4,new(-5,5),new(7,5),new(12,3.1f),new(11,2),new(-3,3));
        helmet.Bar(edge,9.8f,new(-2,3.4f),new(11,2.6f),.48f);
        helmet.Bar(ink,9.9f,new(2,4.3f),new(6,4.3f),.72f);
        for (int j=0;j<3;j++) helmet.Bar(edge,10,new(2.5f+j*1.3f,4),new(3+j*1.3f,4.6f),.45f);
        helmet.Disc(ArmorDetails.Alloy,9.9f,new(8.5f,3.6f),.5f);
        helmet.Plate(steel,9.4f,3,new(-5,-1),new(2,-2),new(11,-2.7f),new(9,-6.8f),new(2,-7),new(-4,-4));
        helmet.Plate(ink,9.8f,1,new(3,-2.6f),new(11,-3),new(9,-6.5f),new(4,-6));
        for (int j=0;j<4;j++)
            helmet.Bar(steel,10,new(4+j*1.6f,-5.7f),new(4.7f+j*1.6f,-3.3f),.7f);
        // Wrap the jaw grille around the end visible in the three-quarter portraits.
        for (int j=0;j<3;j++)
            helmet.Bar(j==0 ? ArmorDetails.Alloy : steel,8.6f,new(9-j*.28f,-3.3f-j*1.15f),
                new(11.3f-j*.28f,-3.3f-j*1.15f),.57f,11);
        helmet.Bar(shadow,8.9f,new(8,-6.5f),new(10.3f,-6.5f),.92f,12);
        helmet.Hinge(new(-5.7f,.3f),10,4.1f);
        for (int j=0;j<5;j++)
        {
            var axis = Vector2.FromAngle(j*.65f+.26f);
            helmet.Bar(j==0 ? teal : ink,10.7f,new Vector2(-5.7f,.3f)+axis*2.5f,
                new Vector2(-5.7f,.3f)+axis*3.5f,.56f);
        }
        helmet.Bar(ice,11,new(-6.8f,.3f),new(-4.6f,.3f),.66f);
        helmet.Bar(ArmorDetails.Brass,11.1f,new(-6.7f,-1.2f),new(-4.8f,-1.2f),.57f);
        helmet.Plate(rust,10.1f,2,new(-10,3),new(-7,4),new(-8,1),new(-9,-1),new(-10,-1));
        helmet.Bar(edge,10.35f,new(-9.6f,2.5f),new(-8.1f,3),.54f);
        helmet.Bar(ink,10,new(-7,-2),new(-4,-6),1.7f);
        helmet.Bar(ink,10,new(-4,-6),new(1,-6),1.7f);
        helmet.Disc(ArmorDetails.Brass,10.4f,new(1,-5.7f),1.3f);
        helmet.Disc(ink,10.6f,new(1,-5.7f),.72f);
        helmet.Bar(ArmorDetails.Alloy,10.7f,new(.65f,-6.05f),new(1.35f,-5.35f),.4f);
        helmet.Bar(ink,9.7f,new(-1,-2.7f),new(2.2f,-3.45f),.75f);
        helmet.Bar(teal,10,new(-.7f,-2.75f),new(.6f,-3.05f),.48f);
        // The radio's curved lead runs under the ear cup to the jaw socket.
        Vector2 socket = new(-9.1f,.4f);
        for (int j=1;j<=7;j++)
        {
            float a = Mathf.Pi+j*.22f;
            var point = new Vector2(-5+.4f*j,.4f)+new Vector2(4.1f*Mathf.Cos(a),6.7f*Mathf.Sin(a));
            helmet.Bar(j%2==0 ? ArmorDetails.Brass : ink,10.45f,socket,point,.83f);
            socket = point;
        }
        helmet.Bar(ink,10.4f,socket,new(1,-5.7f),.85f);
        helmet.Bar(steel,8.1f,new(-8,5.4f),new(-6.7f,7.2f),1.3f,3);
        helmet.Bar(ice,8.2f,new(3,6.8f),new(6.2f,6.8f),.56f,2);
        helmet.Bar(ink,8.2f,new(3.4f,5.9f),new(5.8f,5.9f),.46f,2);
        helmet.Bar(shadow,7.8f,new(-9,4),new(-8.6f,6.5f),1.67f,12);
        helmet.Bar(steel,7.9f,new(-9.1f,5.5f),new(-7.9f,5.7f),.6f);
        model.Fit(_head,helmet.Bake());
        _antenna.Position = new(-9,2,0);
        model.Box(_antenna,new(0,5,0),new(.85f,10,.85f),ink);
        model.Hull(_antenna,new(0,3,0),new(2.4f,5,2.4f),steel);
        model.Hull(_antenna,new(0,10,0),new(1.6f,2,2),teal);
        model.Hull(_torso,new(0,4,0),new(15,4,13),ink);
        model.Hull(_torso,new(-2,-3,0),new(15,18,12),ink,finish:FinishMap.Canvas);
        model.Hull(_torso,new(-10,-1,0),new(6,13,10),steel,-.18f);
        model.Hull(_torso,new(-11,-1,0),new(6,9,11),shadow,-.18f);
        model.Box(_torso,new(-13,0,1),new(2,5,9),teal,-.18f);
        model.Hull(_torso,new(1,-1,0),new(17,12,14),rust,-.09f,FinishMap.Armor);
        using var chest = new ArmorDetails();
        chest.Plate(shadow,8,3,new(-6,3),new(7,3),new(10,-2),new(6,-8),new(-2,-7));
        chest.Plate(rust,8.7f,1,new(-5,3),new(6,3),new(9,-1),new(6,-4),new(-3,-2));
        // Winged parcel seal, echoed on the shoulder and on sealed cargo.
        chest.Bar(ice,9,new(-2.6f,2.1f),new(3.2f,2.1f),.79f);
        chest.Bar(ice,9,new(-1.9f,1),new(-.35f,1),.55f);
        chest.Plate(ice,9.1f,.6f,new(.65f,1.43f),new(2,.1f),new(.65f,-1.2f),new(-.7f,.1f));
        chest.Disc(ArmorDetails.Alloy,9,new(6.7f,1.5f),.48f);
        chest.Disc(ArmorDetails.Alloy,9,new(-2,-1),.48f);
        chest.Bar(ink,8.35f,new(0,-4),new(4,-5),.62f);
        chest.Bar(ink,8.35f,new(0,-5.3f),new(3,-6.1f),.62f);
        chest.Bar(ink,9,new(-4,-2),new(4,-3.7f),1.2f);
        chest.Plate(ink,9.5f,2,new(3,2),new(7,1),new(7,-3),new(3,-4),new(2,-2));
        chest.Bar(ArmorDetails.Alloy,9.7f,new(3,1.4f),new(6.5f,.6f),.53f);
        for (int j=0;j<3;j++) chest.Bar(j==0 ? teal : steel,9.7f,
            new(3.2f+j,-2.7f+.2f*j),new(3.5f+j,-2+.2f*j),.45f);
        for (int j=0;j<3;j++)
        {
            chest.Bar(steel,8,new(-6,-7-j*1.6f),new(4,-8-j*1.6f),.72f);
            chest.Bar(ink,6,new(-13,2-j*2),new(-9,2-j*2),1);
        }
        chest.Bar(ArmorDetails.Brass,8.5f,new(6,-6),new(3,-11),1.4f);
        chest.Disc(ink,8.8f,new(6,-6),1.1f);
        chest.Disc(steel,9.1f,new(6,-6),.6f);
        chest.Bar(ink,8.3f,new(-6,-12),new(4,-12),2);
        chest.Bar(steel,8.7f,new(-2,-12),new(1,-12),2.3f);
        chest.Bar(ink,9,new(-1.5f,-12),new(.5f,-12),1);
        chest.Bar(ArmorDetails.Brass,9.2f,new(-.6f,-12.4f),new(-.6f,-11.6f),.6f);
        chest.Hinge(new(-10,4),6.8f,1.7f);
        model.Fit(_torso,chest.Bake());
        // Mount the pouch, power socket and webbing on the same shoulder pin.
        _torso.AddChild(_pack);
        using var pack = new ArmorDetails();
        model.Hull(_pack,new(-13.1f,-2,1),new(8.5f,13,11),new("905039"),-.18f,FinishMap.Canvas)
            .Name = "DispatchPouch";
        pack.Plate(ink,7,5,new(-18,4),new(-10,5),new(-9,3),new(-11,-1),new(-17,-2));
        pack.Plate(rust,7.3f,1,new(-17,3.6f),new(-11,4.5f),new(-10,3),new(-12,.3f),new(-17,-.8f));
        pack.Bar(ice,7.6f,new(-17,.6f),new(-12,1.5f),.7f);
        pack.Bar(ink,7.4f,new(-15.2f,4.1f),new(-13,-8),1.55f);
        pack.Bar(ArmorDetails.Brass,7.75f,new(-15.3f,-.9f),new(-13.1f,-.5f),2.45f);
        pack.Bar(ink,8,new(-14.8f,-.8f),new(-13.6f,-.58f),1.1f);
        pack.Bar(steel,7,new(-16.5f,-6.6f),new(-11,-7.6f),1.35f);
        pack.Bar(ink,6.2f,new(-17,-1.2f),new(-17.9f,-5),2.3f,5);
        pack.Bar(ArmorDetails.Brass,6.5f,new(-18.5f,-3.8f),new(-16.6f,-4.2f),.88f);
        // Finned heat sink and the power connector on the back of the pack.
        pack.Bar(ink,4.3f,new(-17.2f,3.1f),new(-18.6f,-4.9f),3.4f,8);
        for (int j=0;j<4;j++)
        {
            var lug = new Vector2(-17.6f-.32f*j,2.7f-j*1.67f);
            pack.Bar(j==0 ? ArmorDetails.Brass : steel,4.8f,lug+new Vector2(-2,-.4f),lug,.95f,8.8f);
        }
        pack.Disc(ink,6.7f,new(-17.1f,1.6f),1.95f,2.8f);
        pack.Disc(ArmorDetails.Alloy,7,new(-17.1f,1.6f),1.48f);
        pack.Disc(teal,7.3f,new(-17.1f,1.6f),.91f);
        pack.Bar(ink,6,new(-16,4),new(-15,6),1.5f,6);
        pack.Bar(ink,6,new(-15,6),new(-12,6),1.5f,6);
        pack.Bar(ink,6,new(-12,6),new(-11,4),1.5f,6);
        pack.Bar(teal,6.4f,new(-15,6),new(-13,6),.73f);
        for (int j=0;j<3;j++)
            pack.Bar(ArmorDetails.Alloy,7,new(-16.6f+.19f*j,-2.6f-j),new(-15.6f+.19f*j,-2.4f-j),.42f);
        model.Fit(_pack,pack.Bake());
        model.Box(_torso,new(4.9f,-.6f,9.7f),new(1.5f,2.5f,.8f),teal);
        model.Hull(_torso,new(-1,-9,0),new(13,6,13),ink);
        model.Hull(_torso,new(-1,-13,0),new(11,4,11),ink);
        model.Hull(_torso,new(-1,-15,0),new(8,2,9),teal);
        for (int i=0;i<2;i++)
        {
            int side = i==0 ? -1 : 1;
            var vane = _vanes[i];
            _torso.AddChild(vane);
            vane.Position = new(-1+side*4,-12,0);
            using var thrust = new ArmorDetails();
            thrust.Plate(ink,5.5f,10,new(-1,1),new(1,1),new(1.5f,-3),new(0,-5),new(-1.5f,-3));
            thrust.Hinge(default,6,1.4f);
            thrust.Bar(steel,5.9f,new(-1,-2),new(1,-2),.7f);
            thrust.Bar(ArmorDetails.Brass,6,new(-.7f,-3),new(.7f,-3),.46f);
            thrust.Bar(steel,5.3f,new(side*1.1f,.6f),new(side*2.15f,-3),1,9);
            thrust.Bar(edge,5.5f,new(side*1.4f,-1),new(side*2.24f,-.74f),.56f,9);
            model.Fit(vane,thrust.Bake());
            model.Box(vane,new(0,-4.2f,0),new(1.5f,.7f,8),teal);
            vane.Rotation = new(0,0,side*.3f);
            var arm = _arms[i];
            var elbow = _elbows[i];
            _torso.AddChild(arm);
            arm.Position = i==0 ? new(-7,1,8) : new(8,1,-6);
            model.Hull(arm,new(0,-4,0),new(4,10,5),ink,finish:FinishMap.Canvas);
            model.Hull(arm,default,new(7,7,7),shadow);
            using var joint = new ArmorDetails();
            joint.Bar(steel,3.2f,new(-1,0),new(-1,-8),1.4f);
            joint.Bar(ArmorDetails.Brass,3.2f,new(1,-1),new(1,-8),.8f);
            joint.Plate(rust,4.6f,3,new(-5,2),new(-2,5),new(3,4),new(4,0),new(1,-3),new(-5,-2));
            joint.Bar(edge,5,new(-3,2.8f),new(2,2.3f),.58f);
            joint.Bar(ice,5.1f,new(-2.1f,3.95f),new(.6f,3.45f),.5f);
            joint.Plate(ice,5.1f,.6f,new(1.5f,4),new(2.2f,3.25f),new(1.5f,2.6f),new(.8f,3.25f));
            joint.Hinge(new(-.7f,0),5,2);
            joint.Bar(ArmorDetails.Brass,5.89f,new(-1.34f,-.12f),new(-.06f,.12f),.61f);
            joint.Disc(steel,4.9f,new(-3.6f,-.8f),.48f);
            joint.Disc(steel,4.9f,new(2.4f,1.2f),.48f);
            model.Fit(arm,joint.Bake());
            arm.AddChild(elbow);
            elbow.Position = new(0,-UpperArm,0);
            model.Hull(elbow,default,new(5,5,7),steel);
            model.Hull(elbow,new(0,-4,0),new(6,6,6),rust,finish:FinishMap.Armor);
            using var cuff = new ArmorDetails();
            cuff.Hinge(default,3.8f,2.4f);
            cuff.Bar(ink,3.6f,new(-3,-5.8f),new(3,-5.8f),1.5f);
            cuff.Bar(steel,3.8f,new(-2,-6),new(1,-6),.5f);
            cuff.Bar(ink,3.7f,new(1,-2.5f),new(2,-4.8f),1.3f);
            cuff.Bar(ArmorDetails.Brass,3.9f,new(1.2f,-2.8f),new(1.8f,-4.4f),.56f);
            cuff.Plate(shadow,3.6f,5,new(-3,-2),new(-2.3f,-2),new(-2.5f,-6),new(-4.3f,-5));
            cuff.Bar(teal,3.85f,new(-3,-3),new(-3.44f,-4.7f),.63f);
            model.Fit(elbow,cuff.Bake());
            for (int j=0;j<2;j++)
                model.Box(elbow,new(-1.5f+j*2,-3.5f,3.2f),new(.95f,2.4f,.5f),ice,-.32f);
            var hand = _hands[i];
            arm.Name = i==0 ? "RearArm" : "LeadArm";
            elbow.Name = "Elbow";
            hand.Name = "Glove";
            MountPiston(model,elbow,i);
            elbow.AddChild(hand);
            hand.Position = new(0,-6.5f,0);
            model.Hull(hand,new(0,-.75f,0),new(5.3f,2.3f,5),ink);
            using var glove = new ArmorDetails();
            var fingers = _fingers[i];
            hand.AddChild(fingers);
            fingers.Name = "Fingers";
            fingers.Position = new(0,-1.5f,0);
            using var pads = new ArmorDetails();
            for (int j=-1;j<=1;j++)
            {
                float x = j*1.7f;
                glove.Bar(steel,3,new(x,-.4f),new(x,-1.5f),1.3f,1.6f);
                glove.Bar(j==0 ? ice : edge,3.2f,new(x-.5f,-.83f),new(x+.5f,-.83f),.77f);
                pads.Bar(ink,2.4f,new(x,0),new(x,-1.55f),1.58f,4.5f);
                pads.Bar(ArmorDetails.Iron,2.86f,new(x,-.1f),new(x,-1.36f),1.35f);
                pads.Bar(ArmorDetails.Alloy,3,new(x-.44f,-.47f),new(x+.44f,-.47f),.37f);
            }
            glove.Bar(shadow,3.2f,new(2.2f,-.5f),new(3.1f,-2.4f),1.5f,3);
            glove.Disc(ArmorDetails.Brass,3.45f,new(2.7f,-1.2f),.52f);
            model.Fit(hand,glove.Bake());
            model.Fit(fingers,pads.Bake());
        }
        var ring = new TorusMesh { InnerRadius = .74f,OuterRadius = 1,Rings = 24,RingSegments = 6 };
        var beam = new StandardMaterial3D { AlbedoColor = Colors.White, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        for (int i=0;i<_rings.Length;i++)
        {
            _rings[i] = new MeshInstance3D { Mesh = ring, MaterialOverride = beam,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _rider.AddChild(_rings[i]);
        }
        foreach (MeshInstance3D part in _rider.FindChildren("*","MeshInstance3D",true,false))
            if (part.MaterialOverride is ShaderMaterial material && material != _visor)
                _painted.Add(part);
    }

    // Closed, curved elliptical cross-sections taper into a raised nose and tail.
    private static readonly Vector3[] BoardSurface = SampleBoard();
    private static Vector3[] SampleBoard()
    {
        var points = new Vector3[33*20];
        for (int row=0;row<=32;row++)
        for (int side=0;side<20;side++)
        {
            float u = row/16f-1, angle = side*Mathf.Tau/20;
            float tip = Mathf.Pow(Mathf.Abs(u),6);
            float radius = Mathf.Sqrt(1-tip);
            points[row*20+side] = new(22*u,3.3f*tip+2.65f*radius*Mathf.Cos(angle),8*radius*Mathf.Sin(angle));
        }
        return points;
    }

    internal static ArrayMesh BoardMesh()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        static Vector3 Point(int row,int side) => BoardSurface[row*20+side%20];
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

    private void SwingPack(float angle)
    {
        _packSwing = angle;
        var pivot = new Vector3(-10,4,0);
        var turn = new Basis(Vector3.Back,angle);
        _pack.Transform = new(turn,pivot-turn*pivot);
    }

    private void PoseRecovery(PlayerController player)
    {
        float t = player.RecoveryProgress;
        float brace = PlayerController.Phase(.32f,.52f,t);
        float weight = 1-PlayerController.Phase(.72f,.92f,t);
        float roll = -_body.Rotation * Mathf.Sign(_body.Scale.X);
        float height = 4-_body.Position.Y;
        _torso.Position *= 1-weight;
        _torso.Rotation *= 1-weight;
        _head.Rotation = _head.Rotation.Lerp(new(0,-.22f,-.32f+brace*.54f),weight);
        _antenna.Rotation = new(0,0,.18f+weight*.68f*Mathf.Sin(t*21));
        for (int i=0; i<2; i++)
        {
            int side = i==0 ? -1 : 1;
            // Solve in the floor frame, keeping the palms planted
            // as the shoulders rise. Bend elbows away from the chest.
            var shoulder = _arms[i].Position;
            var reach = new Vector2(side*10,1-height) - new Vector2(shoulder.X,shoulder.Y).Rotated(roll);
            float d = Mathf.Clamp(reach.Length(),Forearm-UpperArm+.01f,UpperArm+Forearm);
            float cosine = (d*d-UpperArm*UpperArm-Forearm*Forearm)/(2*UpperArm*Forearm);
            float elbow = -side*Mathf.Acos(Mathf.Clamp(cosine,-1,1));
            float arm = reach.Angle()+Mathf.Pi/2-roll-Mathf.Atan2(Forearm*Mathf.Sin(elbow),UpperArm+Forearm*Mathf.Cos(elbow));
            float flail = side*(1.25f+.6f*Mathf.Sin(t*13))-roll*.35f;
            _arms[i].Rotation = new(0,0,Mathf.LerpAngle(_arms[i].Rotation.Z,Mathf.LerpAngle(flail,arm,brace),weight));
            _elbows[i].Rotation = new(0,0,Mathf.LerpAngle(_elbows[i].Rotation.Z,Mathf.LerpAngle(-side*.48f,elbow,brace),weight));
            _hands[i].Rotation = new(0,0,Mathf.LerpAngle(0,-arm-elbow-roll,brace*weight));
        }
    }

    private void UpdateDebris(PlayerController player,float time)
    {
        while (_debris.Count > player.LooseBoards.Count)
        {
            _debris[^1].QueueFree();
            _debris.RemoveAt(_debris.Count-1);
        }
        for (int i=0; i<player.LooseBoards.Count; i++)
        {
            if (i == _debris.Count)
            {
                var mesh = new MeshInstance3D { Mesh = _board.Mesh, MaterialOverride = (ShaderMaterial)_field.Duplicate(),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                _board.GetParent().AddChild(mesh);
                _debris.Add(mesh);
            }
            var loose = player.LooseBoards[i];
            var part = _debris[i];
            var pos = loose.Body.GlobalPosition;
            part.Position = new(pos.X,-pos.Y,5);
            part.Basis = new Basis(Vector3.Back,-loose.Body.GlobalRotation)
                * new Basis(Vector3.Up,loose.Flip.Y) * new Basis(Vector3.Right,loose.Flip.X+loose.Age*5);
            var field = (ShaderMaterial)part.MaterialOverride;
            field.SetShaderParameter("clock",time);
            field.SetShaderParameter("charge",loose.Charge);
            field.SetShaderParameter("power",loose.Charge);
        }
    }

    public void Update(PlayerController player,float time, CombatFeedback feedback = null)
    {
        if (_shown != player.Loadout) ApplyGear(player.Loadout);
        _clock = time;
        _release = player.IsGrinding || player.IsOnFloor() || player.IsDead || player.IsRecovering
            || player.IsFlipping || player.IsGrabbing || _lastRailTime<0
            ? 0 : 1-Mathf.SmoothStep(0,.13f,time-_lastRailTime);
        float dt = (float)_rider.GetProcessDeltaTime();
        bool supported = player.IsGrinding || player.IsOnFloor();
        if (supported && !_supported)
        {
            _landing = Mathf.Clamp((_fallSpeed-58)/325,0,1);
            _landAge = 0;
        }
        if (player.IsRecovering || player.IsDead || !supported) _landing = 0;
        var (center,deck) = MountedPose(player,dt);
        _rider.Position = new Vector3(center.X,-center.Y,5);
        // The shadow follows the board's centerline, independent of trick rotation.
        _contact.Position = (player.IsGrinding ? GrindContact : new Vector3(player.GlobalPosition.X,-player.GlobalPosition.Y,0))
            + PlaceholderModels.ContactOffset;
        _contact.Visible = !player.IsDead;
        _rider.Basis = BodyBasis();
        float ease = 1-Mathf.Exp(-16*dt);
        float speed = Mathf.Clamp(Mathf.Abs(player.Velocity.X)/350,0,1);
        _supported = supported;
        _fallSpeed = player.Velocity.Y;
        _landAge += dt;
        // Load the suspension over a few frames, then rebound through rest.
        _compression = _landing*2.02f*Mathf.Sin(19*_landAge)*Mathf.Exp(-10*_landAge);
        float brace = !supported && _fallSpeed>70 && _floor.IsColliding()
            ? 1-Mathf.SmoothStep(7,54,_floor.GetCollisionPoint().Y-player.GlobalPosition.Y) : 0;
        _brace = Mathf.Lerp(_brace,brace,ease);
        _pace = Mathf.Lerp(_pace,player.Velocity.X,1-Mathf.Exp(-6*dt));
        float thrust = Mathf.Clamp((player.Velocity.X-_pace)*player.RideFacing/105,-1,1);
        _drive = Mathf.Lerp(_drive,thrust,ease);
        _balance = Mathf.Lerp(_balance,player.IsGrinding ? Mathf.Clamp(player.GrindBalance,-1,1) : 0,ease);
        _tuck = Mathf.Lerp(_tuck,player.IsFlipping ? 1 : 0,ease);
        _lean = Mathf.Lerp(_lean,speed,ease);
        _lift = Mathf.Lerp(_lift,Mathf.Clamp(-player.Velocity.Y/380,-1,1),ease);
        _reach = Mathf.Lerp(_reach,player.IsGrabbing ? 1 : 0,ease);
        _crouch = Mathf.Lerp(_crouch,player.IsGrinding ? .65f : Mathf.Max(player.JumpCharge,_reach),ease);
        float motionTime = _settings.ReducedMotion ? 0 : time;
        float sway = .082f*Mathf.Sin(motionTime*4.3f)+.031f*Mathf.Sin(motionTime*7.1f);
        float drive = _settings.ReducedMotion ? 0 : _drive;
        float sink = (_compression+.36f*_brace)*(_settings.ReducedMotion ? .28f : 1);
        _torso.Position = new(_lean-1.4f*_balance+1.42f*drive,1-2*_crouch-3.1f*sink+.42f*Mathf.Sin(motionTime*3)*(1-speed),0);
        _torso.Rotation = new(0,-.1f*drive,-.17f*_lean-.17f*_crouch-.19f*sink+.22f*_balance-.15f*drive);
        _head.Rotation = new(0,-.16f,.12f*_lift+.1f*_lean+sway*.32f-.18f*_balance-.12f*_tuck-.12f*_brace);
        _antenna.Rotation = new(0,0,.18f+.42f*_lean+sway);
        _arms[0].Rotation = new(0,0,-.44f-.57f*_lean+sway+.74f*_reach-.57f*_balance-.52f*sink-.36f*drive);
        _arms[1].Rotation = new(0,0,.21f+.47f*_lean-.32f*_lift-.62f*_balance+.49f*sink-.22f*drive-sway*.53f);
        _elbows[0].Rotation = new(0,0,.62f+.18f*_lean-.74f*_reach+.62f*_tuck+.31f*sink);
        _elbows[1].Rotation = new(0,0,.53f+.52f*_crouch+.48f*_tuck-.35f*sink+sway*.7f);
        for (int i=0;i<2;i++)
        {
            int side = i==0 ? -1 : 1;
            _hands[i].Rotation = new(0,0,-.2f*_lean+side*(.5f*_reach+.22f*_tuck)+sway*.38f);
            _fingers[i].Rotation = Vector3.Right*(_settings.ReducedMotion || player.IsRecovering || player.IsDead
                ? 0 : -.21f-.24f*_lean-.13f*sink-.11f*_lift+.17f*_tuck);
            _vanes[i].Rotation = new(0,0,side*(.24f+.32f*_crouch+.36f*sink)-.2f*_lean-.23f*drive);
        }
        _board.Visible = player.BoardCharge > 0;
        _board.Transform = deck;
        PoseTechnique(player,motionTime);
        if (feedback != null)
        {
            feedback.RiderPosition = center;
            feedback.BoardPose = BoardPose;
            feedback.PoseRider(dt);
        }
        if (player.IsRecovering) PoseRecovery(player);
        else if (player.IsGrabbing) Grasp(player);
        // The helmet stabilizes against quick changes of shoulder pitch. The
        // flexible antenna follows the helmet with a longer settling time.
        float angle = _torso.Rotation.Z;
        _helmetLag = Mathf.LerpAngle(_helmetLag,angle,1-Mathf.Exp(-14*dt));
        bool steady = _settings.ReducedMotion || player.IsRecovering || player.IsDead;
        float swing = .61f*(_helmetLag-angle)-.16f*drive+.12f*_lift-.17f*sink+.18f*sway;
        SwingPack(steady ? 0 : Mathf.Lerp(_packSwing,Mathf.Clamp(swing,-.26f,.17f),1-Mathf.Exp(-13*dt)));
        if (!steady) _head.Rotation += Vector3.Back*((_helmetLag-angle)*.57f);
        angle += _head.Rotation.Z;
        _aerialLag = Mathf.LerpAngle(_aerialLag,angle,1-Mathf.Exp(-8*dt));
        if (!steady) _antenna.Rotation += Vector3.Back*(Mathf.Clamp(_aerialLag-angle,-.58f,.58f)+.25f*drive);
        var nozzle = _torso.Transform * new Vector3(-1,-15,0);
        var contact = _rider.ToLocal(_board.GlobalPosition);
        for (int i=0;i<_rings.Length;i++)
        {
            float t = Mathf.PosMod(motionTime*2.8f+i/3f,1);
            float r = (2.5f+3.3f*t)*(1+_beamPulse*Mathf.Sin(t*Mathf.Pi)*.24f);
            _rings[i].Position = nozzle.Lerp(contact,t)+Vector3.Right*(_beamBend*Mathf.Sin(t*Mathf.Pi));
            _rings[i].Scale = new(r,3,r);
            _rings[i].Visible = player.BeamCharge > 0;
            _rings[i].Transparency = 1-(1-t*t)*player.BeamCharge;
        }
        float lightTime = _settings.ReducedFlash ? 0 : motionTime;
        float power = (player.IsGrinding ? 1.32f : 1) + .06f*Mathf.Sin(lightTime*16);
        _field.SetShaderParameter("clock",lightTime);
        _field.SetShaderParameter("charge",player.BoardCharge);
        _field.SetShaderParameter("power",power*player.BoardGlowStrength);
        _field.SetShaderParameter("opacity",player.BoardOpacity);
        float glow = power * player.BoardGlowStrength * player.BoardOpacity * player.BoardCharge * (1 + .45f*speed);
        float halfSpan = 22*Mathf.Abs(_board.Basis.X.X)+8*Mathf.Abs(_board.Basis.Z.X);
        BoardReflection = new(_board.Position.X,_board.Position.Y,halfSpan,player.IsDead ? 0 : glow);
        _light.OmniRange = 66 + 22*speed;
        _light.LightEnergy = (player.IsGrinding ? 6.5f : 10)*glow;
        foreach (var halo in _glow)
            halo.Transparency = 1 - Mathf.Clamp(glow*1.22f, 0, .8f);
        UpdateDebris(player,lightTime);
    }
}
