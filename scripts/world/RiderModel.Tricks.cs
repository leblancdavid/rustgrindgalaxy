using Godot;

internal sealed partial class RiderModel
{
    private readonly Node3D[] _pistons = { new(), new() };
    private float _beamBend, _beamPulse, _turn, _release, _lastRailTime = -1;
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
        foreach (var vertex in BoardSurface)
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
    private void PoseTechnique(PlayerController player, float time)
    {
        _doingTrick = player.IsFlipping || player.IsGrinding || player.IsGrabbing;
        GripHand = -1;
        BothHands = false;
        Extend(0,6.5f);
        Extend(1,6.5f);
        _beamBend = _beamPulse = 0;
        float motion = _settings.ReducedMotion ? .42f : 1;
        _turn = player.TurnThrust*player.RideFacing;
        if (player.IsRecovering || player.IsDead) return;
        if (player.IsGrinding || _release>0)
        {
            var grind = player.VisualForm(ModuleType.Grind).Grind;
            float weight = _entryWeight*(player.IsGrinding ? 1 : _release);
            float offset = _balance*player.RideFacing;
            // Arms start a correction, the shoulders settle behind it.
            float correction = Mathf.Clamp(player.GrindBalance-_balance,-.42f,.42f)*player.RideFacing;
            if (player.IsGrinding) _lastBalance = correction;
            else correction = _lastBalance;
            float counter = offset*.72f+correction*.84f*motion;
            float lift = 9*Mathf.Abs(grind.Pitch);
            _torso.Position += new Vector3(-offset*3,lift-Mathf.Abs(offset)*2,0)*weight;
            _torso.Rotation += Vector3.Back*((grind.Lean+.19f*offset)*weight);
            _torso.Rotation += Vector3.Up*((.18f*offset-.09f*grind.Yaw)*weight*motion);
            _head.Rotation -= Vector3.Back*((grind.Lean+.38f*offset)*weight);
            for (int i=0;i<2;i++)
            {
                float s = i*2-1;
                float wave = _settings.ReducedMotion ? 0 : Mathf.Sin(time*8+s)*(.07f+.24f*Mathf.Abs(offset));
                Bend(i,s*grind.Reach-counter+wave-grind.Lean,s*.21f+counter*.68f-wave*.55f,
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
            _torso.Rotation += new Vector3(0,-.22f*pose.Yaw*motion,pose.Lean)*weight;
            float lift = 3+Mathf.Abs(pose.Roll)*4+Mathf.Abs(player.GrabTilt)*3;
            _torso.Position += new Vector3(s*1.6f,lift,0)*weight;
            _head.Rotation -= Vector3.Back*((.23f+pose.Lean)*weight);
            float counter = pose.Yaw*.63f+pose.Lean+.07f*Mathf.Sin(time*4);
            Bend(1-pose.Hand,-s*1.34f+counter,-s*.46f-counter*.7f,-.4f*s,weight*.88f);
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
            _torso.Position += new Vector3(twist*6+scoop,tuck*2+open*(form.Z==0 ? 1 : 2.5f),0)*weight;
            // Turn in depth with a shove and lead the catch with the visor.
            float yaw = (.18f*flip.Sweep+.21f*Mathf.Sign(form.Y))*flick+.29f*twist;
            _torso.Rotation += new Vector3(.09f*scoop,yaw,twist)*weight;
            _head.Rotation -= Vector3.Up*(yaw*.54f*weight);
            _head.Rotation -= Vector3.Back*((twist*.6f+.28f*tuck)*weight);
            for (int i=0;i<2;i++)
            {
                float s = i*2-1;
                float swing = Mathf.Sin(phase+s*.55f)*flip.Sweep+.33f*scoop;
                float catchTime = .74f+.12f*flip.Twist-.035f*s*flip.Sweep;
                float reach = flip.Reach+.33f*open+.25f*flick-.21f*Mathf.SmoothStep(catchTime,.96f,progress);
                float curl = Mathf.Sin(phase-.72f+s*.55f)*flip.Sweep;
                Bend(i,s*reach+swing,s*(.16f+.72f*tuck-.31f*flick)-.47f*curl,
                    -s*(.29f+.24f*open)-.48f*curl,weight);
            }
            _beamPulse = tuck*weight;
            _beamBend = weight*(twist*7+flip.Sweep*Mathf.Sin(phase));
        }
        _torso.Rotation -= Vector3.Back*(.14f*motion*_turn);
        _head.Rotation -= Vector3.Back*(.1f*motion*_turn);
        for (int i=0;i<2;i++)
            _vanes[i].Rotation += Vector3.Back*(motion*(-_turn*.51f+(i*2-1)*_beamPulse*.24f));
    }

    private void Grasp(PlayerController player)
    {
        var pose = player.VisualForm(ModuleType.Grab).Grip;
        Grasp(pose.Hand,GripPoint(_gripDirection*pose.X,pose.Z),player.Grip);
        if (pose.OtherX is float x) Grasp(1-pose.Hand,GripPoint(_gripDirection*x,pose.OtherZ),player.Grip);
    }

    internal Vector3 GripPoint(float x,float z)
    {
        float tip = Mathf.Pow(x/22,6);
        float y = 3.3f*tip+2.65f*Mathf.Sqrt(Mathf.Max(0,1-tip-z*z/64));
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
        if (Mathf.Abs(_turn)<=.04f) return default;
        var vane = _vanes[_turn>0 ? 0 : 1];
        float power = Mathf.Abs(_turn);
        float length = Mathf.Sqrt(power);
        // Start along the raised side's nozzle, then fan past the edge of the
        // board. Use the rider frame for the exhaust so a tuck can't reverse it.
        var start = vane.ToGlobal(new(0,-4.2f,4*_facing.Side));
        var up = _rider.GlobalBasis.Y;
        var right = new Vector3(up.Y,-up.X,0).Normalized();
        var bend = start-(vane.GlobalBasis.Y*8+up*14)*length;
        var end = start-(right*(Mathf.Sign(_turn)*Facing*27)+up*31)*length;
        return (start,bend,end,power);
    }
}
