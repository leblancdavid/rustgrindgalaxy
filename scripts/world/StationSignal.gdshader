shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, fog_disabled;

uniform int bay;
uniform vec3 tint : source_color;
uniform float arrival = 1.;
uniform float power;
uniform float clock;
uniform float plinth;
uniform vec2 course;
varying vec2 point;
varying flat float pad;

void vertex() {
    // A horizontal plate on the floor and a vertical pane over the mechanism.
    pad = NORMAL.y;
    point = pad > .5 ? VERTEX.xz : VERTEX.xy;
}

float stroke(float d, float width) {
    return 1. - smoothstep(width, width+.65, abs(d));
}

float sparks(vec2 p, float spread) {
    float light = 0.;
    for (int i=0; i<10; i++) {
        float k = float(i);
        float age = fract(clock*(1.4+.33*sin(k*1.6))+k*.37);
        vec2 v = vec2(spread*sin(k*13.7),31.+14.*cos(k*4.)-age*37.);
        vec2 delta = p-v*age;
        v.y -= age*37.;
        delta -= v*clamp(dot(delta,v)/max(1.,dot(v,v)),-.065,0.);
        light += (1.-age)*stroke(length(delta),.32);
    }
    return light;
}

void fragment() {
    vec2 p = point;
    if (pad < .5) {
        // Follow the view ray from the effects pane at z=24 to the working
        // face. This keeps the welds and pour seated as Ren rides past.
        vec3 eye = mat3(INV_VIEW_MATRIX)*VIEW;
        float face = bay == 2 ? -12. : bay == 4 ? 3. : 7.;
        p -= vec2(plinth,5.)+(24.-face)*eye.xy/eye.z;
    }
    vec2 a = abs(p);
    float pulse = 1.-smoothstep(.42,1.,arrival);
    float light = 0.;
    vec3 color = tint;
    if (bay == -1) {
        float ahead = (point.x-course.x)*sign(course.y-course.x);
        float remaining = abs(course.y-course.x)-ahead;
        float lane = ahead+a.y*.74;
        float chase = fract(lane/98.-clock*1.8);
        light = (.47+1.5*chase)*step(fract(lane/24.),.36)*smoothstep(13.,31.,ahead)*smoothstep(0.,32.,remaining);
    } else if (pad > .5) {
        float r = length(p*vec2(.58,1.));
        light = .09*(1.-smoothstep(8.,38.,r));
        light += stroke(r-30.,1.05)*(.33+.36*step(9.,a.x));
        light += stroke(r-25.,.55)*step(20.,a.x)*.6;
        light += .5*stroke(r-33.,.72)*step(.44,fract(a.x/6.))*step(10.,a.x)*step(a.x,42.);
        light += 1.5*pulse*stroke(r-37.*arrival,2.);
        // Inward arrows on the deck either side of the board.
        if (a.y<20. && a.x>51.) {
            float lane = a.x-a.y*.54-56.;
            float wave = fract(.1*lane+clock);
            light += step(0.,lane)*step(lane,30.)*step(fract(lane*.1),.46)*(.6+.85*wave);
        }
    } else if (abs(point.x)<18. && arrival<1.) {
        // Lift a scan line and a handful of motes from the pad, behind the rider.
        float y = point.y+37.;
        float scan = 82.*arrival-y;
        light = .65*stroke(scan,.65)+.35*exp(-.13*abs(scan));
        float i = floor(point.x*.34);
        float rise = 70.*arrival*(.6+.38*sin(i*7.5));
        light += 1.7*stroke(y-rise,1.)*stroke(point.x-(i+.5)/.34,.26)*step(.3,cos(i*4.));
        light *= (1.-smoothstep(.57,1.,arrival))*(1.-smoothstep(10.,18.,abs(point.x)));
    } else if (a.x>41. || a.y>30.) {
        discard;
    } else if (bay == 0) {
        vec2 hit = p+vec2(0.,5.7);
        float stream = hit.x+.31*sin(hit.y*1.4+clock*8.);
        float pour = (1.-smoothstep(10.,12.5,hit.y))*smoothstep(-1.,1.,hit.y);
        float width = 1.25+.44*cos(hit.y*1.08+clock*7.)+.055*hit.y;
        float pool = length(hit*vec2(.2,1.));
        light = pour*(stroke(stream,width)+.9*stroke(stream,.44));
        light += .62*exp(-.38*pool)+1.6*sparks(hit,18.);
        float wave = fract(clock*1.3);
        light += .72*stroke(pool-3.5*wave,.22)*(1.-wave);
        color = mix(tint,vec3(.82,1.,.53),pour*stroke(stream,.46));
    } else if (bay == 1) {
        vec2 joint = vec2(a.x,p.y)-vec2(13.,9.);
        float weld = exp(-.47*length(joint));
        light = 2.35*weld+2.35*sparks(joint,15.);
        color = mix(tint,vec3(1.,.92,.63),weld);
    } else if (bay == 2) {
        float r = length(p);
        float turn = atan(p.y,p.x)/6.28318;
        float sweep = fract(turn-clock*.27);
        light = .2*(1.-smoothstep(19.,22.,r))*pow(sweep,4.);
        light += stroke(r-21.8,.35)*(.42+.55*step(.95,sweep));
        light += stroke(r-19.,.68)*step(.68,fract(turn*32.))*.47;
        light += stroke(r-22.*arrival,.56)*pulse;
        for (int i=0; i<3; i++) {
            float angle = clock*.48+float(i)*2.095;
            vec2 star = p-21.8*vec2(cos(angle),sin(angle));
            light += 1.6*stroke(length(star),.9)+.54*stroke(abs(star.x)+abs(star.y),1.6);
        }
        light += .36*(1.-smoothstep(0.,13.+p.y*.4,a.x))*smoothstep(-19.,-15.,p.y)
                *(1.-smoothstep(-16.,6.,p.y));
    } else if (bay == 3) {
        float ripple = sin(p.x*1.7+clock*6.)+cos(p.x*.73+clock*5.);
        float arc = ripple*smoothstep(7.,12.,a.x)*(1.-smoothstep(14.,18.,a.x));
        float contact = smoothstep(6.,10.,a.x)*(1.-smoothstep(17.,20.,a.x));
        light = (stroke(p.y+arc,.37)+.4*stroke(a.y+arc*.6-7.,.19))*contact;
        light += .44*exp(-.27*length(a-vec2(13.,0.)));
    } else {
        float lane = (p.y+22.)*.19;
        float chase = fract(floor(lane)*.16-clock*.82);
        light = stroke(a.x-30.,3.)*step(fract(lane),.51)*step(a.y,18.5)*(.21+1.8*chase);
        light += stroke(p.y+21.,.7)*step(a.x,23.);
    }
    ALBEDO = color;
    ALPHA = max(0.,light)*power;
}
