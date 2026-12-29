using Godot;

internal sealed partial class RiderModel
{
    private readonly Node3D[] _pistons = { new(), new() };
    private float _beamBend, _beamPulse, _turn, _release, _lastRailTime = -1;
    private Vector2 _thrust;
    private Transform3D _railPose;
    private float _entryWeight, _lastBalance;
    private int _gripDirection;
    private bool _doingTrick;
    internal int GripHand { get; private set; } = -1;
    internal bool BothHands { get; private set; }
    internal Vector3 GrindContact { get; private set; }
    internal Vector3 Fingertips(int hand) => _fingers[hand].ToGlobal(new(0,-1.5f,0));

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
            _rush = _idle = _spring = 0;
            return;
        }
        bool riding = player.IsOnFloor() && !player.IsGrinding;
        float speed = Mathf.Abs(player.Velocity.X);
        float charge = riding ? _crouch*_crouch : 0;
        float drive = riding ? Mathf.SmoothStep(.82f,1.36f,speed/player.GroundSpeed)*(1-charge) : 0;
        _rush = Mathf.Lerp(_rush,drive,1-Mathf.Exp(-12*dt));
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
        if (riding && _landAge < .44f)
        {
            float recover = Mathf.Sin(Mathf.Pi*Mathf.Min(_landAge/.44f,1));
            float wobble = Mathf.SmoothStep(.58f,.96f,Mathf.Abs(_landingBias))*Mathf.Sign(_landingBias)
                *player.RideFacing*recover*Mathf.Sin(_landAge*16);
            float snap = _perfect ? Mathf.Sin(Mathf.Pi*Mathf.Min(_landAge/.28f,1)) : 0;
            _torso.Position += new Vector3(3*wobble+1.8f*snap,1.5f*snap,0);
            _torso.Rotation += Vector3.Back*(.31f*wobble-.16f*snap);
            _arms[0].Rotation -= Vector3.Back*(.85f*snap+1.12f*wobble);
            _arms[1].Rotation += Vector3.Back*(.53f*snap-1.12f*wobble);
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

    private void PoseTechnique(PlayerController player, float time)
    {
        _doingTrick = player.IsFlipping || player.IsGrinding || player.IsGrabbing;
        GripHand = -1;
        BothHands = false;
        Extend(0,6.5f);
        Extend(1,6.5f);
        _beamBend = _beamPulse = 0;
        float motion = _settings.ReducedMotion ? .42f : 1;
        _thrust = player.BoosterThrust;
        _turn = player.BoostersActive ? _thrust.X : player.TurnThrust;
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
            _torso.Position += new Vector3(-offset*3,lift-Mathf.Abs(offset)*2,0)*weight;
            _torso.Rotation += Vector3.Back*((grind.Lean+(.19f+.17f*danger)*offset)*weight);
            _torso.Rotation += Vector3.Up*((.18f*offset-.09f*grind.Yaw)*weight*motion);
            _head.Rotation -= Vector3.Back*((grind.Lean+.38f*offset)*weight);
            for (int i=0;i<2;i++)
            {
                float s = i*2-1;
                float wave = _settings.ReducedMotion ? 0 : Mathf.Sin(time*8+s)*(.07f+.24f*Mathf.Abs(offset))
                    +.45f*danger*Mathf.Sin(time*16+s);
                Bend(i,s*(grind.Reach+.36f*danger)-counter+wave-grind.Lean,s*.21f+counter*.68f-wave*.55f,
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

    internal (Vector3 Start, Vector3 Bend, Vector3 End, float Strength) SteeringJet()
    {
        if (_thrust.LengthSquared() > .001f)
        {
            // Thrust is in world space. Keep the jet on the pack even when
            // the board flips or the rider turns to face a different way.
            var exhaust = new Vector3(-_thrust.X,_thrust.Y,0);
            return (Pack,Pack+exhaust*19,Pack+exhaust*48,_thrust.Length());
        }
        if (Mathf.Abs(_turn)<=.04f) return default;
        float power = Mathf.Abs(_turn);
        float side = -Mathf.Sign(_turn);
        // Travel intent flips before the shoulders turn. Use the vane still
        // facing the raised end, sliding across its vent as it turns in depth.
        var vane = _vanes[side*_facing.Side < 0 ? 0 : 1];
        float vent = Mathf.Lerp(_facing.Side,-side,_facing.Weight);
        var start = vane.ToGlobal(new(0,-4.2f,4*vent));
        var up = _rider.GlobalBasis.Y.Normalized();
        float phase = _clock*17 - 2*side*Mathf.Atan2(up.X,up.Y);
        float curl = Mathf.Sin(phase);
        Vector3 bend, end;
        if (_doingTrick || _release>0)
        {
            // During a trick the board can spin independently of the rider.
            var outward = new Vector3(up.Y,-up.X,0)*side;
            bend = start+outward*(16+3*curl)-vane.GlobalBasis.Y*5;
            end = start+outward*(19+2*Mathf.Cos(phase))-up*(24-2*curl);
        }
        else
        {
            // Sweep out above the raised kicktail before curling underneath.
            // The two guides move with the suspension, even when inverted.
            var deck = BoardPose;
            bend = deck*new Vector3(side*(36+2*curl),_form.Rise+15,0);
            end = deck*new Vector3(side*(28+1.25f*Mathf.Cos(phase)-1.8f*_facing.Weight),-7-power+1.15f*curl,0);
        }
        // Grow along the curve so short bursts also clear the field.
        float t = Mathf.SmoothStep(0,.4f,power);
        var control = start.Lerp(bend,t);
        return (start,control,control.Lerp(bend.Lerp(end,t),t),power);
    }
}
