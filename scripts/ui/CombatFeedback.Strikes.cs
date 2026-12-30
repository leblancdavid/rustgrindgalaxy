using Godot;

public partial class CombatFeedback
{
    private static Color StrikeTint(int pattern) => pattern switch
    {
        0 => new("ff9939"), 1 => new("80eaff"), 2 => new("b3f353"),
        3 => new("ffda48"), 4 => new("dc99ff"), _ => Hostile
    };

    // The lower edge is the contact line (the lowest blade on Glass Fang).
    // The two timing lights meet at the instant of impact. Project the four
    // corners independently so the markers stay true through the arena zoom.
    private void WarnStrike(Rect2 zone,int pattern,float progress)
    {
        var left = Project(new(zone.Position.X,zone.End.Y),0);
        var right = Project(zone.End,0);
        var topLeft = Project(zone.Position,0);
        var topRight = Project(new(zone.End.X,zone.Position.Y),0);
        var mid = (left+right)*.5f;
        var tint = StrikeTint(pattern);
        var clear = Fade(tint,0);
        bool contrast = _settings.Contrast;
        float intensity = _settings.ReducedFlash ? .26f : .23f+.2f*progress;
        float depth = Mathf.Min(.85f,36/(left.Y-topLeft.Y));
        // A low pool of light, feathered upwards. Only the thin timing
        // marks cross the foreground; the weapon moves behind the rider.
        var foot = Fade(tint,contrast ? .58f : intensity);
        DrawPolygon([left,right,right.Lerp(topRight,depth),left.Lerp(topLeft,depth)],[foot,foot,clear,clear]);
        DrawLine(left,right,Ink,5,true);
        DrawLine(left,right,tint,2,true);
        for (int i=0;i<2;i++)
        {
            var basePoint = i==0 ? left : right;
            var top = i==0 ? topLeft : topRight;
            var inward = basePoint.DirectionTo(mid);
            var up = basePoint.DirectionTo(top);
            var front = basePoint.Lerp(mid,progress);
            DrawLine(basePoint,front,Colors.White,contrast ? 4 : 2.5f,true);
            DrawCircle(front,3.2f,Ink,true,-1,true);
            DrawCircle(front,2.1f,Colors.White,true,-1,true);
            // Taper the side flares to the actual jump clearance. The small
            // upper glints mark the top of the volume on aerial approaches.
            var flare = Fade(tint,intensity+.16f);
            DrawPolygon([basePoint,basePoint+inward*13,top],[flare,clear,clear]);
            var fork = basePoint+up*15;
            Vector2[] mark = [fork,basePoint,basePoint+inward*10+up*6];
            DrawPolyline(mark,Ink,6,true);
            DrawPolyline(mark,tint,3,true);
            DrawLine(top,top+inward*9,Ink,4,true);
            DrawLine(top,top+inward*9,tint,2,true);
            if (!contrast) continue;
            DrawDashedLine(basePoint,top,Ink,4,7);
            DrawDashedLine(basePoint,top,tint,2,7);
        }
    }

    // Draw the attack on the hit plane, behind the courier's face and armor.
    private void DrawStrike(Rect2 zone,int pattern,float t,bool released,float opacity)
    {
        _strokeDepth = 0;
        Vector2 At(float x,float y) => zone.Position+new Vector2(x,y)*zone.Size;
        float extend = released ? 1-Mathf.SmoothStep(.26f,1,t) : .11f+.24f*t*t;
        float a = opacity*(released ? .94f : .72f);
        var tint = Fade(StrikeTint(pattern),a);
        var dark = Fade(Ink,a);
        var hot = Fade(Hot,a);
        switch (pattern)
        {
            case 0: // Twin hydraulic rams, with a striped press shoe.
                float shoe = .18f+.65f*extend;
                for (int i=0;i<2;i++)
                {
                    float x = .19f+.62f*i;
                    Beam(At(x,0),At(x,shoe),dark,14);
                    Beam(At(x,0),At(x,shoe),tint,9);
                    Beam(At(x-.018f,0),At(x-.018f,shoe),hot,2);
                    if (released) Puff(At(x,.92f),19,tint);
                }
                Beam(At(.02f,shoe),At(.98f,shoe),dark,11);
                for (int i=0;i<10;i++)
                    Beam(At(.04f+i*.095f,shoe+.077f),At(.08f+i*.095f,shoe-.077f),tint,4);
                Beam(At(.02f,shoe+.12f),At(.98f,shoe+.12f),hot,1.7f);
                break;
            case 1: // Interlocking quartz teeth shear horizontally.
                for (int i=0;i<8;i++)
                {
                    float side = i%2, y = (i+1)/9f;
                    var root = At(side,y);
                    var tip = At(side+(1-2*side)*extend*(.69f+.11f*(i%3)),y+.046f);
                    Spike(root,tip,13,tint);
                    Spike(root+Vector2.Up*4,tip,3,hot);
                    Glint(tip,5,tint,.45f);
                }
                break;
            case 2: // A bent taproot forks into hooked thorns.
                for (int i=0;i<5;i++)
                {
                    float x = .12f+i*.19f, s = i%2==0 ? 1 : -1;
                    float h = extend*(i%2==0 ? .95f : .75f);
                    var root = At(x,1);
                    var bend = At(x+.105f*s,1-.55f*h);
                    var tip = At(x-.05f*s,1-h);
                    Sweep(root,bend,tip,10,dark,1);
                    Sweep(root,bend,tip,6,tint,.88f);
                    Spike(root.Lerp(bend,.65f),At(x+.1f*s,1-h*.79f),3,tint);
                    Glint(tip,4,hot);
                }
                break;
            case 3: // Focusing mirrors along the edges, then a column of light.
                for (int i=0;i<2;i++)
                {
                    float x = .035f+.93f*i;
                    Sweep(At(x,0),At(.5f,.5f),At(x,1),2.5f,tint,.3f,.3f);
                    for (int j=0;j<4;j++)
                    {
                        float y = j*.24f+.04f+.13f*extend;
                        Spike(At(x,y),At(x+.084f*(1-2*i),y+.05f),4,hot);
                    }
                }
                var top = At(.5f,0);
                var foot = At(.5f,1);
                float width = zone.Size.X*(released ? .47f*extend : .028f+.055f*t);
                Glow(top,foot,Vector2.Right*width,tint);
                Beam(top,foot,hot,1+width*.24f);
                if (released) Stamp(Brush.Flash,foot,new(width,16),tint);
                break;
            default: // Split the void along a fixed fault, with shorter side cracks.
                var last = At(.51f,0);
                for (int j=1;j<=9;j++)
                {
                    float y = j/9f, s = j%2==0 ? 1 : -1;
                    float x = .5f+.18f*Mathf.Sin(j*4.2f);
                    var next = At(x,y);
                    Beam(last,next,tint,4+extend*13);
                    Beam(last,next,dark,2+extend*11);
                    Spike(last,At(x+s*.28f*extend,y-.05f),2+extend*3,tint);
                    if (j%3==0) Glint(last,4+extend*6,hot,.7f);
                    last = next;
                }
                break;
        }
        _strokeDepth = FrontDepth;
    }
}
