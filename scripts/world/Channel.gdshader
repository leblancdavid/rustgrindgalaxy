shader_type spatial;
render_mode cull_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

// UV follows the sheet in pixels and folds over its near edge. UV2 holds
// distance from the far shore and depth below the riding surface.
uniform int surface; // FlowSurface: water, lava, ice, snow
uniform float clock;
uniform float pool_x;
uniform bool plunge;

// Distance to the boundary between adjacent ice plates or cooling crusts.
float fracture(vec2 p) {
    vec2 cell = floor(p);
    vec2 nearest = vec2(9.);
    for (int y=-1; y<=1; y++) {
        for (int x=-1; x<=1; x++) {
            vec2 offset = vec2(float(x),float(y));
            vec2 seed = cell+offset;
            vec2 d = offset+.15+.7*vec2(hash(seed),hash(seed+31.))-fract(p);
            float r = dot(d,d);
            nearest = vec2(min(nearest.x,r), min(nearest.y,max(nearest.x,r)));
        }
    }
    return sqrt(nearest.y)-sqrt(nearest.x);
}

void fragment() {
    float pool = plunge ? 1. : smoothstep(pool_x-80.,pool_x+94.,UV.x);
    float depth = UV2.y;
    float edge = min(UV2.x,abs(UV.y-25.));
    float top = 1.-smoothstep(0.,4.,depth);
    float t = clock*(surface==1 ? .53 : 1.);
    vec2 p = UV;
    p.y += 3.*sin(.042*p.x)+1.4*sin(.12*p.x);
    // Blend two independent flows so the spray slows to ripples without
    // stretching the texture every time the rider revisits this stretch.
    vec2 run = p-vec2(t*208.,0.);
    vec2 lake = p-vec2(t*15.,t*4.);
    float turbulence = mix(noise_at(run/vec2(31.,6.)),noise_at(lake/vec2(28.,16.)),pool);
    float fleck = mix(noise_at(run/vec2(10.,2.6)),noise_at(lake/vec2(12.,5.)),pool);
    float shore = 1.-smoothstep(0.,2.+6.*turbulence,edge);
    float rim = 1.-smoothstep(0.,1.7,edge);
    float radius = length((UV-vec2(pool_x+46.,-30.))*vec2(1.,1.36));
    float splash = 1.-smoothstep(26.,102.,radius+21.*(fleck-.5));
    float ripple = smoothstep(.74,.99,sin(radius*.32-t*5.+turbulence*4.+fleck*.8))
        *(1.-smoothstep(46.,200.,radius))*pool*top;
    vec3 paint;
    if (surface==3) {
        // Wind-packed ripples on top, exposed blue layers along the bank.
        float fold = noise_at(UV/vec2(68.,21.));
        float line = p.y*.24+fold*4.+.3*turbulence;
        float drift = .53*fold+.29*turbulence+.18*fleck;
        float ridge = smoothstep(.18,.97,sin(line))*smoothstep(.24,.77,drift);
        paint = mix(vec3(.28,.45,.68),vec3(.93,.98,1.),.48*top+.5*drift+.19*ridge);
        paint += .075*noise_at(p*.85)+.12*rim;
    } else if (surface==2) {
        float vein = fracture(p/vec2(83.,53.)+.075*turbulence);
        float shine = smoothstep(.74,.92,sin(UV.x*.054+UV.y*.066+turbulence*.26));
        paint = mix(vec3(.058,.31,.61),vec3(.44,.87,.99),.5*top+.28*turbulence+.22*shine);
        paint += vec3(.18,.24,.28)*shine*top;
        float crack = 1.-smoothstep(.002,.038,vein);
        paint = mix(paint,vec3(.89,1.,1.),max(shore,crack*(.55+.45*fleck)));
    } else if (surface==1) {
        // Slow eddies pull the crust apart. Fine cracks cool between the
        // wider seams so the hot part stays clear around the board.
        vec2 drift = vec2(noise_at(lake*.019),noise_at(lake*.032+21.));
        float crust = fracture(lake/vec2(52.,42.)+.67*drift+.22*turbulence+.065*fleck);
        float melt = 1.-smoothstep(.015,.14+.37*turbulence,crust);
        float heat = mix(.49*turbulence+.51*fleck,.68*melt+.21*turbulence+.26*fleck,pool);
        heat = clamp(heat+.26*splash+.18*shore+.14*ripple,0.,1.);
        paint = mix(vec3(.08,.008,.013),vec3(1.12,.06,.004),smoothstep(.18,.61,heat));
        paint = mix(paint,vec3(1.55,.61,.061),smoothstep(.6,1.,heat));
    } else {
        float crests = noise_at(run/vec2(44.,12.)+fleck*.38);
        float foam = smoothstep(.56,.87,.57*turbulence+.43*fleck+.29*shore+.34*splash
            +(.45*crests-.13)*(1.-pool));
        vec3 deep = mix(vec3(.009,.12,.26),vec3(.007,.25,.38),top);
        paint = mix(deep,vec3(.055,.63,.77),turbulence);
        paint = mix(paint,vec3(.73,1.,1.),min(1.,foam+.4*ripple+.64*rim));
    }
    paint *= 1.-.74*smoothstep(2.,19.+11.*pool,depth);
    ALBEDO = paint*.41;
    EMISSION = paint*(surface==1 ? .96 : .62);
    ROUGHNESS = surface==3 ? .94 : .42;
}
