shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, fog_disabled, cull_disabled;

uniform float age;
uniform bool dim;
instance uniform bool ground = false;
varying vec2 local;

void vertex() {
    local = ground ? VERTEX.xz : VERTEX.xy;
}

float line(float distance_px, float width) {
    float aa = clamp(fwidth(distance_px)*.6,.18,1.2);
    return 1.-smoothstep(width-aa,width+aa,abs(distance_px));
}

// A descending packet has a bright leading edge and a longer, fading tail.
float streak(vec2 p) {
    float lane = floor(p.x);
    float seed = fract((lane+.37)*(lane+7.23)*.173);
    float h = fract(p.y + seed*5.3 + age*(1.25 + seed*1.1));
    float stripe = 1.-smoothstep(.045,.18,abs(fract(p.x)-.5));
    return stripe*smoothstep(0.,.012,h)*(1.-smoothstep(.012,.09+.15*seed,h));
}

void fragment() {
    float impact = smoothstep(.13,.35,age)*(1.-smoothstep(.38,.8,age));
    vec3 blue = vec3(.018,.38,1.);
    vec3 ice = vec3(.42,1.34,1.65);
    if (ground) {
        // A wider footprint than the column, inside the two lips of the deck.
        vec2 p = local*vec2(1.,3.);
        float radius = length(p);
        float angle = atan(p.y,p.x);
        float ripple = smoothstep(.22,.99,age);
        float sweep = line(radius-32.-27.*ripple,1.6)*(1.-ripple);
        float band = line(radius-33.,2.15);
        float dash = line(radius-42.,1.9)*smoothstep(-.42,.06,cos(angle*12.+age*3.));
        float glow = 1.-smoothstep(9.,53.,radius);
        ALBEDO = mix(blue,ice,clamp(band+dash*.76+sweep+glow*.39,0.,1.));
        ALPHA = clamp(glow*.53+band+dash*.79+sweep,0.,1.)*(.52+.48*impact)
            *(1.-smoothstep(.69,1.35,age));
    } else {
        float y = local.y;
        // Converge toward an unseen source. Keep the center translucent so
        // the sky and the far terrain stay visible between the shafts.
        float close = smoothstep(.55,1.07,age);
        float spread = (1.-.5*smoothstep(0.,390.,y))*(1.-.82*close);
        float x = local.x/spread;
        float d = abs(x);
        float shaft = 1.-smoothstep(19.,33.,d);
        float edge = line(d-27.,.72)+.56*line(d-30.6,.32);
        float mist = exp(-.07*abs(d-23.))+.54*exp(-.043*d);
        float core = exp(-.18*d);
        float rays = streak(vec2(x*.17,y/142.))+.52*streak(vec2(x*.29+.52,y/78.));
        rays *= 1.-smoothstep(27.,46.,d);
        float wave = y+age*276.-5.7*sqrt(max(0.,1.-x*x/729.));
        float arc = line(mod(wave,74.)-37.,.67)*shaft;
        float front = max(0.,258.-age*790.);
        float pulse = dim ? 0. : exp(-abs(y-front)*.043)*(1.-smoothstep(.33,.65,age));
        float light = core*.58+edge+arc*.82+rays+pulse*.56+impact*exp(-.045*y);
        ALBEDO = mix(blue,vec3(.035,.88,1.34),clamp(shaft+mist*.4,0.,1.));
        ALBEDO = mix(ALBEDO,ice,clamp(light,0.,1.));
        float density = .15*shaft+.22*mist+.4*core+.65*edge+.66*arc+rays;
        density += shaft*pulse*.46;
        ALPHA = min(.94,density)*(1.-smoothstep(57.,77.,d))*(1.-close);
    }
    // Soften the cut at the orbital end, in both directions.
    ALPHA *= smoothstep(0.,.08,age);
    if (dim) ALPHA *= .42;
}
