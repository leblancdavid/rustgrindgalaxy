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

    private void Shield(Vector2 center, float radius, Color color)
    {
        Stamp(Brush.Shield,center,Vector2.One*radius,Fade(color,color.A*(_settings.ReducedFlash ? .38f : .73f)));
        // Faceted translucent panels with open seams and a bright outer rim.
        for (int i = 0; i < 10; i++)
        {
            float angle = i * Mathf.Tau / 10;
            var left = Vector2.FromAngle(angle - .28f);
            var right = Vector2.FromAngle(angle + .28f);
            var a = center + left * radius;
            var b = center + right * radius;
            var c = center + right * (radius - 6);
            var d = center + left * (radius - 6);
            Face(Point(a), Point(b), Point(c), Fade(color, color.A * .36f));
            Face(Point(c), Point(d), Point(a), Fade(color, color.A * .16f));
            Beam(a, b, color, 2.4f);
            Beam(a, a.Lerp(b, .45f), Fade(Colors.White, color.A), 1);
        }
    }

    private void DrawActivation(Cast cast, Vector2 center, float t, Color color)
    {
        var cue = cast.Cue;
        float size = cue.Ultimate ? 1.3f : 1;
        var source = cast.Mouth;
        var forward = cue.From.DirectionTo(cue.To);
        if (forward == Vector2.Zero) forward = Vector2.Right;
        if (cue.Follow) Puff(source,9*size,Fade(color,color.A*.85f));
        if (IsInstanceValid(cue.Target))
        {
            if (cue.Id == "mirror_coil") Lightning(source,cast.End,size,color,Fade(Hot,color.A));
            else Stream(source,cast.End,Vector2.Up*15,1.8f*size,Fade(color,color.A*.74f),t,1.4f);
        }
        switch (cast.Role)
        {
            case SubmoduleRole.Defense: Defense(cast,center,t,size,color); break;
            case SubmoduleRole.Movement: Movement(cue.Id,source,forward,t,size,color); break;
            case SubmoduleRole.Utility: Utility(cast,center,forward,t,size,color); break;
            case SubmoduleRole.Offense:
                if (cue.Id == "static_discharge")
                    Lightning(source,Plane(BoardPose.Origin),size,color,Fade(Hot,color.A));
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
        var palm = cast.Mouth;
        var pack = Plane(_rider.Pack);
        switch (id)
        {
            case "hardlight_shield":
                Shield(center,radius,color);
                for (int s=-1;s<=1;s+=2)
                    Sweep(palm,center+Vector2.Right*radius*s,center+Vector2.Up*radius,4,core);
                break;
            case "repair_nanites":
                for (int i=0;i<6;i++)
                {
                    float u = Mathf.PosMod(t+i*.39f,1);
                    var p = Bow(pack,center+Vector2.Up*12,Vector2.FromAngle(i*2.4f)*31,u);
                    float r = 4*Mathf.Sin(u*Mathf.Pi);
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
                    var axis = Vector2.FromAngle(i*Mathf.Tau/8+.4f);
                    var p = center+axis*radius;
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
                        Crescent(center,axis,radius,12,10,Fade(new Color("af3821"),color.A));
                        Crescent(center,axis,radius+3,12,3,color);
                        Mote(p,1.8f,core);
                    }
                }
                break;
        }
    }
}
