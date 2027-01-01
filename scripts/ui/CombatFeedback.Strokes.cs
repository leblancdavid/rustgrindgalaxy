using Godot;

public partial class CombatFeedback
{
    // Keep one surface per batch. The shared UVs follow the curve through every
    // bend, so filaments and fractures don't restart at segment boundaries.
    private enum Brush
    {
        Plain, Ribbon, Fire, Crystal, Wave, Shield, Bubble, Flash, Halo, Spark, Foam,
        Tracer, Vortex, Optical, Discharge, Tractor, Groove
    }

    private bool Crossed(float when) => _previousTime<=when && when<_time && !_settings.ReducedMotion;

    private void Filament(Vector2 tail,Vector2 head,float width,Color tint)
    {
        var axis = tail.DirectionTo(head);
        if (axis == default || width<=.03f) return;
        var half = axis.Orthogonal()*(width*4.5f);
        Paint(tail,head+axis*width,half*.4f,half,tint,tint,Brush.Spark);
    }

    private void Vertex(Vector3 p,float u,float v)
    {
        _effects.SurfaceSetUV(new(u,v));
        _effects.SurfaceAddVertex(p);
    }

    private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d, Color from,Color to,
        float u0,float u1,Vector2 data)
    {
        if (!_building) BeginSurface();
        _effects.SurfaceSetUV2(data);
        _effects.SurfaceSetColor(from);
        Vertex(a,u0,-1);
        Vertex(b,u0,1);
        _effects.SurfaceSetColor(to);
        Vertex(c,u1,1);
        Vertex(c,u1,1);
        Vertex(d,u1,-1);
        _effects.SurfaceSetColor(from);
        Vertex(a,u0,-1);
        _effects.SurfaceSetUV2(Vector2.Zero);
    }

    private void Paint(Vector2 a,Vector2 b,Vector2 halfA,Vector2 halfB,Color from,Color to,
        Brush brush,float u0 = 0,float u1 = 1,float offset = 0) =>
        Quad(Point(a-halfA),Point(a+halfA),Point(b+halfB),Point(b-halfB),from,to,u0,u1,new((float)brush,offset));

    private void Stamp(Brush brush,Vector2 center,Vector2 radius,Color tint,float angle = 0,float offset = 0)
    {
        var axis = Vector2.FromAngle(angle);
        var half = -axis.Orthogonal()*radius.Y;
        Paint(center-axis*radius.X,center+axis*radius.X,half,half,tint,tint,brush,offset:offset);
    }

    // Quadratic brush stroke with a raised, tapered center and feathered edges.
    // The same cross section is shared by both segments at a bend.
    private void Sweep(Vector2 a, Vector2 control, Vector2 b, float width, Color color,
        float root = .1f, float tip = 0, int steps = 10, Brush brush = Brush.Ribbon, float trace = -1)
    {
        var last = a;
        var half = a.DirectionTo(control).Orthogonal()*(width*root);
        for (int i=1;i<=steps;i++)
        {
            float u = (float)i/steps;
            var left = a.Lerp(control,u);
            var right = control.Lerp(b,u);
            var p = left.Lerp(right,u);
            float span = Mathf.Lerp(root,tip,u)+(.92f-.4f*(root+tip))*4*u*(1-u);
            var next = left.DirectionTo(right).Orthogonal()*(width*span);
            Paint(last,p,half,next,color,color,brush,(i-1f)/steps,u);
            last = p;
            half = next;
        }
        if (trace>0 && trace<1 && !_settings.ReducedMotion)
        {
            var bend = (control-a.Lerp(b,.5f))*.5f;
            TraceLight(Bow(a,b,bend,Mathf.Max(0,trace-.19f)),Bow(a,b,bend,trace),trace,color);
        }
    }

    // Keep the base on the rim and carry the tip away from the rider. A small
    // secondary lick curls off the hot side at a different rate.
    private void RingFlame(Vector2 p,Vector2 axis,float size,Color tint,int index)
    {
        float phase = index*2.4f+(_settings.ReducedFlash || _settings.ReducedMotion ? 0 : _time*12);
        var tangent = axis.Orthogonal()*size;
        var radial = axis*size;
        var foot = p-radial*6-tangent*10;
        var middle = p+radial*(17+3*Mathf.Sin(phase));
        var tip = p+tangent*(15+4*Mathf.Sin(phase+.7f))+Vector2.Up*7*size;
        Sweep(foot,middle,tip,7*size,tint,0,0,9,Brush.Fire);
        Sweep(foot,p+radial*9,p+tangent*8,2.3f*size,Fade(Hot,tint.A),0,0,6);
        Sweep(p+radial*4,middle+tangent*8,tip+radial*(6+4*Mathf.Cos(phase)),3.6f*size,tint,0,0,7,Brush.Fire);
        if (tint.A>.31f && EmitAt(3.6f,index*.618f))
        {
            var drift = axis.Rotated(-.65f);
            Shed(tip,drift,Gold,1,126);
            if (index%2==0) Smoke(tip,drift*59,Fade(Soot,.61f*tint.A),14*size,.51f,36,true);
        }
    }

    private void Crescent(Vector2 center, Vector2 axis, float radius, float span, float width, Color color)
    {
        var side = axis.Orthogonal()*span;
        var mid = center+axis*radius;
        Sweep(mid-side-axis*span*.49f,mid+axis*span*.49f,mid+side-axis*span*.49f,width,color,0);
    }

    private void Glint(Vector2 center, float radius, Color color, float angle = 0)
    {
        var axis = Vector2.FromAngle(angle);
        for (int i=0;i<4;i++)
        {
            Spike(center,center+axis*(i%2==0 ? radius : radius*.72f),radius*.19f,color);
            axis = axis.Orthogonal();
        }
        Mote(center,radius*.2f,Fade(Hot,color.A));
    }

    private void Puff(Vector2 center, float radius, Color color)
    {
        // Retain the actual emitter vertex for each glow. The shader rounds
        // the edges, even for a large halo viewed up close.
        if (!_building) BeginSurface();
        _effects.SurfaceSetUV2(new((float)Brush.Halo,0));
        _effects.SurfaceSetColor(color);
        var last = new Vector2(-1,-1);
        for (int i=0;i<4;i++)
        {
            var next = last.Orthogonal();
            Vertex(Point(center+last*radius),.5f+.5f*last.X,last.Y);
            Vertex(Point(center+next*radius),.5f+.5f*next.X,next.Y);
            Vertex(Point(center),.5f,0);
            last = next;
        }
        _effects.SurfaceSetUV2(Vector2.Zero);
    }

    private static Vector2 Bow(Vector2 a, Vector2 b, Vector2 bend, float u) =>
        a.Lerp(b,u)+bend*(4*u*(1-u));

    private void TraceLight(Vector2 tail, Vector2 head, float t, Color color, float size = 1)
    {
        float fade = color.A*Mathf.Sin(t*Mathf.Pi);
        Filament(tail,head,1.28f*size,Fade(color,fade));
        Glint(head,4.5f*size,Fade(Hot,fade),tail.AngleToPoint(head));
    }

    // The tail follows the glove. Its displacement falls to zero at the
    // projectile, which keeps the trajectory it had at release.
    private static Vector2 WakePoint(Vector2 a, Vector2 b, Vector2 bend, float u, float travel, Vector2 drift)
    {
        var p = Bow(a,b,bend,u);
        return drift==Vector2.Zero ? p : p+drift*(1-Mathf.SmoothStep(0,Mathf.Max(.01f,travel),u));
    }

    // Trace the whole path at release. The crest shows the predicted flight
    // for a mortar shell and follows the hit for instant attacks.
    private void Stream(Vector2 a, Vector2 b, Vector2 bend, float width, Color color, float t,
        float turns = 0, Vector2 drift = default, float glint = 0)
    {
        var normal = a.DirectionTo(b).Orthogonal();
        float phase = _settings.ReducedMotion || _settings.ReducedFlash ? 0 : _time*13;
        var last = a+drift;
        var half = normal*(width*.52f);
        var previous = color;
        int steps = Mathf.Clamp((int)(a.DistanceTo(b)*.135f),turns==0 ? 12 : 24,44);
        int highlight = glint>0 && t is >0 and <1 && !_settings.ReducedMotion ? 1+(int)(steps*t) : -1;
        for (int i=1;i<=steps;i++)
        {
            float u = (float)i/steps;
            float envelope = 4*u*(1-u);
            float wave = Mathf.Sin(u*turns*Mathf.Tau-phase);
            var p = WakePoint(a,b,bend,u,t,drift)+normal*(turns==0 ? 0 : wave*envelope*width*1.3f);
            float crest = 1-Mathf.SmoothStep(.01f,.21f,Mathf.Abs(t-u));
            var next = last.DirectionTo(p).Orthogonal()*(width*(.19f+.55f*envelope+.87f*crest));
            var tint = Fade(color.Lerp(Hot,crest*.8f),color.A*(.34f+.52f*crest+.14f*envelope));
            Paint(last,p,half*1.35f,next*1.35f,previous,tint,Brush.Ribbon,(i-1f)/steps,u,turns);
            Strip(last,p,half*.29f,next*.29f,Fade(Hot,previous.A),Fade(Hot,tint.A));
            if (i==highlight)
            {
                var head = last.Lerp(p,t*steps-(i-1));
                TraceLight(head-last.DirectionTo(p)*(10*glint),head,t,color,glint);
            }
            last = p;
            half = next;
            previous = tint;
        }
    }

    private void DrawCausticWake()
    {
        var green = Tint(MineralType.Verdant);
        float time = _settings.ReducedMotion || _settings.ReducedFlash ? 0 : _time;
        foreach (var drop in _player.AcidDrops)
        {
            if (drop.Delay > 0) continue;
            float alpha = _settings.ReducedFlash ? .54f : .9f;
            float scale = Mathf.Sqrt(drop.Reach);
            if (!drop.Landed)
            {
                var center = Plane(MissionView3D.Point(drop.Point));
                if (!_settings.ReducedMotion)
                {
                    var tail = center + Vector2.Up * Mathf.Min(34, drop.Speed * drop.Age);
                    Sweep(tail, tail.Lerp(center,.5f), center, 4*scale, Fade(green,.7f*alpha), 0, 1);
                }
                Stamp(Brush.Bubble,center,new Vector2(6,9)*scale,Fade(green,alpha));
                Mote(center+Vector2.Down*2,2.5f*scale,Fade(Hot,alpha));
                continue;
            }

            alpha *= 1 - Mathf.SmoothStep(drop.Lifetime-.35f,drop.Lifetime,drop.Age);
            var a = Plane(MissionView3D.Point(drop.Point+drop.Surface[0]));
            if (!_settings.ReducedMotion && drop.Surface.Count>1 && drop.Age<.3f)
            {
                var center = Plane(MissionView3D.Point(drop.Point));
                var tangent = drop.Surface[0].DirectionTo(drop.Surface[^1]);
                var up = tangent.Orthogonal();
                if (drop.Age<.17f && EmitAt(6))
                    Smoke(center,up*58,Fade(green,.42f*alpha),13*scale,.49f,23);
                float splash = drop.Age/.3f;
                for (int i=0;i<4;i++)
                {
                    float along = (i%2==0 ? 1 : -1)*(11+i*3);
                    var p = center+tangent*along*splash+up*((47+12*(i%3))*splash*(1-splash));
                    Stamp(Brush.Bubble,p,Vector2.One*(2.7f*scale),Fade(green,alpha*(1-splash*splash)));
                }
            }
            for (int i = 1; i < drop.Surface.Count; i++)
            {
                var b = Plane(MissionView3D.Point(drop.Point+drop.Surface[i]));
                var normal = a.DirectionTo(b).Orthogonal();
                float phase = time*5 + a.X*.37f;
                var froth = a.Lerp(b,.5f) + normal * (1.7f + Mathf.Sin(phase));
                var half = normal * (4*scale);
                Paint(a,b,half,half,Fade(green,alpha*.76f),Fade(green,alpha*.76f),Brush.Ribbon);
                Stamp(Brush.Bubble,froth,new Vector2(6,3)*scale,Fade(green,.8f*alpha));
                if (i % 2 == 0)
                {
                    float rise = Mathf.PosMod(phase*.25f,1);
                    Stamp(Brush.Bubble,froth+Vector2.Up*(2+rise*9),Vector2.One*2.3f*scale,Fade(Hot,alpha*(1-rise)));
                }
                a = b;
            }
        }
    }

    private void Lob(Cast cast, float r, float size, float t, Color color)
    {
        string id = cast.Cue.Id;
        var a = cast.Launch;
        var b = cast.End;
        var drift = cast.Mouth-a;
        bool fire = id == "cinder_mortar", spore = id == "spore_bloom";
        var bend = Vector2.Up*Mathf.Min(fire ? 66 : spore ? 31 : 20,8+a.DistanceTo(b)*.32f);
        float age = _time - cast.Born;
        bool landed = fire && age >= SubmoduleCatalog.MortarFlight;
        float travel = landed ? 1 : _settings.ReducedMotion ? .78f :
            fire ? age/SubmoduleCatalog.MortarFlight : 1-Mathf.Pow(1-t,5);
        var ball = cast.Crest = Bow(a,b,bend,travel);
        var core = Fade(Hot,color.A);
        if (landed)
        {
            // Let the arc burn out at touchdown. Only the explosion and its
            // detached embers remain at the predicted point, even on a miss.
            float elapsed = age-SubmoduleCatalog.MortarFlight;
            if (Crossed(cast.Born+SubmoduleCatalog.MortarFlight))
            {
                for (int i=-1;i<=1;i++)
                {
                    if (i!=0) Shed(b,new Vector2(i,-.48f).Normalized(),Gold,4,218);
                    Smoke(b,new Vector2(105*i,-72),Fade(Soot,.78f*color.A),22*size,.65f,38,true);
                }
            }
            if (elapsed<.095f)
                Stream(a,b,bend,2.4f*size,Fade(color,color.A*(1-elapsed/.095f)),1,drift:drift);
            Erupt(b,r,_settings.ReducedMotion ? .5f : elapsed/(cast.Cue.Lifetime-SubmoduleCatalog.MortarFlight),color,false);
            return;
        }
        Stream(a,b,bend,(fire ? 2.4f : spore ? 1.9f : 2.7f)*size,color,travel,spore ? 1.6f : 0,drift);
        Puff(ball,14*size,color);
        if (fire)
        {
            // The molten wake turns over the apex with the shell. Pull the
            // cooler edges up into the smoke as they peel away from the core.
            var tangent = (b-a+bend*(4-8*travel)).Normalized();
            var tail = WakePoint(a,b,bend,Mathf.Max(0,travel-.26f),travel,drift);
            var control = ball-tangent*(.54f*ball.DistanceTo(tail));
            Sweep(ball,control,tail,8*size,color,.89f,0,8,Brush.Fire);
            for (int s=-1;s<=1;s+=2)
            {
                var curl = tangent.Orthogonal()*(s*size*(7+3*Mathf.Sin(13*t+s)));
                Sweep(ball,control+curl,tail.Lerp(ball,.26f)+curl+Vector2.Up*8,4*size,color,.68f,0,6,Brush.Fire);
            }
            Stamp(Brush.Flash,ball,new Vector2(14,10)*size,color,tangent.Angle());
            Mote(ball,3.6f*size,core);
            if (Crossed(cast.Born))
                Shed(a,(b-a+bend*4).Normalized(),Gold,5,177);
            if (EmitAt(40)) Smoke(ball,Vector2.Up*31,Fade(Soot,color.A*.8f),16*size,.5f,32,true);
            return;
        }
        Stamp(Brush.Bubble,ball,Vector2.One*((8-3*travel)*size),color);
        Puff(ball+Vector2.Up*2,4*size,core);
        if (travel<.94f && EmitAt(18))
            Smoke(ball,Vector2.Up*33,Fade(color,.39f*color.A),11*size,.46f,spore ? 32 : 12);
        for (int i=0;i<6;i++)
        {
            float u = Mathf.Max(0,travel-.055f*(i+1));
            var p = WakePoint(a,b,bend,u,travel,drift)+Vector2.FromAngle(i*2.4f+t*4)*(i+2);
            if (spore)
            {
                var petal = Vector2.FromAngle(t*4+i*Mathf.Tau/6);
                Sweep(ball,ball+petal.Rotated(.83f)*17,ball+petal*16,4*size,color);
                Glint(p+petal*9,4,core);
                continue;
            }
            Stamp(Brush.Bubble,p,Vector2.One*((4-i*.42f)*size),color);
        }
        for (int i=0;i<7;i++)
        {
            var axis = Vector2.FromAngle(i*2.4f);
            var splash = b+axis*(6+t*(23+i))+(spore ? Vector2.Up*14*t : Vector2.Down*26*t*t);
            if (spore) Sweep(b,b+axis.Rotated(.84f)*19,splash,3*size,color);
            else Spike(splash,splash-axis*11*(1-t),2.6f*size,color);
            Stamp(Brush.Bubble,splash,Vector2.One*((i%3+2.1f)*size),color);
        }
    }
}
