shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled;

uniform sampler2D flow_map : repeat_enable, filter_linear_mipmap;
uniform float clock;
uniform bool dim;

// UV.x follows the stroke, UV.y runs from -1 to +1 across it.
// UV2.x selects CombatFeedback.Brush. UV2.y offsets the pattern per stroke.
float line(float x, float width) {
    float aa = max(fwidth(x), .008);
    return 1. - smoothstep(width, width + aa, abs(x));
}

void fragment() {
    int brush = int(round(UV2.x));
    float seed = UV2.y;
    float edge = abs(UV.y);
    float a = COLOR.a;
    vec3 ink = mix(COLOR.rgb, COLOR.rgb*COLOR.rgb, .63);
    vec3 glint = vec3(0.);
    if (brush == 1) {
        // A bright thread within a brush stroke, with longitudinal striations.
        vec2 uv = vec2(UV.x-.47*clock, UV.y*.17+seed);
        vec2 grain = texture(flow_map, uv).rg;
        float streak = UV.y + (grain.r-.45)*.52;
        float silk = smoothstep(.53,.78,grain.g);
        float core = 1.-smoothstep(.03,.42,abs(streak));
        a *= (1.-smoothstep(.38+.24*grain.g,1.,edge))*(.51+.42*core+.3*silk);
        ink *= .7+.54*grain.r+.34*core;
        glint = ink*(.42*silk+.18*core);
    } else if (brush == 2) {
        // Broken hot pockets roll along the jet. Keep the root continuous.
        vec2 uv = vec2(UV.x-.88*clock, UV.y*.21+seed);
        vec2 curl = texture(flow_map, uv).rg;
        float tuft = texture(flow_map, uv*vec2(1.7,1.2)+vec2(clock*.25,curl.r*.19)).r;
        float d = edge + (.48-curl.g)*.86 + (.42-tuft)*.74;
        float heat = 1.-smoothstep(.06,.87,d);
        vec3 rim = vec3(.99,.046,.005);
        ink = mix(rim, ink, .11+.89*heat);
        float gold = smoothstep(.42,.72,curl.r)*heat;
        glint = vec3(1.,.48,.055)*(.22*heat+.74*gold);
        a *= (1.-smoothstep(.41,1.,d))*(1.-smoothstep(.78,1.,edge));
    } else if (brush == 3) {
        // A rotating prism: two facets separated by a sharp spine.
        float cut = texture(flow_map, UV*vec2(.65,.21)+seed).b;
        float seam = smoothstep(.56,.82,cut);
        float ridge = line(UV.y,.043);
        ink *= mix(vec3(.28,.58,.91),vec3(.72,1.18,1.24),step(UV.y,0.))*(.78+.61*cut);
        glint = vec3(.67,1.,1.15)*(.61*seam+.81*ridge+.4*line(edge-1.,.047));
    } else if (brush == 4) {
        // The outside edge marks the radius; plumes tear inward from it.
        vec3 flow = texture(flow_map, vec2(UV.x, UV.y*.28+.43*clock)).rgb;
        float grain = mix(flow.r,flow.g,.55);
        if (ink.b>ink.r) grain = mix(grain,flow.b,.6);
        float depth = .5*UV.y+.5;
        float wake = depth + (grain-.45)*.67;
        a *= smoothstep(.09,.9,wake)*smoothstep(0.,.35,depth);
        glint = ink*(.43*line(wake-.78,.025)+.91*smoothstep(.84,1.,depth));
    } else if (brush == 5) {
        // Recessed shield cells under the segmented outer armor.
        vec2 p = vec2(2.*UV.x-1.,UV.y);
        float r = length(p);
        vec2 q = p*(4.7+1.3*r*r);
        vec2 span = vec2(1.,1.73205);
        vec2 f = abs(mod(q,span)-.5*span);
        vec2 g = abs(mod(q+.5*span,span)-.5*span);
        vec2 h = dot(f,f)<dot(g,g) ? f : g;
        float honeycomb = line(max(h.x,dot(h,vec2(.5,.866025)))-.5,.027);
        float scan = pow(.5+.5*cos(p.y*7.+clock*4.),6.);
        float field = smoothstep(.4,.91,r)*(1.-smoothstep(.93,1.,r));
        a *= field*(.1+.3*scan+(.31+.51*scan)*honeycomb);
        glint = ink*(.3+.75*scan)*honeycomb;
    } else if (brush == 6) {
        vec2 p = vec2(2.*UV.x-1.,UV.y);
        float r = length(p);
        float bead = 1.-smoothstep(.08,.32,length(p+vec2(.29,.36)));
        ink *= .49+.37*p.y+.54*r;
        glint = vec3(.92,1.,.81)*bead + ink*line(r-.81,.045)*.65;
        a *= (.28+.66*r+bead)*(1.-smoothstep(.84,1.,r));
    } else if (brush == 7) {
        // Radial flash with a few sharply pointed rays along the contact normal.
        vec2 p = vec2(2.*UV.x-1.,UV.y);
        float r = length(p);
        float angle = atan(p.y,p.x+.00001);
        float lobe = pow(abs(cos(angle*3.+.44*sin(angle*5.+seed))),10.);
        float cross_ray = pow(abs(cos(angle*2.)),21.);
        float d = r*(1.47-.62*lobe-.62*cross_ray);
        float hot = 1.-smoothstep(.08,.49,d);
        ink *= .88+hot;
        glint = vec3(1.45,1.32,1.)*hot;
        a *= (1.-smoothstep(.12,.83,d))*(1.-smoothstep(.72,1.,r));
    } else if (brush == 8) {
        float r = length(vec2(2.*UV.x-1.,UV.y));
        a *= (1.-smoothstep(0.,1.,r))*(1.-.61*r);
    } else if (brush == 9) {
        // A cooling filament and its penumbra share one tapered footprint.
        // Preserve subpixel cores when viewed from the riding camera.
        float u = clamp(UV.x,0.,1.);
        float width = .029+.119*u;
        float cap = smoothstep(.78,1.,u);
        float d = length(vec2(cap*.26,UV.y));
        float bead = 1.-smoothstep(.055,.231,length(vec2((u-.81)*2.8,UV.y)));
        float core = max(bead,line(d,width));
        float hot = core*smoothstep(.11,.83,u);
        float aura = exp(-4.8*d)*(1.-smoothstep(.85,1.,u));
        // Keep the saturated outer filament visible beside a white-hot pin.
        glint = ink*(.81*aura+1.63*hot) + vec3(.65,.63,.55)*bead*bead;
        a *= (.26+.74*smoothstep(0.,.62,u))*min(1.,core+.68*aura);
    } else if (brush == 10) {
        // A transparent blue sheet breaking into white foam along the rim.
        vec2 uv = vec2(UV.x*.75-clock*.68,UV.y*.24);
        vec2 curl = texture(flow_map,uv).rg;
        float grain = texture(flow_map,uv*2.7+curl*.16+vec2(0.,.23*clock)).r;
        float d = edge+.64*(.48-curl.g)+.36*(.47-grain);
        float tear = smoothstep(.45,1.,UV.x);
        float foam = smoothstep(.55,.83,.51*grain+.49*curl.r+.27*d+.13*tear);
        ink = mix(ink*(.52+.67*curl.g),vec3(.78,.99,1.),foam);
        glint = vec3(.19,.32,.38)*foam;
        a *= (1.-smoothstep(.83,1.,edge))*(1.-smoothstep(.54,.95,d+.43*tear))
            *(.56+.57*foam)*(1.-smoothstep(.9,1.,UV.x));
    }
    if (!dim && brush != 9 && brush != 10) {
        // Reserve HDR headroom for bright strokes and facets. Dust, ink,
        // outlines and transparent fill stay close to their authored values.
        float bright = smoothstep(.55,1.,max(ink.r,max(ink.g,ink.b)));
        float gain = brush == 8 ? .25 : (brush == 0 ? 1.1 : .74);
        float white = smoothstep(.42,1.,min(ink.r,min(ink.g,ink.b)));
        glint = glint*1.38 + ink*(gain*bright*smoothstep(.17,.91,a)*(1.-.46*white));
    }
    ALBEDO = ink + glint*(dim ? .18 : 1.);
    ALPHA = clamp(a,0.,1.);
}
