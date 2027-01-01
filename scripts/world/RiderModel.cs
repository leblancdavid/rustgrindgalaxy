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
    // Turn the chest toward the camera while the helmet looks down the route.
    // Both shoulders share one axle; the riding pose supplies the lead and reach.
    private const float StanceYaw = -.38f, RestArm = -.24f, RestElbow = .5f;
    private static readonly Vector2 Shoulder = new(-.5f,.75f);
    private static ArrayMesh _fingerPads, _shoulderBearing;
    private readonly MeshInstance3D[] _rings = new MeshInstance3D[3];
    private readonly MeshInstance3D[] _glow = new MeshInstance3D[3];
    private readonly List<(PlayerController.LooseBoard Board,MeshInstance3D Model)> _debris = new();
    private readonly List<MeshInstance3D> _painted = new();
    private SubViewport _portrait;
    private PlayerLoadout _shown;
    private (Fitting Visor, Fitting Hull, Fitting Board)? _outfit;
    internal Color BoardTint => _light.LightColor;
    internal Vector3 RailShadow { get; private set; }
    private int _paint, _trail;
    internal Color TrailTint => _trail switch
    {
        1 => new("45ffc9"), 2 => new("ff6827"), 3 => new("ca72ff"), 4 => new("bbff37"),
        5 => new("ff539c"), 6 => new("527eff"), 7 => new("ffdb45"), _ => BoardTint
    };
    internal void ColorsFor(StyleRecords style)
    {
        _trail = style.Trail;
        if (_paint==style.Paint) return;
        _paint = style.Paint;
        Repaint();
    }
    private void Repaint()
    {
        var tint = _paint switch
        {
            1 => new Color("51cfff"), 2 => new Color("ffae24"), 3 => new Color("cc69ed"),
            4 => new Color("20cf93"), 5 => new Color("f13058"), 6 => new Color("293784"), 7 => new Color("fff6ce"),
            _ => EquipmentArt.RiderColor(_shown,ModuleType.Hull)
        };
        var paint = tint.SrgbToLinear();
        foreach (var part in _painted)
            part.SetInstanceShaderParameter("hull_tint",new Vector3(paint.R,paint.G,paint.B));
        if (_portrait!=null) _portrait.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }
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
    private float _charge, _spring, _rush, _idle, _landingBias;
    private float _bank, _wallPitch;
    private Vector2 _drift, _driftRate, _rock, _rockRate;
    private Transform3D _lastFloat = Transform3D.Identity;
    private float _freePitch, _freeTime = -1, _packSwing;
    private bool _supported;
    private float _glance;
    private readonly FacingTurn _facing = new();
    internal float Facing => _facing.Target;
    internal float FacingSide => _facing.Side;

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
    internal System.Action<int> PhotoPose()
    {
        var torso = _torso.Transform;
        var head = _head.Transform;
        var left = _arms[0].Transform;
        var right = _arms[1].Transform;
        var elbow = _elbows[0].Transform;
        var offElbow = _elbows[1].Transform;
        float length = -_hands[0].Position.Y, otherLength = -_hands[1].Position.Y;
        return pose =>
        {
            _torso.Transform = torso;
            _head.Transform = head;
            _arms[0].Transform = left;
            _arms[1].Transform = right;
            _elbows[0].Transform = elbow;
            _elbows[1].Transform = offElbow;
            // A grab can be frozen with the pistons extended to the board.
            Extend(0,pose==0 ? length : pose==2 ? 11 : 6.5f);
            Extend(1,pose==0 ? otherLength : 6.5f);
            if (pose==0) return;
            _torso.Rotation = new(0,pose==2 ? -.1f : StanceYaw,pose switch { 1=>.15f, 2=>-.08f, _=>-.31f });
            _head.Rotation = new(pose==3 ? -.25f : .1f,.19f,pose==1 ? .17f : 0);
            _arms[1].Rotation = new(.19f,0,pose switch { 1=>-.65f, 2=>-1.52f, _=>1.54f });
            _elbows[1].Rotation = new(0,0,pose==3 ? 1.4f : .34f);
            _arms[0].Rotation = new(-.15f,0,pose switch { 1=>1.88f, 2=>1.92f, _=>.98f });
            _elbows[0].Rotation = new(0,0,pose switch { 1=>1.31f, 2=>.09f, _=>2.04f });
        };
    }
    internal Transform3D BoardPose => _board.GlobalTransform;
    // Project the finished pose, including the independently rotating deck,
    // onto the plane through the camera target. Preserve view Z for clipping.
    internal void TracePose(Camera3D camera, ShaderMaterial edge, Vector3[] joints)
    {
        var view = camera.GlobalTransform.AffineInverse();
        Vector3 Project(Vector3 point)
        {
            var p = view*point;
            float scale = MissionView3D.RideDistance/-p.Z;
            return new(p.X*scale,p.Y*scale,p.Z);
        }
        joints[0] = Project(_head.ToGlobal(new(-2,1,0)));
        joints[1] = Project(_head.ToGlobal(new(4,1,0)));
        joints[2] = Project(_torso.GlobalPosition);
        joints[3] = Project(_torso.ToGlobal(new(-1,-8,0)));
        joints[4] = Project(_pack.ToGlobal(new(-10,-1,0)));
        joints[5] = Project(_pack.ToGlobal(new(-15,-2,0)));
        for (int i=0;i<2;i++)
        {
            joints[6+3*i] = Project(_arms[i].GlobalPosition);
            joints[7+3*i] = Project(_elbows[i].GlobalPosition);
            joints[8+3*i] = Project(_hands[i].ToGlobal(new(0,-2,0)));
        }
        joints[12] = Project(GripPoint(-21,0));
        joints[13] = Project(_board.GlobalPosition);
        joints[14] = Project(GripPoint(21,0));
        edge.SetShaderParameter("joints",joints);
        edge.SetShaderParameter("board",_board.Visible);
        edge.SetShaderParameter("dim",_settings.ReducedFlash);
    }
    internal Vector4 BoardReflection { get; private set; }
    internal Vector3 Palm(int hand) => _hands[hand].ToGlobal(new(0,-3.6f,2));
    internal Vector3 Pack => _pack.ToGlobal(new(-17.1f,1.6f,7.3f*_facing.Side));
    private static readonly Vector3 BoosterPort = new(-22.5f,-1.5f,3.5f);
    internal Vector3 Vent => _torso.ToGlobal(new(-1,-15,0));
    internal Vector3 Visor => _head.ToGlobal(new(8,0,6*_facing.Side));
    internal Vector3 SuitEmitter(Vector2 target) =>
        _torso.ToLocal(new(target.X,-target.Y,5)).X>0 ? _head.ToGlobal(new(12,0,6*_facing.Side)) : Pack;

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
            _torso.Position += new Vector3(lean,-1.8f*lift,0)*(weight+.72f*kick);
            for (int i=0;i<2;i++)
            {
                float s = i*2-1;
                _vanes[i].Rotation += Vector3.Back*((s*.44f-lean*.51f)*weight+s*.48f*kick);
                _arms[i].Rotation += Vector3.Back*((s*.75f*lift-.55f*lean)*weight);
            }
            return;
        }
        bool guard = role == SubmoduleRole.Defense;
        bool spread = id is "blast_furnace" or "frost_nova" or "shatter" or "void_rupture" or "burst"
            or "sanctuary" or "dread_field" or "purge" or "cold_snap" or "heat_screen";
        var local = _torso.ToLocal(new(target.X,-target.Y,5));
        float side = hand*2-1;
        _fingers[hand].Rotation += Vector3.Right*(side*.55f*weight);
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

    private Vector3 _skyReturn;
    private static readonly StringName SkyReturn = "sky_return";
    internal void ReflectSky(Color tint)
    {
        _visor.SetShaderParameter("sky_tint",tint);
        // A display model has no ride controller or moving sky.
        _visor.SetShaderParameter("travel",_settings?.ReducedMotion==false ? Position.X*.0016f : 0);
        var linear = tint.SrgbToLinear();
        var sky = new Vector3(linear.R,linear.G,linear.B);
        if (sky.DistanceSquaredTo(_skyReturn) < .0004f) return;
        _skyReturn = sky;
        foreach (var part in _painted) part.SetInstanceShaderParameter(SkyReturn,sky);
        foreach (var part in _worn.Values) part.SetInstanceShaderParameter(SkyReturn,sky);
    }

    public RiderModel(Node3D view, PlayerController player, PlaceholderModels model) : this(view, model)
    {
        _settings = view.GetNode<GameState>("/root/GameState").Settings;
        ColorsFor(view.GetNode<GameState>("/root/GameState").Data.Style);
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
        var board = EquipmentArt.RiderColor(kit,ModuleType.Board);
        var gear = (Fitting.For(kit,ModuleType.Visor),Fitting.For(kit,ModuleType.Hull),Fitting.For(kit,ModuleType.Board));
        if (_outfit == gear) return;
        _outfit = gear;
        Dress(gear.Item1,gear.Item2,gear.Item3);
        _visor.SetShaderParameter("mineral",visor);
        Repaint();
        _field.SetShaderParameter("mineral",board);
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
        // The hidden sprite mirrors X. Take only its tilt and squash so a
        // reversal rotates both shoulders around the local upright, even mid-flip.
        var pose = _body.GlobalTransform;
        var up = new Vector3(-pose.Y.X,pose.Y.Y,0);
        var right = new Vector3(up.Y,-up.X,0).Normalized();
        var basis = new Basis(right,up,Vector3.Back)*_facing.Yaw();
        basis.X *= pose.X.Length();
        return basis;
    }

    // Small independent suspension travel in the board carrier's plane. The
    // physical contact point and the angle judged on landing stay on the rider.
    private void FloatDeck(PlayerController player, Basis carrier, float dt, ref Vector3 position, ref Basis basis)
    {
        if (_settings.ReducedMotion || player.IsDead || player.IsRecovering ||
            player.IsGrabbing || player.IsFlipping || player.IsGrinding || player.IsManual || player.IsWallRiding)
        {
            _drift = _driftRate = _rock = _rockRate = default;
            if (!player.IsGrabbing && !player.IsFlipping || _settings.ReducedMotion || player.IsDead || player.IsRecovering) _freeTime = -1;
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
        if (!player.IsGrabbing) _gripDirection = 0;
        if (player.IsGrinding)
            return (center,GrindDeck(player,carrier,center));
        if (_bank>0)
        {
            // Roll the underside into the background, then follow the line
            // across the face. The helmet stays upright in both directions.
            float weight = Mathf.SmoothStep(0,1,_bank);
            var bank = new Basis(Vector3.Back,_wallPitch) * new Basis(Vector3.Right,1.24f);
            basis = basis.Slerp(bank,weight);
            position = position.Lerp(new(player.GlobalPosition.X,-player.GlobalPosition.Y+9,-13),weight);
        }
        if (player.IsManual)
            position += carrier.Y * (16 * Mathf.Abs(Mathf.Sin(_deck.Rotation)));
        if (player.IsFlipping && player.VisualForm(ModuleType.Flip).Z!=0)
        {
            // Let an end-over-end spin pass in front of the nozzle.
            float sweep = Mathf.Sin(_deck.Rotation);
            position.Z += 16*sweep*sweep;
        }
        if (player.IsGrabbing)
        {
            // Once reaching, keep the same end of the deck in hand. Steering
            // during a held grab turns the shoulders around that contact.
            if (_gripDirection==0) _gripDirection = player.RideFacing;
            var grab = player.VisualForm(ModuleType.Grab).Grip;
            float grip = player.Grip;
            basis = carrier * new Basis(Vector3.Back,_gripDirection*player.GrabTilt*grip)
                * new Basis(Vector3.Up,grab.Yaw*grip*_gripDirection)
                * new Basis(Vector3.Right,grab.Roll*grip);
            position += (carrier.Y*grab.Lift+carrier.X*(_gripDirection*grab.Shift))*grip;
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

    internal static RiderModel Hologram(Node3D root, PlaceholderModels parts, PlayerLoadout kit)
    {
        var model = new RiderModel(root,parts);
        model.ApplyGear(kit);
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

    // Title art is static. Inventory also advances this portrait at preview rate.
    internal static Texture2D Portrait(Node parent, bool title = false) => Portrait(parent, out _, title);

    // Separate the two halves for the repair on Rill. The title portrait
    // remains intact, including its hover beam, for the ride and the menus.
    internal static Texture2D MinePortrait(Node parent, bool deck)
    {
        var image = Portrait(parent,out var model,true);
        model._rider.Visible = !deck;
        model._board.Visible = deck;
        model._board.Position = new(2,-5,0);
        model._board.RotationDegrees = new(-14,0,0);
        foreach (var ring in model._rings) ring.Hide();
        model._torso.Position = new(2,-5,0);
        model._torso.Rotation = new(0,StanceYaw,-.32f);
        model._head.Rotation = new(0,-.09f-StanceYaw,-.22f);
        model._arms[0].Rotation = new(-.12f,0,-.48f);
        model._elbows[0].Rotation = new(0,0,.33f);
        model._arms[1].Rotation = new(.12f,0,.63f);
        model._elbows[1].Rotation = new(0,0,.42f);
        return image;
    }

    internal static Texture2D Portrait(Node parent, out RiderModel model, bool title = false)
    {
        var viewport = GameUi.PortraitView(parent,title ? new(1152,1152) : new(570,840));
        var view = new Node3D { RotationDegrees = title ? new(0,-27,14) : new(0,-29,0) };
        viewport.AddChild(view);
        viewport.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = title ? 63 : 72,
            Position = title ? new(2,12,100) : new(0,9,100), RotationDegrees = new(title ? -10 : -6,0,0),
            Environment = new Godot.Environment {
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("accbea"),
                AmbientLightEnergy = .48f } });
        viewport.AddChild(new DirectionalLight3D { RotationDegrees = new(-42,32,0), LightEnergy = 1.46f,
            LightColor = new("fff1df"), LightSpecular = .64f });
        model = Display(view,new PlaceholderModels(),null);
        model._portrait = viewport;
        if (title)
        {
            model._torso.Rotation = new(0,StanceYaw,-.51f);
            model._torso.Position = new(5,-2,0);
            model._head.Rotation = new(0,-.17f-StanceYaw,.26f);
            model._arms[0].Rotation = new(0,0,-.72f);
            model._elbows[0].Rotation = new(0,0,1.48f);
            model._arms[1].Rotation = new(0,0,1.42f);
            model._elbows[1].Rotation = new(0,0,.45f);
            model._antenna.Rotation = new(0,0,.65f);
            model._light.LightEnergy = 1.4f;
            viewport.AddChild(new DirectionalLight3D { RotationDegrees = new(-15,-114,0),
                LightColor = new("64dfff"), LightEnergy = 2.15f });
        }
        return viewport.GetTexture();
    }

    internal static RiderModel Display(Node3D view,PlaceholderModels parts,PlayerLoadout kit)
    {
        var model = new RiderModel(view,parts);
        model.ApplyGear(kit);
        model._board.Position = new(0,-27,0);
        model._field.SetShaderParameter("power",1f);
        model._field.SetShaderParameter("opacity",1f);
        model._torso.Rotation = Vector3.Up*StanceYaw;
        model._head.Rotation = Vector3.Up*(-.09f-StanceYaw);
        for (int i=0;i<2;i++)
        {
            model._arms[i].Rotation = new((i*2-1)*.11f,0,RestArm);
            model._elbows[i].Rotation = Vector3.Back*RestElbow;
        }
        model._antenna.Rotation = new(0,0,.26f);
        model._light.LightEnergy = .7f;
        for (int i=0;i<3;i++)
        {
            model._rings[i].Position = new(0,-17.65f-i*2.3f,0);
            model._rings[i].Scale = new(3+i,1.75f,3+i);
            model._rings[i].Rotation = Vector3.Right*.07f;
            model._rings[i].Transparency = .1f+i*.12f;
        }
        return model;
    }

    private RiderModel(Node3D view, PlaceholderModels model)
    {
        _parts = model;
        view.AddChild(_rider);
        view.AddChild(_board);
        _board.MaterialOverride = _field;
        _board.AddChild(_light);
        _rider.AddChild(_torso);
        _torso.AddChild(_head);
        _head.AddChild(_antenna);
        // The red swatches encode paint coverage and shading for rider_paint.
        Color rust = new("bc4929"), shadow = new("622925"),
            steel = new("697885"), ink = ArmorDetails.Carbon, ice = new("e4d6b4"), teal = new("33eeff");
        _head.Position = new(1.6f,10.9f,0);
        _head.Scale = new(.83f,.88f,.88f);
        // The visor and its seals wrap around the nose. The side guards meet
        // the same housing under both ears, even through a turn of the head.
        model.Cowl(_head,new(0,-1.35f,0),new(18,11,15),shadow,profile:PlaceholderModels.Breastplate)
            .PrintPanel(end:PanelPrint.Vent);
        var crown = model.Cowl(_head,new(0,3.2f,0),new(20.4f,11.4f,17.7f),rust,
            finish:FinishMap.Armor,profile:PlaceholderModels.Helmet);
        crown.PrintPanel(end:PanelPrint.Vent,top:PanelPrint.Crown);
        crown.SetInstanceShaderParameter("courier_bands",new Vector2(-.065f,.16f));
        model.Cowl(_head,new(3,.15f,0),new(17.9f,6.7f,18.6f),ink,-.045f,profile:PlaceholderModels.LensShell);
        model.Cowl(_head,new(2.25f,3.18f,0),new(19.45f,1.84f,19.2f),shadow,-.065f,profile:PlaceholderModels.LensShell);
        var glass = model.Cowl(_head,new(4,.25f,0),new(16.8f,4.65f,19.7f),ice,-.045f,profile:PlaceholderModels.LensShell);
        _glass = glass;
        glass.Name = "Visor";
        glass.MaterialOverride = _visor;
        model.Cowl(_head,new(2.25f,-4.34f,0),new(17.9f,5.45f,18.3f),steel,profile:PlaceholderModels.Breastplate)
            .PrintPanel(end:PanelPrint.Vent);
        using var helmet = new ArmorDetails(paired:true);
        helmet.Panel(steel,9.4f,3,ArmorDetails.Mark.Cheek,new(3.4f,-4.15f),new(5.2f,2.65f),
            new(-7,-1),new(6.75f,-2.38f),new(7.72f,-3.1f),new(7.56f,-4.96f),new(6.96f,-6.12f),
            new(6.09f,-6.62f),new(1.1f,-6.62f),new(-1.7f,-6),new(-5,-4.7f));
        var ear = new Vector2(-5.65f,.3f);
        helmet.Disc(ink,9.6f,ear,4,4);
        helmet.Hinge(ear,10,4.1f);
        helmet.Disc(ink,10.5f,ear,2.08f);
        helmet.Disc(ArmorDetails.Brass,10.59f,ear,1.7f,.36f);
        helmet.Disc(teal,10.73f,ear,1.53f,.4f,ArmorDetails.Mark.Lens);
        helmet.Disc(ink,9.5f,new(.28f,-4.34f),.7f,.6f);
        helmet.Disc(ArmorDetails.Brass,9.62f,new(.28f,-4.34f),.46f,.32f);
        // The hinge carries a short brow rail and a replaceable cheek guard.
        // Both sit under the larger mineral visor when one is fitted.
        helmet.Bar(ink,9.18f,new(-4.9f,3.32f),new(4.25f,3.12f),.92f,2.15f);
        helmet.Bar(steel,9.33f,new(-4.38f,3.44f),new(3.84f,3.23f),.42f,.74f);
        helmet.Bar(ArmorDetails.Brass,9.42f,new(2.18f,3.25f),new(3.8f,3.21f),.38f,.68f);
        helmet.Bar(ink,9.49f,new(-2.42f,-5.14f),new(.03f,-6.31f),.5f,.8f);
        helmet.Bar(ArmorDetails.Alloy,9.5f,new(.03f,-6.33f),new(5.85f,-6.33f),.31f,.7f);
        helmet.Disc(ink,9.49f,new(6.66f,-3.55f),.46f,.68f);
        helmet.Disc(ArmorDetails.Alloy,9.59f,new(6.66f,-3.55f),.32f,.26f,ArmorDetails.Mark.Bolt);
        model.Fit(_head,helmet.Bake());
        _antenna.Position = new(-9,2,0);
        model.Cowl(_antenna,new(0,5,0),new(.92f,10,.92f),ink,profile:PlaceholderModels.Bracer);
        model.Cowl(_antenna,new(0,3,0),new(2.4f,5,2.4f),steel,profile:PlaceholderModels.Bracer);
        model.Cowl(_antenna,new(0,8.96f,0),new(1.98f,1.17f,1.98f),ArmorDetails.Brass,profile:PlaceholderModels.Bracer);
        model.Cowl(_antenna,new(0,10,0),new(1.73f,1.75f,1.73f),teal,profile:PlaceholderModels.ShoulderCap);
        model.Cowl(_torso,new(0,4,0),new(15,4,13),ink);
        model.Cowl(_torso,new(-2,-3,0),new(15,18,12),ink,finish:FinishMap.Canvas);
        model.Hull(_torso,new(-10,-1,0),new(6,13,10),steel,-.18f);
        model.Hull(_torso,new(-11,-1,0),new(6,9,11),shadow,-.18f);
        model.Cowl(_torso,new(1,-1,0),new(18.7f,12.9f,16.4f),rust,-.09f,FinishMap.Armor,PlaceholderModels.Breastplate)
            .PrintPanel(end:PanelPrint.Parcel);
        using var chest = new ArmorDetails(paired:true);
        chest.Disc(ink,9.5f,Shoulder,3.4f,4);
        chest.Plate(ink,8.25f,3,new(5.4f,1.5f),new(7,1.5f),new(8.2f,-.5f),new(6.6f,-3),new(5.4f,-3));
        chest.Bar(steel,8.47f,new(5.58f,1.46f),new(7.15f,1.46f),.6f,1.8f);
        chest.Bar(ArmorDetails.Brass,8.44f,new(5.42f,-2.99f),new(6.91f,-2.99f),.53f,1.6f);
        for (int s=-1;s<=1;s+=2)
            model.Hull(_torso,new(6.55f,-.67f,8.2f*s),new(1.08f,2.9f,.5f),teal);
        model.Cowl(_torso,new(-1,-8.9f,0),new(14,1.6f,14),steel);
        model.Cowl(_torso,new(-1,-12,0),new(12,2.6f,14),ink);
        chest.Grille(steel,7.3f,1,new(-1,-12),4.5f,2.3f);
        // Return the locking band around the waist, below the parcel seal.
        chest.Bar(ink,7.51f,new(-5.72f,-6.85f),new(4.86f,-7.69f),1.3f,3);
        chest.Bar(steel,7.72f,new(-5.43f,-6.76f),new(4.43f,-7.56f),.49f,1.2f);
        chest.Bar(ArmorDetails.Brass,7.86f,new(2.18f,-7.4f),new(4.12f,-7.53f),.89f,.85f);
        model.Fit(_torso,chest.Bake());
        // Pouch and power sockets swing together about the shoulder pin.
        _torso.AddChild(_pack);
        using var pack = new ArmorDetails(paired:true);
        model.Cowl(_pack,new(-13.1f,-2,0),new(8.5f,13,12),new("905039"),-.18f,FinishMap.Canvas)
            .PrintPanel(PanelPrint.Stitch,PanelPrint.Stitch).Name = "DispatchPouch";
        pack.Plate(ink,7,5,new(-18,3),new(-17,4.2f),new(-11,5),new(-9.6f,4.4f),new(-9,3),
            new(-10.3f,0),new(-11.6f,-1.2f),new(-16,-2),new(-17,-1.5f));
        pack.Panel(rust,7.3f,1,ArmorDetails.Mark.Stitch,new(-13.7f,1.89f),new(3.85f,2.47f),
            new(-17.4f,3),new(-16.7f,3.7f),new(-11.1f,4.5f),new(-10,3),
            new(-11,1),new(-12,-.2f),new(-16,-1),new(-17,-.6f));
        pack.Disc(ArmorDetails.Brass,7.48f,new(-12,2.4f),.46f,.45f);
        pack.Bar(ink,7.4f,new(-15.2f,4.1f),new(-13,-8),1.55f,3);
        pack.Bar(ArmorDetails.Brass,7.75f,new(-15.3f,-.9f),new(-13.1f,-.5f),2.45f);
        pack.Bar(ink,8,new(-14.8f,-.8f),new(-13.6f,-.58f),1.1f);
        // The power connector sits beside the vented rear housing.
        model.Cowl(_pack,new(-18,-1,0),new(4.5f,9,10),steel,-.18f).PrintPanel(end:PanelPrint.Pack);
        // Both outlets are part of the swinging pack, including their recessed lips.
        var port = new Vector2(BoosterPort.X,BoosterPort.Y);
        pack.Plate(ink,5.4f,3.8f,port+new Vector2(.6f,1.8f),port+new Vector2(3.5f,2.4f),
            port+new Vector2(4,-2.1f),port+new Vector2(.6f,-1.8f));
        pack.Bar(steel,5.55f,port+new Vector2(.8f,1.9f),port+new Vector2(.8f,-1.9f),1.2f,4.1f);
        pack.Bar(ink,5.16f,port+Vector2.Up*1.47f,port+Vector2.Down*1.47f,.56f,3.4f);
        for (int i=0;i<3;i++)
            pack.Bar(steel,5.63f,port+new Vector2(1.46f+i*.78f,1.55f),
                port+new Vector2(1.87f+i*.78f,-1.51f),.38f,.55f);
        // Three luminous vanes across each exhaust lip.
        for (int i=-1;i<=1;i++)
        {
            var a = port+new Vector2(-.41f,.83f*i);
            pack.Bar(teal,4.78f,a,a+Vector2.Right*.52f,.47f,2.56f);
        }
        pack.Disc(ink,6.7f,new(-17.1f,1.6f),1.95f,2.8f);
        pack.Disc(ArmorDetails.Alloy,7,new(-17.1f,1.6f),1.48f);
        pack.Disc(teal,7.56f,new(-17.1f,1.6f),1.14f,1,ArmorDetails.Mark.Lens);
        pack.Bar(ink,5,new(-16,4),new(-15,6),1.5f,5);
        pack.Bar(ink,5,new(-15,6),new(-12,6),1.5f,5);
        pack.Bar(ink,5,new(-12,6),new(-11,4),1.5f,5);
        pack.Bar(teal,5.14f,new(-15,6),new(-13,6),.73f);
        model.Fit(_pack,pack.Bake());
        model.Cowl(_torso,new(-1,-9,0),new(13,6,13),ink,profile:PlaceholderModels.Bracer);
        model.Cowl(_torso,new(-1,-13,0),new(11,4,11),ink);
        model.Cowl(_torso,new(-1,-15,0),new(8,2,9),teal);
        for (int i=0;i<2;i++)
        {
            int side = i==0 ? -1 : 1;
            var vane = _vanes[i];
            _torso.AddChild(vane);
            vane.Position = new(-1+side*4,-12,0);
            using var thrust = new ArmorDetails(paired:true);
            thrust.Plate(ink,5.5f,10,new(-1,1),new(1,1),new(1.5f,-3),new(0,-5),new(-1.5f,-3));
            thrust.Hinge(default,6,1.4f);
            thrust.Plate(steel,5.3f,9,new(side*.6f,.6f),new(side*1.36f,.6f),new(side*1.89f,.12f),
                new(side*2.62f,-2.5f),new(side*2.32f,-3.2f),new(side*1.57f,-3.2f));
            thrust.Bar(ink,2.8f,new(side*1.56f,.1f),new(side*2.37f,-2.75f),.68f,6);
            thrust.Bar(ArmorDetails.Alloy,1.7f,new(side*1.87f,-.42f),new(side*2.14f,-1.32f),.52f,4);
            for (int j=-1;j<=1;j++)
                thrust.Bar(ink,3.91f+j*.86f,new(side*1.74f,-.42f),new(side*2.41f,-2.51f),.54f,.42f);
            model.Fit(vane,thrust.Bake());
            model.Box(vane,new(0,-4.2f,0),new(1.5f,.7f,8),teal);
            vane.Rotation = new(0,0,side*.3f);
            var arm = _arms[i];
            var elbow = _elbows[i];
            _torso.AddChild(arm);
            arm.Position = new(Shoulder.X,Shoulder.Y,-side*11.8f);
            model.Hull(arm,new(0,-4,0),new(4,10,5),ink,finish:FinishMap.Canvas);
            model.Cowl(arm,new(-.45f,.74f,0),new(10.1f,9.25f,9),rust,-.08f,FinishMap.Armor,PlaceholderModels.ShoulderCap)
                .PrintPanel(PanelPrint.Shoulder,i==0 ? PanelPrint.Unit : PanelPrint.Vent);
            model.Fit(arm,_shoulderBearing ??= ShoulderBearing()).Name = "Bearing";
            arm.AddChild(elbow);
            elbow.Position = new(0,-UpperArm,0);
            model.Cowl(elbow,default,new(5,5,7),steel);
            var sleeve = model.Cowl(elbow,new(0,-4,0),new(6.9f,6.5f,6.65f),rust,
                finish:FinishMap.Armor,profile:PlaceholderModels.Bracer);
            sleeve.PrintPanel(PanelPrint.Vent,PanelPrint.Shoulder);
            sleeve.SetInstanceShaderParameter("courier_bands",new Vector2(0,.265f));
            using var cuff = new ArmorDetails(paired:true);
            cuff.Hinge(default,3.8f,2.4f);
            cuff.Bar(ink,3.47f,new(-2.23f,-4.76f),new(2.23f,-4.76f),.9f,1.3f);
            cuff.Bar(ArmorDetails.Alloy,3.58f,new(-1.87f,-4.71f),new(1.87f,-4.71f),.4f,.6f);
            cuff.Solid(PlaceholderModels.Knuckle,new(0,-6.45f,0),new(6.75f,1.86f,7),ink,ArmorDetails.Seal);
            cuff.Bar(teal,3.61f,new(-1.4f,-6.45f),new(1.4f,-6.45f),.56f,.45f);
            model.Fit(elbow,cuff.Bake());
            var hand = _hands[i];
            arm.Name = i==0 ? "RearArm" : "LeadArm";
            elbow.Name = "Elbow";
            hand.Name = "Glove";
            MountPiston(model,elbow,i);
            elbow.AddChild(hand);
            hand.Position = new(0,-6.5f,0);
            model.Cowl(hand,new(0,-.75f,0),new(5.5f,2.6f,5.3f),ink);
            using var glove = new ArmorDetails(paired:true);
            var fingers = _fingers[i];
            hand.AddChild(fingers);
            fingers.Name = "Fingers";
            fingers.Position = new(0,-1.5f,0);
            for (int j=-1;j<=1;j++)
                glove.Bar(steel,3,new(j*1.7f,-.4f),new(j*1.7f,-1.5f),1.3f,1.6f);
            glove.Plate(shadow,3.2f,3,new(1.6f,-.6f),new(2.14f,-.22f),new(2.86f,-.39f),new(3.7f,-1.74f),
                new(3.62f,-2.32f),new(3.06f,-2.76f),new(2.44f,-2.54f),new(1.6f,-1.1f));
            glove.Disc(ink,3.34f,new(2.56f,-1.27f),.61f,.52f);
            glove.Disc(ArmorDetails.Brass,3.42f,new(2.56f,-1.27f),.35f,.32f);
            model.Fit(hand,glove.Bake());
            model.Fit(fingers,_fingerPads ??= FingerPads());
        }
        var ring = new TorusMesh { InnerRadius = .87f,OuterRadius = 1,Rings = 40,RingSegments = 6 };
        var beam = new StandardMaterial3D { AlbedoColor = Colors.White, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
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

    private static ArrayMesh ShoulderBearing()
    {
        using var joint = new ArmorDetails(paired:true);
        var ink = ArmorDetails.Carbon;
        Color steel = new("697885");
        joint.Bar(steel,3,new(0,0),new(0,-8),2.6f,2);
        // Follow the tilted cap over the crown and both ends. The outer lip
        // stays below the mineral shoulder plates and above the unit number.
        joint.Plate(ink,4.12f,4.2f,new(-5.25f,3.57f),new(-4.08f,4.84f),new(-2.5f,5.62f),
            new(.73f,5.68f),new(2.41f,5.11f),new(3.84f,4.04f),new(4.43f,3.12f));
        joint.Bar(steel,4.27f,new(-3.84f,4.29f),new(2.58f,3.96f),.86f,1.8f);
        joint.Bar(ArmorDetails.Brass,4.39f,new(1.11f,4.04f),new(2.44f,3.97f),.74f,.72f);
        // Wrap the forward edge between the two removable side plates.
        joint.Bar(ArmorDetails.Iron,3.65f,new(3.78f,4.15f),new(4.43f,3.17f),.39f,4);
        joint.Bar(ArmorDetails.Alloy,3.42f,new(3.88f,4.06f),new(4.07f,3.78f),.42f,3.5f);
        joint.Bar(ArmorDetails.Brass,2.86f,new(3.33f,4.62f),new(4.28f,3.48f),.39f,.67f);
        for (int j=0;j<3;j++)
        {
            float x = -2.72f+j*1.32f;
            joint.Bar(ArmorDetails.Iron,3.18f,new(x,5.59f),new(x+.63f,5.61f),.61f,3.2f);
        }
        joint.Disc(ink,4.51f,new(-.65f,.55f),2.8f,1.3f);
        joint.Hinge(new(-.65f,.55f),4.85f,2.25f);
        joint.Bar(ink,3.1f,new(-1.52f,-4.43f),new(1.52f,-4.43f),.94f,.77f);
        joint.Bar(ArmorDetails.Alloy,3.22f,new(-1.18f,-4.42f),new(1.18f,-4.42f),.4f,.5f);
        return joint.Bake();
    }

    private static ArrayMesh FingerPads()
    {
        using var pads = new ArmorDetails(paired:true);
        for (int j=-1;j<=1;j++)
        {
            float x = j*1.7f;
            pads.Solid(PlaceholderModels.Knuckle,new(x,-.72f,0),new(1.62f,1.8f,5),
                ArmorDetails.Iron,ArmorDetails.Carbon);
            pads.Plate(ArmorDetails.Iron,2.77f,1,new(x-.64f,-.08f),new(x+.64f,-.08f),
                new(x+.64f,-.96f),new(x+.36f,-1.36f),new(x-.36f,-1.36f),new(x-.64f,-.96f));
            pads.Bar(ArmorDetails.Seal,2.84f,new(x-.39f,-.61f),new(x+.39f,-.61f),.24f,.32f);
        }
        return pads.Bake();
    }

    // Keep the original grind contact samples along the deck. Subdivide the
    // final interval at each end so the curved rails roll into the kicktails.
    private const int TipSteps = 4, HalfBoard = 15+TipSteps, BoardSides = 20;
    private readonly record struct DeckForm(float Rise, float Power, float Thickness);
    private static readonly DeckForm Standard = new(3.3f,6,2.65f);
    private static readonly Dictionary<DeckForm,(Vector3[] Points,ArrayMesh Mesh)> Decks = new();
    private DeckForm _form = Standard;
    private Vector3[] _boardSurface;
    private static Vector3[] SampleBoard(DeckForm form)
    {
        var points = new Vector3[(2*HalfBoard+1)*BoardSides];
        for (int row=0;row<=2*HalfBoard;row++)
        {
            int offset = row-HalfBoard;
            float u = offset/16f;
            int end = HalfBoard-Mathf.Abs(offset);
            if (end<TipSteps)
                u = Mathf.Sign(offset)*(1-Mathf.Pow((float)end/TipSteps,2)/16);
            float tip = Mathf.Pow(Mathf.Abs(u),form.Power);
            float radius = Mathf.Sqrt(1-tip);
            for (int side=0;side<BoardSides;side++)
            {
                float angle = side*Mathf.Tau/BoardSides;
                points[row*BoardSides+side] = new(22*u,form.Rise*tip+form.Thickness*radius*Mathf.Cos(angle),8*radius*Mathf.Sin(angle));
            }
        }
        return points;
    }

    private static ArrayMesh BoardMesh() => BuildDeck(Standard).Mesh;
    private static (Vector3[] Points,ArrayMesh Mesh) BuildDeck(DeckForm form)
    {
        if (Decks.TryGetValue(form,out var deck)) return deck;
        var points = SampleBoard(form);
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Point(int row,int side) => points[row*BoardSides+side%BoardSides];
        for (int i=0;i<2*HalfBoard;i++)
        for (int j=0;j<BoardSides;j++)
        {
            var a = Point(i,j); var b = Point(i+1,j);
            var c = Point(i+1,j+1); var d = Point(i,j+1);
            if (i<2*HalfBoard-1) { mesh.AddVertex(a); mesh.AddVertex(b); mesh.AddVertex(c); }
            if (i>0) { mesh.AddVertex(c); mesh.AddVertex(d); mesh.AddVertex(a); }
        }
        mesh.Index();
        mesh.GenerateNormals();
        return Decks[form] = (points,mesh.Commit());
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
        _head.Rotation = _head.Rotation.Lerp(new(0,-.22f*Facing,-.32f+brace*.54f),weight);
        _antenna.Rotation = new(0,0,.18f+weight*.68f*Mathf.Sin(t*21));
        for (int i=0; i<2; i++)
        {
            int side = i==0 ? -1 : 1;
            // Solve in the floor frame, keeping the palms planted
            // as the shoulders rise. Bend elbows away from the chest.
            var shoulder = _arms[i].Position;
            var reach = new Vector2(side*4.5f,1-height) - new Vector2(shoulder.X,shoulder.Y).Rotated(roll);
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
        // An earlier board can dissolve after a second one is ejected in
        // different gear. Keep the original mesh and material with each body.
        for (int i=_debris.Count-1;i>=0;i--)
        {
            if (player.LooseBoards.Contains(_debris[i].Board)) continue;
            _debris[i].Model.QueueFree();
            _debris.RemoveAt(i);
        }
        for (int i=0; i<player.LooseBoards.Count; i++)
        {
            var loose = player.LooseBoards[i];
            if (i == _debris.Count)
            {
                var mesh = new MeshInstance3D { Mesh = _board.Mesh, MaterialOverride = (ShaderMaterial)_field.Duplicate(),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                _board.GetParent().AddChild(mesh);
                _debris.Add((loose,mesh));
            }
            var part = _debris[i].Model;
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

    // The controller and the award labels stay at the finish.
    internal void LiftOff(float height)
    {
        _rider.Position += Vector3.Up*height;
        _board.Position += Vector3.Up*height;
        _contact.Hide();
        RailShadow = Vector3.Zero;
        BoardReflection = Vector4.Zero;
    }

    public void Update(PlayerController player,float time, CombatFeedback feedback = null,bool inTransit = false)
    {
        if (_shown != player.Loadout) ApplyGear(player.Loadout);
        // Keep posing the active trick while the gate pulse represents the rider.
        _rider.Visible = !inTransit;
        _clock = time;
        _release = player.IsGrinding || player.IsWallRiding || player.IsOnFloor() || player.IsDead || player.IsRecovering
            || player.IsFlipping || player.IsGrabbing || _lastRailTime<0
            ? 0 : 1-Mathf.SmoothStep(0,.13f,time-_lastRailTime);
        float dt = (float)_rider.GetProcessDeltaTime();
        bool supported = player.IsGrinding || player.IsOnFloor();
        if (player.IsRecovering || player.IsDead || supported || player.IsGrabbing || player.IsFlipping) _bank = 0;
        else _bank = Mathf.MoveToward(_bank,player.IsWallRiding ? 1 : 0,dt*8);
        if (player.IsWallRiding)
        {
            float pitch = Mathf.Atan2(-player.Velocity.Y*player.RideFacing,Mathf.Max(95,Mathf.Abs(player.Velocity.X)));
            _wallPitch = Mathf.LerpAngle(_wallPitch,pitch,1-Mathf.Exp(-21*dt));
        }
        if (supported && !_supported)
        {
            _landing = Mathf.Clamp((_fallSpeed-58)/325,0,1);
            _landAge = 0;
            _landingBias = player.IsGrinding ? 0 : player.LandingBias;
        }
        if (!supported && _supported && player.Velocity.Y < -70) _spring = _charge;
        _charge = player.JumpCharge;
        _spring = supported ? 0 : Mathf.MoveToward(_spring,0,dt*4.8f);
        if (player.IsRecovering || player.IsDead || !supported) _landing = 0;
        var (center,deck) = MountedPose(player,dt);
        _rider.Position = new Vector3(center.X,-center.Y,5);
        // The shadow follows the board's centerline, independent of trick rotation.
        _contact.Position = (player.IsGrinding ? GrindContact : new Vector3(player.GlobalPosition.X,-player.GlobalPosition.Y,0))
            + PlaceholderModels.ContactOffset;
        _contact.Visible = !player.IsDead && !inTransit;
        _facing.Advance(player.RideFacing,dt,.2f,_settings.ReducedMotion || player.IsRecovering || player.IsDead);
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
        _balance = Mathf.Lerp(_balance,player.IsGrinding || player.IsManual ? Mathf.Clamp(player.GrindBalance,-1,1) : 0,ease);
        _tuck = Mathf.Lerp(_tuck,player.IsFlipping ? 1 : 0,ease);
        _lean = Mathf.Lerp(_lean,speed,ease);
        _lift = Mathf.Lerp(_lift,Mathf.Clamp(-player.Velocity.Y/380,-1,1),ease);
        _reach = Mathf.Lerp(_reach,player.IsGrabbing ? 1 : 0,ease);
        _crouch = Mathf.Lerp(_crouch,player.IsGrinding || player.IsWallRiding ? .65f : Mathf.Max(player.JumpCharge,_reach),ease);
        float motionTime = _settings.ReducedMotion ? 0 : time;
        float sway = .082f*Mathf.Sin(motionTime*4.3f)+.031f*Mathf.Sin(motionTime*7.1f);
        float drive = _settings.ReducedMotion ? 0 : _drive;
        float sink = (_compression+.36f*_brace)*(_settings.ReducedMotion ? .28f : 1);
        float pivot = _facing.Weight;
        float stance = _facing.Side;
        _torso.Position = new(_lean-1.4f*_balance+1.42f*drive,1-2*_crouch-3.1f*sink-1.3f*pivot+.42f*Mathf.Sin(motionTime*3)*(1-speed),0);
        _torso.Rotation = new(0,(StanceYaw-.1f*drive)*stance,-.17f*_lean-.17f*_crouch-.19f*sink+.22f*_balance-.15f*drive-.1f*pivot);
        _head.Rotation = new(0,(-.16f-StanceYaw)*stance+.4f*_facing.Lead,.12f*_lift+.1f*_lean+sway*.32f-.18f*_balance-.12f*_tuck-.12f*_brace);
        _antenna.Rotation = new(0,0,.18f+.42f*_lean+sway);
        _arms[0].Rotation = new(0,0,RestArm-.77f*_lean+sway+.74f*_reach-.57f*_balance-.52f*sink-.36f*drive-.43f*_facing.Lead);
        _arms[1].Rotation = new(0,0,RestArm+.92f*_lean-.32f*_lift-.62f*_balance+.49f*sink-.22f*drive-sway*.53f+.43f*_facing.Lead);
        _elbows[0].Rotation = new(0,0,RestElbow+.3f*_lean-.74f*_reach+.62f*_tuck+.31f*sink);
        _elbows[1].Rotation = new(0,0,RestElbow+.52f*_crouch+.48f*_tuck-.35f*sink+sway*.7f);
        for (int i=0;i<2;i++)
        {
            int side = i==0 ? -1 : 1;
            _hands[i].Rotation = new(0,0,-.2f*_lean+side*(.5f*_reach+.22f*_tuck)+sway*.38f);
            _fingers[i].Rotation = Vector3.Right*(_settings.ReducedMotion || player.IsRecovering || player.IsDead
                ? 0 : side*(.21f+.24f*_lean+.13f*sink+.11f*_lift-.17f*_tuck));
            _vanes[i].Rotation = new(0,0,side*(.24f+.32f*_crouch+.36f*sink)-.2f*_lean-.23f*drive);
        }
        _board.Visible = player.BoardCharge > 0 && !inTransit;
        _board.Transform = deck;
        PoseRide(player,dt);
        PoseTechnique(player,motionTime,dt);
        BraceForBlast(player,dt);
        if (!_settings.ReducedMotion && player.IsOnFloor() && !player.IsGrinding && !player.IsRecovering &&
            !player.IsDead && _landAge < .5f && player.LandingReadout > 0)
            PoseLanding(player);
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
        float power = (player.IsGrinding ? .91f : 1) + .06f*Mathf.Sin(lightTime*16);
        _field.SetShaderParameter("clock",lightTime);
        _field.SetShaderParameter("charge",player.BoardCharge);
        _field.SetShaderParameter("power",power*player.BoardGlowStrength);
        _field.SetShaderParameter("opacity",player.BoardOpacity);
        bool brightRail = player.ActiveRail?.Mineral != null ||
            player.GrindFinish is GrindRail.Surface.Neon or GrindRail.Surface.IceShelf or GrindRail.Surface.Induction;
        _field.SetShaderParameter("contact",brightRail || player.IsWallRiding ? 1f : player.IsGrinding ? .78f : 0f);
        float glow = power * player.BoardGlowStrength * player.BoardOpacity * player.BoardCharge * (1 + .45f*speed);
        float halfSpan = 22*Mathf.Abs(_board.Basis.X.X)+8*Mathf.Abs(_board.Basis.Z.X);
        RailShadow = player.IsGrinding && !inTransit && !player.IsDead
            ? new(_board.Position.X,GrindContact.Y,halfSpan) : Vector3.Zero;
        BoardReflection = new(_board.Position.X,_board.Position.Y,halfSpan,player.IsDead || inTransit ? 0 : glow);
        _light.OmniRange = 66 + 22*speed;
        // A white shelf catches both the deck and the contact light at
        // point-blank range. Keep its individual facets visible underfoot.
        float spill = brightRail ? 1.35f : player.IsGrinding ? 6.5f : 10;
        _light.LightEnergy = spill*glow;
        foreach (var halo in _glow)
            halo.Transparency = 1 - Mathf.Clamp(glow*(brightRail ? .55f : 1.22f), 0, .8f);
        UpdateDebris(player,lightTime);
    }
}
