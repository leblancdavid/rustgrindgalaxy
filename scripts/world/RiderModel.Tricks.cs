using Godot;

internal sealed partial class RiderModel
{
    private readonly Node3D[] _pistons = { new(), new() };
    private float _beamBend, _beamPulse, _turn, _release, _lastRailTime = -1;
    private Vector2 _thrust;
    private Transform3D _railPose;
    private float _entryWeight, _lastBalance;
    private float _railLoad, _anticipation, _shockAge = 1, _shockForce;
    private Vector2 _shockDirection;
    private int _gripDirection;
    private bool _doingTrick;
    internal int GripHand { get; private set; } = -1;
    internal bool BothHands { get; private set; }
    internal Vector3 GrindContact { get; private set; }
    internal Vector3 Fingertips(int hand) => _fingers[hand].ToGlobal(new(0,-1.5f,0));

    internal void BlastWave(Vector3 origin)
    {
        if (_settings.ReducedMotion || !_rider.Visible) return;
        var offset = Position-origin;
        float force = 1-Mathf.SmoothStep(35,179,offset.Length());
        // One response to a volley. A closer blast can overtake the first.
        if (force<=0 || _shockAge<.13f && force<=_shockForce) return;
        _shockAge = 0;
        _shockForce = force;
        _shockDirection = new Vector2(offset.X,offset.Y).Normalized();
    }

    private void BraceForBlast(PlayerController player,float dt)
    {
        if (_shockAge>=.34f) return;
        if (_settings.ReducedMotion || player.IsDead || player.IsRecovering || !_rider.Visible)
        {
            _shockAge = 1;
            return;
        }
        if (player.CanProcess()) _shockAge += dt;
        // Protect the visor, then let the shoulders settle. The board, grip
        // solver and collision body retain their own transforms.
        float duck = _shockForce*Mathf.SmoothStep(0,.055f,_shockAge)*(1-Mathf.SmoothStep(.06f,.34f,_shockAge));
        if (player.IsGrabbing || player.IsFlipping) duck *= .42f;
        float side = _shockDirection.X*_facing.Side;
        _torso.Position += new Vector3(side*2.5f,-1.42f+.58f*_shockDirection.Y,0)*duck;
        _torso.Rotation -= Vector3.Back*(side*.16f*duck);
        _head.Rotation += new Vector3(0,side*.26f,-.25f)*duck;
        int near = side>0 ? 0 : 1;
        if (near!=GripHand && !BothHands) Bend(near,near==0 ? -1.8f : 1.8f,near==0 ? -1.35f : 1.35f,.18f,duck*.65f);
    }

    private void MountPiston(PlaceholderModels model, Node3D elbow, int hand)
    {
        var piston = _pistons[hand];
        piston.Name = "Extension";
        elbow.AddChild(piston);
        piston.Position = Vector3.Down*6;
        model.Cowl(piston,new(0,-.5f,0),new(3.4f,1,3.4f),ArmorDetails.Carbon);
        model.Hull(piston,new(0,-.5f,0),new(1.6f,1,3.7f),ArmorDetails.Alloy);
        piston.Hide();
    }

    private void Extend(int hand, float length)
    {
        _hands[hand].Position = Vector3.Down*length;
        _pistons[hand].Visible = length>6.55f;
        if (length>6.55f) _pistons[hand].Scale = new(1,length-5.8f,1);
    }

    // Set the underside of the chosen contact patch on the live rail cap.
    // Turn around that point, independent of Ren's bob and balance correction.
    private Transform3D GrindDeck(PlayerController player,Basis carrier,Vector2 center)
    {
        var grind = player.VisualForm(ModuleType.Grind).Grind;
        float weight = player.GrindEntry, direction = player.RideFacing;
        var rail = new Basis(Vector3.Back,-player.RailSlope);
        var pose = new Basis(Vector3.Up,grind.Yaw*direction*weight)
            *new Basis(Vector3.Back,grind.Pitch*direction*weight)*new Basis(Vector3.Right,grind.Roll*weight);
        var contact = player.RailPivot;
        float shake = _settings.ReducedMotion ? 0 : player.RailShake(_clock);
        var anchor = new Vector3(contact.X,-contact.Y-shake,PlaceholderModels.RailDepth);
        var shift = pose.X*(-grind.Pivot*direction*weight);
        // Only the part crossing the nine-pixel cap needs clearance. A Smith's
        // low nose is allowed to hang beside the rail. Include intermediate rolls.
        float bottom = float.PositiveInfinity;
        Vector3 patch = default;
        foreach (var vertex in _boardSurface)
        {
            var p = pose*vertex+shift;
            if (Mathf.Abs(p.Z)>PlaceholderModels.CapWidth*.5f || p.Y>=bottom) continue;
            bottom = p.Y;
            patch = new(p.X,0,p.Z);
        }
        GrindContact = anchor+rail*patch;
        shift.Y -= bottom;
        var deck = new Transform3D(rail*pose,anchor+rail*shift);
        // Keep a relative pose for the short unwind on a rail ollie.
        _railPose = new Transform3D(carrier,new(center.X,-center.Y,5)).Inverse()*deck;
        _lastRailTime = _clock;
        _entryWeight = weight;
        return deck;
    }

    private float _clock;
    // Only pose the suspended rider. The rail, boot clearance and takeoff
    // angle are still determined by the controller and MountedPose.
    private void PoseRide(PlayerController player,float dt)
    {
        if (_settings.ReducedMotion || player.IsRecovering || player.IsDead)
        {
            _rush = _idle = _spring = _railLoad = _anticipation = 0;
            return;
        }
        bool riding = player.IsOnFloor() && !player.IsGrinding;
        float speed = Mathf.Abs(player.Velocity.X);
        float charge = riding ? _crouch*_crouch : 0;
        float drive = riding ? Mathf.SmoothStep(.82f,1.36f,speed/player.GroundSpeed)*(1-charge) : 0;
        _rush = Mathf.Lerp(_rush,drive,1-Mathf.Exp(-12*dt));
        // Lead the crouch with the shoulders. At full charge the head comes
        // back up to sight the jump. A rail ollie uses the same wind-up.
        float windup = riding || player.IsGrinding ? Mathf.SmoothStep(0,.78f,_charge) : 0;
        _anticipation = Mathf.Lerp(_anticipation,windup,1-Mathf.Exp(-24*dt));
        if (_anticipation>.001f && (riding || player.IsGrinding))
        {
            float reach = _anticipation*(1-Mathf.SmoothStep(.65f,1,_charge));
            _torso.Position += new Vector3(-1.6f*_anticipation,-1.32f*_anticipation,0);
            _torso.Rotation += new Vector3(0,.22f*_anticipation,-.12f*reach);
            _head.Rotation += new Vector3(0,-.19f*_anticipation,.24f*_anticipation-.37f*reach);
            _arms[0].Rotation -= Vector3.Back*(.54f*_anticipation);
            _arms[1].Rotation += Vector3.Back*(.47f*reach);
        }
        // Settle into climbs and change shoulders at rail joints. Smooth the
        // load separately from balance, including the release into a jump.
        float slope = player.IsGrinding ? Mathf.Clamp(player.RailSlope*player.RideFacing*2.8f,-1,1) : 0;
        _railLoad = Mathf.Lerp(_railLoad,slope,1-Mathf.Exp(-10*dt));
        _idle = riding && speed < 2 && player.JumpCharge == 0 && player.GetParent() is ShipDeck
            ? _idle+dt : 0;
        if (player.IsGrinding || player.IsFlipping || player.IsGrabbing || player.IsManual || player.IsWallRiding) return;

        float spring = Mathf.Sin(_spring*Mathf.Pi);
        float duck = .8f*_rush+charge;
        _torso.Position += new Vector3(2.3f*_rush-1.5f*charge,2.9f*spring-1.75f*duck,0);
        _torso.Rotation += Vector3.Back*(.24f*spring-.27f*_rush-.14f*charge);
        _head.Rotation += Vector3.Back*(.22f*_rush-.16f*spring);
        for (int i=0;i<2;i++)
        {
            int side = 2*i-1;
            Bend(i,-1.26f+side*.34f,-.24f,.23f,_rush);
            _arms[i].Rotation += Vector3.Back*(side*spring*.76f-charge*.48f);
            _elbows[i].Rotation += Vector3.Back*(.47f*charge-.28f*spring);
        }
        if (_idle < 1) return;
        // Inspect the deck, turn a cuff up towards the visor, then scan the bay.
        float beat = (_idle-1)%10;
        float Gesture(float start,float span) =>
            Mathf.SmoothStep(start,start+.45f,beat)*(1-Mathf.SmoothStep(start+span-.45f,start+span,beat));
        float check = Gesture(.3f,1.6f), wrist = Gesture(3,2.1f), scan = Gesture(6.5f,2.4f);
        _torso.Rotation -= Vector3.Back*(.17f*check);
        _head.Rotation += new Vector3(0,(_facing.Side*(-.36f*wrist-.98f*scan)),.19f*scan-.39f*check-.25f*wrist);
        Bend(0,.99f,1.47f,.42f+.4f*Mathf.Sin(beat*7),wrist);
        _fingers[0].Rotation += Vector3.Right*(wrist*.68f);
    }

    private void PoseLanding(PlayerController player)
    {
        // Follow through toward the edge that struck first. A neat landing
        // springs open; on a rough one the other arm has to catch a second sway.
        float side = Mathf.Sign(_landingBias)*player.RideFacing;
        float beat = Mathf.Sin(Mathf.Pi*Mathf.Min(_landAge/.27f,1));
        float slow = Mathf.Sin(Mathf.Pi*_landAge/.5f);
        float lean = 0, lift = 0, spread = 0;
        switch (player.Landing)
        {
            case PlayerController.LandingQuality.Perfect:
                // Let the suspension take the impact before Ren springs up.
                lift = 1.7f*Mathf.Sin(Mathf.Pi*Mathf.Clamp((_landAge-.05f)/.22f,0,1));
                lean = -.15f*beat;
                spread = .75f*beat;
                break;
            case PlayerController.LandingQuality.Good:
                lift = -1.1f*beat;
                lean = .12f*side*beat;
                spread = .22f*beat;
                break;
            case PlayerController.LandingQuality.OK:
                lift = -2*beat;
                lean = .28f*side*slow*Mathf.Sin(12*_landAge);
                spread = .46f*slow;
                break;
            case PlayerController.LandingQuality.Bad:
                lift = -3*beat;
                lean = .58f*side*slow*Mathf.Sin(17*_landAge);
                spread = .94f*slow;
                break;
        }
        float weight = player.IsManual ? .65f : 1;
        _torso.Position += new Vector3(lean*7,lift,0)*weight;
        _torso.Rotation += Vector3.Back*(lean*weight);
        _head.Rotation -= Vector3.Back*(lean*.65f*weight);
        _arms[0].Rotation -= Vector3.Back*((spread+lean*2)*weight);
        _arms[1].Rotation += Vector3.Back*((spread-lean*2)*weight);
    }

    private void PoseTechnique(PlayerController player, float time, float dt)
    {
        _doingTrick = player.IsFlipping || player.IsGrinding || player.IsGrabbing;
        GripHand = -1;
        BothHands = false;
        Extend(0,6.5f);
        Extend(1,6.5f);
        _beamBend = _beamPulse = 0;
        float motion = _settings.ReducedMotion ? .42f : 1;
        _thrust = player.BoosterThrust;
        _turn = player.BoostersActive ? _thrust.X :
            _supported || player.IsWallRiding || player.IsRecovering || player.IsDead ? 0 :
            Mathf.MoveToward(_turn,player.TurnThrust,12*dt);
        if (player.IsRecovering || player.IsDead) return;
        if (_bank>0)
        {
            float weight = Mathf.SmoothStep(0,1,_bank);
            float rise = _wallPitch*player.RideFacing;
            float reach = player.VisualForm(ModuleType.Grind).Grind.Reach;
            float sweep = motion*(.09f*Mathf.Sin(time*8)+.3f*rise);
            _torso.Position += new Vector3(-2,-1,-4*player.RideFacing)*weight;
            _torso.Rotation += new Vector3(.48f*player.RideFacing,.25f,.22f*rise-.08f)*weight;
            _head.Rotation += new Vector3(-.35f*player.RideFacing,-.19f,.18f*rise)*weight;
            for (int i=0;i<2;i++)
            {
                float side = 2*i-1;
                Bend(i,side*(reach+.35f)+sweep,side*.38f-sweep,.24f*side,weight);
            }
            _beamBend = -2*weight;
            return;
        }
        if (player.IsManual)
        {
            float offset = _balance*player.RideFacing;
            float lean = .46f+.23f*offset;
            _torso.Rotation += Vector3.Back*lean;
            _torso.Position += new Vector3(-3-2*offset,2,0);
            _head.Rotation -= Vector3.Back*(lean*.7f);
            for (int i=0;i<2;i++)
            {
                float side = i*2-1;
                Bend(i,side*1.35f-offset*.75f,side*.3f,.26f*side,1);
            }
            _beamBend = 2*offset;
            return;
        }
        if (player.IsGrinding || _release>0)
        {
            var grind = player.VisualForm(ModuleType.Grind).Grind;
            float weight = _entryWeight*(player.IsGrinding ? 1 : _release);
            float offset = _balance*player.RideFacing;
            // Arms start a correction, the shoulders settle behind it.
            float correction = Mathf.Clamp(player.GrindBalance-_balance,-.42f,.42f)*player.RideFacing;
            if (player.IsGrinding) _lastBalance = correction;
            else correction = _lastBalance;
            float danger = Mathf.SmoothStep(.54f,.97f,Mathf.Abs(offset))*motion;
            float counter = offset*(.72f+.35f*danger)+correction*.84f*motion;
            float lift = 9*Mathf.Abs(grind.Pitch);
            float load = _railLoad+correction*.68f*(_settings.ReducedMotion ? 0 : 1);
            _torso.Position += new Vector3(-offset*3-2.7f*load,lift-Mathf.Abs(offset)*2-1.42f*Mathf.Abs(load),0)*weight;
            _torso.Rotation += new Vector3(.11f*load,.23f*load,.13f*load)*weight;
            _torso.Rotation += Vector3.Back*((grind.Lean+(.19f+.17f*danger)*offset)*weight);
            _torso.Rotation += Vector3.Up*((.18f*offset-.09f*grind.Yaw)*weight*motion);
            _head.Rotation -= Vector3.Back*((grind.Lean+.38f*offset+.17f*load)*weight);
            for (int i=0;i<2;i++)
            {
                float s = i*2-1;
                float wave = _settings.ReducedMotion ? 0 : Mathf.Sin(time*8+s)*(.07f+.24f*Mathf.Abs(offset))
                    +.45f*danger*Mathf.Sin(time*16+s);
                Bend(i,s*(grind.Reach+.36f*danger)-counter+wave-grind.Lean-.35f*load-.38f*_anticipation,s*.21f+counter*.68f-wave*.55f,
                    .25f*s+.34f*counter+.09f*Mathf.Sin(time*6+s),weight);
            }
        }
        else if (player.IsGrabbing)
        {
            float weight = player.Grip;
            var pose = player.VisualForm(ModuleType.Grab).Grip;
            GripHand = pose.Hand;
            BothHands = pose.OtherX.HasValue;
            float s = pose.Hand*2-1;
            _torso.Rotation += new Vector3(0,-.32f*pose.Yaw*motion,pose.Lean*(1+.24f*motion))*weight;
            float lift = 3+Mathf.Abs(pose.Roll)*4+Mathf.Abs(player.GrabTilt)*3;
            _torso.Position += new Vector3(s*1.6f,lift,0)*weight;
            _head.Rotation -= Vector3.Back*((.23f+pose.Lean)*weight);
            float counter = pose.Yaw*.63f+pose.Lean+.07f*Mathf.Sin(time*4);
            Bend(1-pose.Hand,-s*(1.34f+.34f*motion)+counter,-s*.46f-counter*.7f,-.4f*s,weight*.92f);
            _beamBend = -s*weight*1.6f*motion;
        }
        else if (player.IsFlipping)
        {
            var form = player.VisualForm(ModuleType.Flip);
            var flip = form.Flip;
            float progress = player.FlipProgress;
            // A faster flick leads the tuck on heel and kick rotations, while
            // a shove opens with the scoop. Leave the board's spin clock alone.
            float arc = Mathf.Sin(progress*Mathf.Pi);
            float phase = Mathf.Tau*flip.Beats*progress + arc*(flip.Twist+.32f*flip.Sweep);
            float weight = arc*motion;
            float tuck = flip.Tuck*(.5f-.5f*Mathf.Cos(phase));
            float twist = flip.Twist*Mathf.Sin(phase+.43f);
            // Open the shoulders before the board turns edge-on, then draw the
            // elbows back for the catch. Wrists follow the shoulders a beat later.
            float flick = Mathf.Sin(progress*Mathf.Tau);
            float open = arc*arc;
            float scoop = Mathf.Sign(form.Y)*flick;
            float edge = Mathf.Sign(form.X)*open;
            _torso.Position += new Vector3(twist*7+scoop+edge,tuck*3.35f+open*(form.Z==0 ? 1 : 2.5f),0)*weight;
            // Turn in depth with a shove and lead the catch with the visor.
            float yaw = (.26f*flip.Sweep+.31f*Mathf.Sign(form.Y))*flick+.39f*twist+.32f*edge;
            _torso.Rotation += new Vector3(.09f*scoop,yaw,twist+.17f*edge)*weight;
            _head.Rotation -= Vector3.Up*(yaw*.54f*weight);
            _head.Rotation -= Vector3.Back*((twist*.6f+.28f*tuck)*weight);
            for (int i=0;i<2;i++)
            {
                float s = i*2-1;
                float swing = Mathf.Sin(phase+s*.55f)*flip.Sweep+.33f*scoop;
                float catchTime = .74f+.12f*flip.Twist-.035f*s*flip.Sweep;
                float reach = flip.Reach+.55f*open+.39f*flick-.38f*Mathf.SmoothStep(catchTime,.96f,progress);
                float curl = Mathf.Sin(phase-.72f+s*.55f)*flip.Sweep;
                Bend(i,s*reach+swing+.44f*edge,s*(.16f+.87f*tuck-.31f*flick)-.47f*curl,
                    -s*(.29f+.24f*open)-.48f*curl,weight);
            }
            _beamPulse = tuck*weight;
            _beamBend = weight*(twist*7+flip.Sweep*Mathf.Sin(phase));
        }
        // Reverse the lean and nozzle deflection as the shoulders come around.
        float turn = _turn*_facing.Side;
        _torso.Rotation -= Vector3.Back*(.14f*motion*turn);
        _head.Rotation -= Vector3.Back*(.1f*motion*turn);
        for (int i=0;i<2;i++)
            _vanes[i].Rotation += Vector3.Back*(motion*(-turn*.51f+(i*2-1)*_beamPulse*.24f));
    }

    private void Grasp(PlayerController player)
    {
        var pose = player.VisualForm(ModuleType.Grab).Grip;
        Grasp(pose.Hand,GripPoint(_gripDirection*pose.X,pose.Z),player.Grip);
        if (pose.OtherX is float x) Grasp(1-pose.Hand,GripPoint(_gripDirection*x,pose.OtherZ),player.Grip);
    }

    internal Vector3 GripPoint(float x,float z)
    {
        float tip = Mathf.Pow(Mathf.Abs(x)/22,_form.Power);
        float y = _form.Rise*tip+_form.Thickness*Mathf.Sqrt(Mathf.Max(0,1-tip-z*z/64));
        return _board.ToGlobal(new(x,y,z));
    }

    private void Grasp(int hand, Vector3 point, float weight)
    {
        var target = _torso.ToLocal(point)-_arms[hand].Position;
        // Fold the upper arm farther out when the tip is pulled up close.
        float bend = (hand*2-1)*Mathf.Lerp(1.22f,.39f,Mathf.SmoothStep(11,22,target.Length()));
        float aim = Mathf.Atan2(target.X,-target.Y)+bend;
        var arm = _arms[hand];
        arm.Rotation = Vector3.Back*Mathf.LerpAngle(arm.Rotation.Z,aim,weight);
        var elbow = _elbows[hand];
        var reach = arm.ToLocal(point)-elbow.Position;
        float length = reach.Length();
        if (length<.01f) return;
        var turn = new Quaternion(Vector3.Down,reach/length);
        elbow.Quaternion = elbow.Quaternion.Slerp(turn,weight);
        _hands[hand].Rotation *= 1-weight;
        _fingers[hand].Rotation *= 1-Mathf.SmoothStep(.45f,1,weight);
        Extend(hand,Mathf.Lerp(6.5f,length-3,weight));
    }

    internal float JetPower => _thrust == Vector2.Zero ? Mathf.Abs(_turn) : _thrust.Length();

    internal (Vector3 Start, Vector3 Bend, Vector3 End) SteeringJet(int side)
    {
        // Resolve after SwingPack. The two ports keep their own depth through
        // a facing reversal, even when the deck and shoulders spin separately.
        var port = BoosterPort with { Z = side*BoosterPort.Z };
        var start = _pack.ToGlobal(port);
        if (_thrust != Vector2.Zero)
        {
            // In zero gravity the plume still indicates world-space thrust.
            var exhaust = new Vector3(-_thrust.X,_thrust.Y,0);
            return (start,start+exhaust*7,start+exhaust*17);
        }
        // Leave the lip straight. Only the tip trails the rotation.
        float pulse = _settings.ReducedFlash ? 0 : .55f*Mathf.Sin(_clock*22+side);
        float length = 4+JetPower*(7.5f+pulse);
        var bend = port+Vector3.Left*(length*.48f);
        var tip = port+new Vector3(-length,-3.8f*_turn*_facing.Side,side*.5f);
        return (start,_pack.ToGlobal(bend),_pack.ToGlobal(tip));
    }
}
