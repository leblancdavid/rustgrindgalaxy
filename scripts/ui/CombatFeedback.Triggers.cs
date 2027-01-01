using Godot;

public partial class CombatFeedback
{
    private void ArcSegments(Vector2 center, float radius, int count, float coverage, Color color, float width)
    {
        float step = Mathf.Tau / count;
        for (int i = 0; i < count; i++)
        {
            float angle = i * step + (_settings.ReducedMotion ? 0 : _time * 1.8f);
            var p = center + Vector2.FromAngle(angle) * radius;
            for (int j = 1; j <= 5; j++)
            {
                var next = center + Vector2.FromAngle(angle + step * coverage * j / 5) * radius;
                Beam(p, next, color, width);
                p = next;
            }
            Mote(p, width * .8f, Fade(Hot, color.A));
        }
    }

    private float ShieldRadius => _settings.ReducedMotion ? 25 : 25+Mathf.Sin(_time*6);
    private const int ShieldPanels = 10;

    // Trace back along the actual shot tangent to the near side of the shield.
    // This also places the pulse correctly for a low or glancing hit.
    private Vector2 ShieldEntry(Vector2 point, Vector2 direction)
    {
        var across = direction.Orthogonal();
        float offset = Mathf.Clamp((point-RiderPosition).Dot(across)/ShieldRadius,-.95f,.95f);
        return across*offset-direction*Mathf.Sqrt(1-offset*offset);
    }

    private Rect2 _roundTarget;

    internal void MeetShield(ProjectileModel model, BulletProjectile shot)
    {
        var projected = Plane(model.Position);
        var toRider = RiderPosition-projected;
        if (toRider.LengthSquared()>30*30 || _player.IsDead ||
            !_player.GuardsRounds && _player.InvulnerabilityTimeRemaining<=0) return;
        // A near miss can cross the decorative rim. Project both collision
        // boxes onto the axis across the shot so it can fly past uninterrupted.
        if (_roundTarget.Size==Vector2.Zero)
        {
            var hull = _player.GetNode<CollisionShape2D>("CollisionShape2D");
            var round = shot.GetNode<CollisionShape2D>("CollisionShape2D");
            var size = hull.Shape.GetRect().Size+round.Shape.GetRect().Size;
            _roundTarget = new(hull.Position-round.Position-size*.5f,size);
        }
        var direction = shot.TravelDirection;
        var across = direction.Orthogonal();
        var offset = _player.GlobalPosition+_roundTarget.GetCenter()-shot.GlobalPosition;
        if (Mathf.Abs(offset.Dot(across))>_roundTarget.Size.Dot(across.Abs())*.5f) return;
        // Hold the nose at the rim for the final frames of approach. Ease off
        // if the rider moves clear. The physics body and hit timing never move.
        float closing = toRider.Dot(direction);
        if (closing<=-6) return;
        var edge = ShieldEntry(projected,direction)*ShieldRadius;
        float shift = 3-(edge+toRider).Dot(direction);
        if (shift>0) model.Position -= new Vector3(direction.X,-direction.Y,0)*
            (shift*Mathf.SmoothStep(-6,0,closing));
    }

    private void Shield(Vector2 center, float radius, Color color, bool resting = false, float progress = 1)
    {
        Stamp(Brush.Shield,center,Vector2.One*radius,Fade(color,color.A*(_settings.ReducedFlash ? .38f : .73f)*(resting ? .42f : 1)));
        for (int i=0;i<ShieldPanels;i++)
        {
            float angle = i*Mathf.Tau/ShieldPanels;
            if (!resting)
            {
                // Close from below the deck up to the crown, in two halves.
                float delay = .13f*(1-Mathf.Sin(angle));
                float closed = Mathf.SmoothStep(delay,delay+.21f,progress);
                float charge = _settings.ReducedFlash ? 0 : 4*closed*(1-closed);
                ShieldPanel(center,radius+8*(1-closed),angle,Fade(color,color.A*closed),charge);
            }
            else
            {
                // Thin, separated arcs keep the visor and underside of the board clear.
                var axis = Vector2.FromAngle(angle);
                var ink = Fade(color,color.A*(1-.68f*Mathf.Max(0,axis.Y)));
                Beam(center+Vector2.FromAngle(angle-.25f)*radius,center+Vector2.FromAngle(angle+.25f)*radius,ink,1.18f);
                Beam(center+axis*(radius-1.9f),center+axis*radius,ink,1);
            }
        }
    }

    // The same seams stay visible as light travels out from a struck panel.
    private void ShieldPanel(Vector2 center, float radius, float angle, Color color, float charge)
    {
        var left = Vector2.FromAngle(angle - .28f);
        var right = Vector2.FromAngle(angle + .28f);
        var a = center + left * radius;
        var b = center + right * radius;
        var c = center + right * (radius - 6);
        var d = center + left * (radius - 6);
        Face(Point(a), Point(b), Point(c), Fade(color, color.A * (.36f+.54f*charge)));
        Face(Point(c), Point(d), Point(a), Fade(color, color.A * (.16f+.51f*charge)));
        Beam(a, b, color, 2.4f+1.7f*charge);
        Beam(a, a.Lerp(b, .45f+.55f*charge), Fade(Colors.White, color.A), 1);
    }

    private void DrawGuard(Blow hit, Vector2 point, float t, float fade)
    {
        var normal = -hit.Direction;
        float strength = fade*hit.Strength*(hit.Repeat ? .72f : 1);
        float radius = ShieldRadius;
        float front = 1-(1-t)*(1-t);
        float bearing = normal.Angle();
        for (int i=0;i<ShieldPanels;i++)
        {
            float angle = i*Mathf.Tau/ShieldPanels;
            float arc = Mathf.Abs(Mathf.AngleDifference(bearing,angle));
            float wave = 1-Mathf.SmoothStep(.25f,1,Mathf.Abs(arc-1.56f*front));
            if (wave<=0) continue;
            float lift = _settings.ReducedMotion ? 0 : hit.ShieldBroken ? front*(10+4*(i%3)) : wave*strength*3;
            ShieldPanel(RiderPosition,radius+lift,angle,Fade(hit.FlashColor,wave*strength),wave);
        }
        var glow = Fade(hit.FlashColor,strength);
        // Relight the cells under the moving pressure front. Orient the field
        // in rider space so the seams meet those on the resting shield.
        var cells = hit.ShieldBroken ? Fade(glow,strength*(1-Mathf.SmoothStep(.08f,.43f,t))) : glow;
        Stamp(Brush.Shield,RiderPosition,Vector2.One*radius,cells,offset:1+bearing+Mathf.Pi);
        Puff(point,15,glow);
        Crescent(RiderPosition,normal,radius+2+6*front,12+10*front,3*(1-t),glow);
        if (!_settings.ReducedFlash)
            Glint(point,10*(1-t),Fade(Hot,strength),bearing);
    }

    private void DrawActivation(Cast cast, Vector2 center, float t, Color color)
    {
        var cue = cast.Cue;
        float size = cue.Ultimate ? 1.3f : 1;
        var source = cast.Mouth;
        var forward = cue.From.DirectionTo(cue.To);
        if (forward == Vector2.Zero) forward = Vector2.Right;
        // Both can fire together on rail entry. Keep their charge on the
        // perimeter and leave the brighter, directional pulse for a block.
        bool barrier = cue.Id is "hardlight_shield" or "static_discharge";
        if (cue.Follow) Puff(source,(barrier ? 5 : 9)*size,Fade(color,color.A*(barrier ? .54f : .85f)));
        if (IsInstanceValid(cue.Target))
        {
            if (cue.Id == "mirror_coil") Lightning(source,cast.End,size,color,Fade(Hot,color.A));
            else
            {
                float travel = 1-(1-t)*(1-t);
                Stream(source,cast.End,Vector2.Up*15,1.8f*size,Fade(color,color.A*.74f),travel,1.4f,glint:size);
            }
        }
        switch (cast.Role)
        {
            case SubmoduleRole.Defense: Defense(cast,center,t,size,color); break;
            case SubmoduleRole.Movement: Movement(cast,forward,t,size,color); break;
            case SubmoduleRole.Utility: Utility(cast,center,forward,t,size,color); break;
            case SubmoduleRole.Offense:
                if (cue.Id == "static_discharge")
                {
                    var terminal = Plane(BoardPose.Origin);
                    var via = center+new Vector2(source.X<center.X ? -26 : 26,10);
                    Lightning(source,via,size*.51f,Fade(color,color.A*.73f),Fade(Hot,color.A*.61f));
                    Lightning(via,terminal,size*.41f,Fade(color,color.A*.63f),Fade(Hot,color.A*.5f));
                    if (Crossed(cast.Born+.09f)) Shed(terminal,-forward,Gold,4,146);
                }
                else for (int s=-1;s<=1;s+=2)
                    Crescent(center,forward*s,32,23,6,color);
                break;
        }
    }

    private void Defense(Cast cast, Vector2 center, float t, float size, Color color)
    {
        string id = cast.Cue.Id;
        float rise = 1-(1-t)*(1-t);
        float radius = (27+6*Mathf.Sin(t*Mathf.Pi))*size;
        var core = Fade(Hot,color.A);
        var board = Plane(BoardPose.Origin);
        var pack = Plane(_rider.Pack);
        switch (id)
        {
            case "hardlight_shield":
                Shield(center,radius,Fade(color,color.A*.52f),progress:t);
                for (int s=-1;s<=1;s+=2)
                    Sweep(center+Vector2.Right*radius*s,center+new Vector2(s,-1)*radius,
                        center+Vector2.Up*radius,2.3f,Fade(core,core.A*.76f),trace:Mathf.SmoothStep(.17f,.56f,t));
                break;
            case "repair_nanites":
                for (int i=0;i<6;i++)
                {
                    float u = Mathf.PosMod(t+i*.39f,1);
                    var bend = Vector2.FromAngle(i*2.4f)*31;
                    var p = Bow(pack,center+Vector2.Up*12,bend,u);
                    float r = 4*Mathf.Sin(u*Mathf.Pi);
                    if (!_settings.ReducedMotion)
                        Filament(Bow(pack,center+Vector2.Up*12,bend,Mathf.Max(0,u-.16f)),p,r*.23f,Fade(color,.66f*color.A));
                    Beam(p-Vector2.Right*r,p+Vector2.Right*r,color,2.6f);
                    Beam(p-Vector2.Up*r,p+Vector2.Up*r,color,2.6f);
                    Mote(p,1,core);
                }
                break;
            case "purge":
                for (int j=0;j<3;j++)
                {
                    var p = center+Vector2.Up*(rise*53-25-j*10);
                    Crescent(p,Vector2.Up,0,29-j*3,5-j,color);
                    Glint(p+Vector2.Right*(j*18-18),6,core);
                }
                break;
            case "softfall": case "safety_net":
                for (int j=-2;j<=2;j++)
                {
                    float w = 31-3*Mathf.Abs(j);
                    var p = board+new Vector2(0,6+j*4);
                    Crescent(p,Vector2.Down,0,w,2.8f,color);
                    if (id=="safety_net")
                        Sweep(p+new Vector2(j*11,-21),p+new Vector2(j*8,8),p+new Vector2(j*5,4),2,core);
                    else Mote(p+new Vector2(j*12,-rise*16),2,core);
                }
                break;
            case "sanctuary":
                var site = cast.Cue.Held ? center : cast.End;
                float extent = cast.Cue.Held ? 48 : 80;
                for (int s=-1;s<=1;s+=2)
                {
                    var edge = site+Vector2.Right*extent*s;
                    Sweep(edge,edge+Vector2.Up*extent,site+Vector2.Up*extent,6,color,.6f,.3f,16);
                    Glint(edge,9,core);
                    Crescent(site,Vector2.Up*s,9,extent,4,color);
                }
                Glint(site+Vector2.Up*extent,13,core);
                break;
            case "flash_step": case "phase_skin":
                for (int j=0;j<4;j++)
                {
                    float sign = id == "phase_skin" && j%2==0 ? 1 : -1;
                    var axis = Vector2.Right*sign*_rider.Facing;
                    var echo = center+axis*(10+j*8*rise);
                    Crescent(echo,axis,8,24,7-j,Fade(color,color.A*(.82f-j*.14f)));
                    if (id=="flash_step") Glint(echo+Vector2.Up*(j*11-16),8,core);
                    else Mote(echo+axis*10,4,Fade(Ink,color.A*.65f));
                }
                break;
            case "mirror_coil": case "capacitor_guard":
                for (int i=0;i<3;i++)
                {
                    var axis = Vector2.FromAngle(t*3+i*Mathf.Tau/3);
                    var p = center+axis*radius;
                    if (color.A>.3f && EmitAt(5,i*.33f)) Shed(p,-axis.Orthogonal(),Gold,1,167);
                    if (id=="mirror_coil")
                    {
                        Crescent(center,axis,radius,24,6,color);
                        Crescent(center,axis,radius-4,21,2,core);
                    }
                    else
                    {
                        Lightning(p,pack,.53f,color,core);
                        Mote(p,5,color);
                    }
                    Glint(p,7,core,t*2);
                }
                break;
            case "heat_screen": case "cold_snap": case "dread_field":
                for (int i=0;i<8;i++)
                {
                    var axis = Vector2.FromAngle(i*Mathf.Tau/8+t*.73f);
                    float range = id == "heat_screen" && cast.Cue.Held ? 45 : 80;
                    var p = center+axis*Mathf.Lerp(24,range,rise);
                    if (id=="heat_screen")
                        RingFlame(p,axis,size,color,i);
                    else if (id=="cold_snap")
                    {
                        Crystal(p,axis,11,4,color);
                        Glint(p,7,core,.7f);
                        if (i%2==0 && Crossed(cast.Born+.11f))
                        {
                            Smoke(p,axis*126,Fade(Glacier,.62f*color.A),16,.49f,12);
                            Shed(p,axis,Glacier,2,174,ice:true);
                        }
                    }
                    else
                    {
                        Crescent(p,-axis,3,17,6,color);
                        Mote(p-axis*5,4,Fade(Ink,color.A));
                    }
                }
                break;
            case "siphon_veil":
                for (int i=0;i<5;i++)
                {
                    var axis = Vector2.FromAngle(i*Mathf.Tau/5+t*2);
                    var p = center+axis*47;
                    Sweep(p,center+axis.Orthogonal()*44,pack,5,color);
                    Mote(Bow(p,pack,axis.Orthogonal()*18,rise),3,core);
                }
                break;
            case "kiln_plating": case "backdraft": case "adaptive_shell": case "ice_aegis":
                for (int i=0;i<8;i++)
                {
                    // Stagger opposing plates in pairs. Tiny hot filings or
                    // frost chips escape along the seam as each pair seats.
                    float delay = (i%4)*.044f;
                    float lockIn = Mathf.SmoothStep(delay,delay+.23f,t);
                    var axis = Vector2.FromAngle(i*Mathf.Tau/8+.4f+(1-lockIn)*.39f);
                    var p = center+axis*(radius+10*(1-lockIn));
                    if (Crossed(cast.Born+(delay+.23f)*cast.Cue.Lifetime))
                    {
                        if (id=="kiln_plating")
                        {
                            Shed(p,axis.Rotated(.71f),Gold,2,156);
                            if (i%2==0) Smoke(p,axis*98,Fade(Soot,.64f*color.A),14,.47f,29,true);
                        }
                        else if (id=="ice_aegis")
                        {
                            Shed(p,axis,Glacier,1,108,ice:true);
                            Smoke(p,axis*82,Fade(Glacier,.46f*color.A),12,.48f,8);
                        }
                    }
                    if (id=="ice_aegis")
                    {
                        Crystal(p,axis,8+i%3*4,6,color);
                        Spike(p,p+axis*9,2,core);
                    }
                    else if (id=="backdraft")
                        RingFlame(p,axis,.93f*size,color,i);
                    else if (id=="adaptive_shell")
                    {
                        var tip = p+axis.Orthogonal()*16;
                        Sweep(p-axis*6,p+axis*13,tip,9,color);
                        Sweep(p-axis*6,p,tip,2,core);
                    }
                    else
                    {
                        Crescent(p,axis,0,12,10,Fade(new Color("af3821"),color.A));
                        Crescent(p,axis,3,12,3,color);
                        Mote(p,1.8f,core);
                    }
                }
                break;
        }
    }
}
