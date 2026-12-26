using Godot;

public partial class CombatFeedback
{
    private void Movement(string id, Vector2 source, Vector2 forward, float t, float size, Color color)
    {
        var board = Plane(BoardPose.Origin);
        var nose = Plane(BoardPose*new Vector3(20,1,0));
        var tail = Plane(BoardPose*new Vector3(-20,1,0));
        var deck = tail.DirectionTo(nose);
        if (deck.Dot(forward)<0) deck = -deck;
        var up = deck.Orthogonal()*Mathf.Sign(forward.X);
        var core = Fade(Hot,color.A);
        float thrust = size*(.58f+.42f*Mathf.Sin(t*Mathf.Pi));
        switch (id)
        {
            case "rocket_kick": case "blast_lift": case "afterburner":
                var jet = id == "blast_lift" ? Vector2.Down : -forward;
                if (id == "afterburner")
                {
                    for (int s=-1;s<=1;s+=2)
                    {
                        var port = Plane(BoardPose*new Vector3(0,0,s*7));
                        Stream(port,source+jet*(76*thrust)+up*s*8,up*(s*6),5*size,color,t,1.3f);
                        if (EmitAt(8,s*.25f))
                            Smoke(source+jet*(55*thrust)+up*s*6,jet*94,Fade(Ash,color.A*.65f),12,.47f,25,true);
                    }
                }
                else Flame(source,source+jet*81*thrust,jet,1.22f*size,color.A);
                for (int i=0;i<3;i++)
                    Crescent(source,jet,(11+i*14)*thrust,6+i*2,3,core);
                break;
            case "spring_tendon": case "rebound":
                var low = board+Vector2.Down*(12+19*thrust);
                if (id=="spring_tendon")
                    for (int j=0;j<5;j++)
                    {
                        var p = board.Lerp(low,j/5f);
                        var q = board.Lerp(low,(j+1)/5f);
                        Sweep(p-Vector2.Right*10,p+Vector2.Right*28,q-Vector2.Right*10,3,color,.6f,.7f);
                    }
                else
                {
                    Sweep(tail,low+Vector2.Down*30,nose,6,color);
                    for (int s=-1;s<=1;s+=2)
                        Spike(low,low+new Vector2(23*s,-32),4,core);
                }
                break;
            case "lubricant_burst":
                Sweep(nose,board+Vector2.Down*9,source-forward*39,6,color);
                for (int j=0;j<7;j++)
                {
                    var p = source-forward*((j+2)*8*t)+Vector2.Up*(Mathf.Sin(j*5)*8+t*11);
                    Stamp(Brush.Bubble,p,Vector2.One*(3+j%3),color);
                }
                break;
            case "updraft": case "ghost_descent":
                for (int s=-1;s<=1;s+=2)
                {
                    var root = source+new Vector2(9*s,2);
                    var tip = board+new Vector2((31+11*t)*s,id=="updraft" ? -42 : -12);
                    var wind = board+new Vector2(59*s,37);
                    Sweep(root,wind,tip,6*size,color,.42f);
                    if (id=="updraft")
                        Crescent(tip,Vector2.Right*s,0,14,3,core);
                    else for (int i=0;i<3;i++)
                        Sweep(root,wind,tip+new Vector2(i*s*3,i*11),3,Fade(color,color.A*.6f));
                }
                break;
            case "vector_jets": case "air_brake":
                float reverse = id=="air_brake" ? 1 : -1;
                for (int s=-1;s<=1;s+=2)
                {
                    var tip = source+deck*(reverse*57*thrust)+up*s*(15+5*thrust);
                    var bend = source+deck*(reverse*33*thrust)+up*s*(reverse>0 ? -13 : 24);
                    Sweep(source,bend,tip,6*size,color,.65f);
                    Sweep(source,bend,tip,2*size,core);
                    Glint(Bow(source,tip,(bend-source.Lerp(tip,.5f))*.5f,t),4,core);
                }
                if (reverse>0) Crescent(board,deck,37,30,7,color);
                break;
            case "rail_accelerator":
                var exhaust = source-deck*(82*thrust);
                var arc = up*(9+3*Mathf.Sin(t*Mathf.Tau));
                Stream(source,exhaust,arc,2.6f,color,t,1.3f);
                for (int i=0;i<4;i++)
                {
                    float u = (i+t)*.24f;
                    var p = Bow(source,exhaust,arc,u);
                    var axis = (deck*thrust+arc*((u-.5f)*.097f)).Normalized();
                    Crescent(p,axis,0,12-i,5-i*.8f,color);
                    Glint(p+axis.Orthogonal()*((i%2==0 ? -1 : 1)*(10-i)),4,core);
                }
                break;
            case "quickshift":
                for (int s=-1;s<=1;s+=2)
                {
                    var hook = board+deck*46*s;
                    Sweep(board-up*8*s,hook+up*34*s,hook,5,color);
                    Spike(hook,hook-deck*15*s-up*12*s,4,core);
                }
                break;
            case "momentum_bank": case "gyroscope":
                for (int i=0;i<3;i++)
                {
                    var axis = id=="gyroscope" ? deck.Rotated(i*1.05f+t*2) : deck;
                    float radius = id=="gyroscope" ? 28 : 25-i*5;
                    var p = board+axis*radius;
                    var q = board-axis*radius;
                    var height = axis.Orthogonal()*(13+i*4);
                    Sweep(p,board+height,q,3,color,.44f,.44f);
                    Sweep(q,board-height,p,3,color,.44f,.44f);
                    Glint(Bow(p,q,height*.5f,t),5,core);
                }
                break;
            case "balance_servo": case "guide_rails":
                for (int s=-1;s<=1;s+=2)
                {
                    var p = board+deck*s*21;
                    if (id=="balance_servo")
                    {
                        Crescent(p,deck*s,6,17,4,color);
                        Glint(p+up*(s*12*(1-t)),6,core);
                    }
                    else
                    {
                        var tip = board+forward*s*(68+21*thrust)+Vector2.Down*9;
                        for (int edge=-1;edge<=1;edge+=2)
                        {
                            var bend = up*(edge*(8+3*thrust));
                            var port = p+up*edge*2;
                            Sweep(port,port.Lerp(tip,.5f)+bend*2,tip,3*size,color,.64f);
                            Glint(Bow(port,tip,bend,t),5,core);
                        }
                    }
                }
                break;
            case "shadow_dash": case "slipstream":
                for (int i=-1;i<=1;i++)
                {
                    var origin = board+up*i*9;
                    var end = origin-forward*(91-17*i*i)*thrust;
                    var mid = origin.Lerp(end,.55f)+up*(i*17+8);
                    Sweep(origin,mid,end,8,Fade(Ink,color.A*.57f),.47f);
                    Sweep(origin,mid+up*4,end,4,color,.45f);
                    if (id=="shadow_dash")
                        Crescent(board-forward*(24+i*17),forward,0,24,5,color);
                    else
                        Sweep(origin,origin+up*(i*28-9),board+forward*69,4,color);
                }
                break;
        }
    }

    private void Utility(Cast cast, Vector2 center, Vector2 forward, float t, float size, Color color)
    {
        string id = cast.Cue.Id;
        var a = cast.Mouth;
        var board = Plane(BoardPose.Origin);
        var core = Fade(Hot,color.A);
        var target = IsInstanceValid(cast.Cue.Target) ? cast.End : a+forward*28;
        float spread = (1-(1-t)*(1-t))*size;
        switch (id)
        {
            case "breach_charge":
                for (int i=0;i<6;i++)
                {
                    var axis = Vector2.FromAngle(i*Mathf.Tau/6);
                    var p = center+axis*(cast.Cue.Held ? 40 : 80)*spread;
                    Crescent(p,axis,0,13,6,color);
                    Spike(p,p+axis*11,3,core);
                }
                break;
            case "thermal_scan": case "survey_pulse": case "trajectory_lens":
                if (id=="trajectory_lens")
                {
                    for (int i=0;i<9;i++)
                    {
                        var p = Bow(a,a+forward*96+Vector2.Down*33,Vector2.Up*28,i/8f);
                        Mote(p,i==8 ? 4 : 1.7f,color);
                    }
                    Crescent(a,forward,8,10,3,core);
                    break;
                }
                for (int j=0;j<3;j++)
                {
                    float r = (29+spread*73)*(1-j*.22f);
                    if (id=="survey_pulse")
                        Crescent(a,forward,r,r*.69f,4-j,color);
                    else
                    {
                        var axis = forward.Rotated(-.64f+t*1.4f-j*.15f);
                        Face(Point(a),Point(a+axis*r),Point(a+axis.Rotated(.19f)*r),Fade(color,.43f*color.A),Fade(color,0));
                        Crescent(a,axis,r,10,3,core);
                    }
                }
                break;
            case "salvage_magnet": case "rail_magnet": case "reclaimer":
                for (int i=0;i<5;i++)
                {
                    float u = Mathf.PosMod(i*.37f+t,1);
                    var axis = Vector2.FromAngle(i*Mathf.Tau/5);
                    if (id=="rail_magnet") axis = Vector2.Down.Rotated((i-2)*.55f);
                    var from = center+axis*(id=="salvage_magnet" ? 78 : 55);
                    var to = id=="rail_magnet" ? board : a;
                    var p = Bow(from,to,axis.Orthogonal()*13,u);
                    Sweep(from,from.Lerp(to,.5f)+axis.Orthogonal()*26,to,2.4f,Fade(color,color.A*.65f));
                    if (id=="reclaimer") Glint(p,8,core,t*4);
                    else if (id=="rail_magnet") Crescent(p,axis,0,8,3,core);
                    else
                    {
                        Spike(p,p+axis*6,3,color);
                        Spike(p,p-axis*6,3,core);
                    }
                }
                break;
            case "prospector":
                for (int i=-1;i<=1;i++)
                {
                    var p = a+forward*31+new Vector2(i*9,-10-7*Mathf.Sin(t*4+i));
                    Spike(p,p+Vector2.Up*(i==0 ? 12 : 7),5,color);
                    Spike(p,p+Vector2.Down*7,5,core);
                }
                Crescent(a,forward,18,16,3,color);
                break;
            case "overcharger": case "dynamo": case "relay":
                for (int i=0;i<3;i++)
                {
                    var axis = Vector2.FromAngle(i*Mathf.Tau/3+t*4);
                    var p = id=="dynamo" ? board+axis*21 : a+axis*25;
                    if (id=="relay")
                    {
                        var next = a+axis.Rotated(Mathf.Tau/3)*25;
                        Lightning(p,next,.62f,color,core);
                        Mote(p,4,core);
                    }
                    else if (id=="overcharger")
                    {
                        Lightning(p,a,.67f,color,core);
                        Glint(p,7,core);
                    }
                    else
                    {
                        Crescent(board,axis,21,17,5,color);
                        Stream(p,a,forward*9,1.6f,color,t);
                    }
                }
                break;
            case "combo_keeper":
                for (int s=-1;s<=1;s+=2)
                {
                    var far = a+forward*s*27;
                    Sweep(a,far+Vector2.Up*22,far,4,color);
                    Sweep(far,far+Vector2.Down*22,a,4,color);
                    Glint(far,7,core);
                }
                break;
            case "threat_fade":
                for (int i=0;i<5;i++)
                {
                    var p = center+Vector2.Up*(i*10-19);
                    Sweep(p+forward*8,p-forward*22,p-forward*(44+t*27)+Vector2.Up*(13-i*7),4,Fade(color,.72f*color.A));
                    Puff(p-forward*(t*42),17,Fade(Ink,color.A*.72f));
                }
                break;
            case "target_lock": case "null_signal": case "entropy_tag": case "smelter": case "cryo_lock":
                float radius = 25-8*spread;
                for (int i=0;i<4;i++)
                {
                    var axis = Vector2.FromAngle(i*Mathf.Pi*.5f);
                    var p = target+axis*radius;
                    if (id=="target_lock")
                    {
                        Crescent(target,axis,radius,10,3,color);
                        Spike(p+axis*6,p-axis*6,2,core);
                    }
                    else if (id=="smelter")
                    {
                        RingFlame(p,axis,.73f,color,i);
                        Mote(p,2,core);
                    }
                    else if (id=="cryo_lock")
                    {
                        Crystal(p,-axis,11,5,color);
                        Glint(p,7,core);
                    }
                    else if (id=="entropy_tag")
                    {
                        Sweep(p,p+axis.Orthogonal()*25,target+axis.Orthogonal()*radius,5,color);
                        Mote(p,3,core);
                    }
                    else
                    {
                        var slash = axis.Rotated(.78f);
                        Sweep(target+slash*22,target+axis*5,target,4,color);
                        Crescent(p,axis,5,10,3,core);
                    }
                }
                break;
        }
    }
}
