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
        float streak = UV.y + (grain.r-.45)*.45;
        float silk = smoothstep(.46,.78,grain.g);
        float core = 1.-smoothstep(.04,.36,abs(streak));
        float vein = line(abs(streak)-.58,.036)*silk;
        a *= (1.-smoothstep(.27+.28*grain.g,1.,edge))*(.34+.56*core+.22*silk+.43*vein);
        ink *= .61+.46*grain.r+.34*core;
        glint = ink*(.36*silk+.17*core+.37*vein);
    } else if (brush == 2) {
        // Broken hot pockets roll along the jet. Keep the root continuous.
        vec2 uv = vec2(UV.x-.88*clock, UV.y*.21+seed);
        vec2 curl = texture(flow_map, uv).rg;
        float tuft = texture(flow_map, uv*vec2(1.7,1.2)+vec2(clock*.25,curl.r*.19)).r;
        float d = edge + (.48-curl.g)*.91 + (.43-tuft)*.92;
        float heat = 1.-smoothstep(.01,.88,d);
        float fuel = smoothstep(.22,.7,curl.r*.57+tuft*.43);
        float fold = smoothstep(.45,.68,curl.g+.39*(tuft-.5));
        // Thin yellow sheets wrap over a cooler red layer. Only the dense
        // pockets near a hot source reach white.
        vec3 red = mix(vec3(.42,.015,.003),vec3(1.,.097,.006),fuel);
        ink = mix(red,ink,heat*(.31+.69*fuel));
        glint = vec3(1.08,.53,.088)*heat*(.26+.94*fold*fuel)
              + vec3(.65,.4,.17)*fuel*heat*ink.b;
        a *= (1.-smoothstep(.36,1.,d))*(1.-smoothstep(.73,1.,edge))*(.71+.29*fuel);
    } else if (brush == 3) {
        // Keep one blue face in shadow, even where the vertex tint is white.
        float cut = texture(flow_map, UV*vec2(.76,.18)+seed).b;
        float seam = smoothstep(.54,.82,cut);
        float ridge = line(UV.y,.025);
        float facet = step(.37,cut);
        vec3 face = mix(vec3(.044,.29,.72),vec3(.46,.93,1.04),step(UV.y,0.));
        ink *= face*(.61+.45*facet+.21*cut);
        glint = vec3(.49,.94,1.17)*(.38*seam+.93*ridge+.42*line(edge-1.,.028));
    } else if (brush == 4) {
        // The outside edge marks the radius; plumes tear inward from it.
        vec3 flow = texture(flow_map, vec2(UV.x, UV.y*.28+.43*clock)).rgb;
        float grain = mix(flow.r,flow.g,.55);
        if (ink.b>ink.r) grain = mix(grain,flow.b,.6);
        float depth = .5*UV.y+.5;
        float wake = depth + (grain-.45)*.84;
        float fold = line(wake-.69,.021)*smoothstep(.2,.65,depth);
        float crest = smoothstep(.82,.99,depth);
        a *= smoothstep(.14,.91,wake)*smoothstep(0.,.32,depth)*(.59+.41*crest+.38*fold);
        glint = ink*(.71*fold+.85*crest);
    } else if (brush == 5) {
        // Recessed shield cells under the segmented outer armor.
        vec2 p = vec2(2.*UV.x-1.,UV.y);
        float r = length(p);
        vec2 q = p*(4.7+1.3*r*r);
        vec2 span = vec2(1.,1.73205);
        vec2 f = abs(mod(q,span)-.5*span);
        vec2 g = abs(mod(q+.5*span,span)-.5*span);
        vec2 h = dot(f,f)<dot(g,g) ? f : g;
        float cell = max(h.x,dot(h,vec2(.5,.866025)));
        float honeycomb = line(cell-.5,.018);
        float scan = pow(.5+.5*cos(p.y*7.+clock*4.),6.);
        float field = smoothstep(.34,.86,r)*(1.-smoothstep(.93,1.,r));
        // On a block, light the same cells on the entry side. Keep the
        // center transparent and leave the moving panels above the field.
        float direction = seed-1.-PI;
        float hit = seed>0. ? smoothstep(.24,.9,dot(p,vec2(cos(direction),sin(direction)))) : 0.;
        float charge = seed>0. ? hit : .16+.27*scan;
        float rim = line(r-.904,.009);
        a *= field*charge*(.22+1.36*honeycomb+.53*rim+.2*scan);
        glint = ink*(.27+.33*scan+.66*hit)*(honeycomb+.51*rim);
    } else if (brush == 6) {
        vec2 p = vec2(2.*UV.x-1.,UV.y);
        float r = length(p);
        float bead = 1.-smoothstep(.05,.24,length(p+vec2(.29,.43)));
        float fresnel = smoothstep(.31,.94,r);
        float arc = line(r-.74,.036)*smoothstep(.13,.64,-p.y-p.x*.61);
        float bounce = smoothstep(.27,.77,p.y)*line(r-.63,.11);
        ink *= .31+.35*p.y+.48*fresnel;
        glint = vec3(.89,.98,.97)*(bead+arc*.79)+ink*(.36*fresnel+.75*bounce);
        a *= (.18+.72*fresnel+bead+arc+.42*bounce)*(1.-smoothstep(.84,1.,r));
    } else if (brush == 7) {
        // Radial flash with a few sharply pointed rays along the contact normal.
        vec2 p = vec2(2.*UV.x-1.,UV.y);
        float r = length(p);
        float angle = atan(p.y,p.x+.00001);
        float lobe = pow(abs(cos(angle*3.+.44*sin(angle*5.+seed))),24.);
        float cross_ray = pow(abs(cos(angle*2.)),43.);
        float d = r*(1.52-.69*lobe-.61*cross_ray);
        float hot = 1.-smoothstep(.035,.31,d);
        glint = vec3(1.56,1.19,.84)*hot+ink*(.45+.52*lobe);
        a *= (1.-smoothstep(.08,.77,d))*(1.-smoothstep(.64,1.,r));
    } else if (brush == 8) {
        float r = length(vec2(2.*UV.x-1.,UV.y));
        a *= (1.-smoothstep(0.,1.,r))*(1.-.61*r);
    } else if (brush == 9) {
        // A cooling filament and its penumbra share one tapered footprint.
        // Preserve subpixel cores when viewed from the riding camera.
        float u = clamp(UV.x,0.,1.);
        float width = .028+.077*u;
        float cap = smoothstep(.84,1.,u);
        float d = length(vec2(cap*.26,UV.y));
        float bead = 1.-smoothstep(.05,.213,length(vec2((u-.86)*2.8,UV.y)));
        float core = max(bead,line(d,width));
        float hot = core*smoothstep(.11,.83,u);
        float aura = exp(-4.8*d)*(1.-smoothstep(.85,1.,u));
        // Keep the saturated outer filament visible beside a white-hot pin.
        glint = ink*(.64*aura+1.68*hot) + vec3(1.,.86,.65)*bead*bead;
        a *= (.12+.88*smoothstep(0.,.54,u))*min(1.,core+.54*aura);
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
    } else if (brush == 11) {
        // Normalized time since the shot passed this point, nose to tail.
        float u = UV.x;
        vec2 grain = texture(flow_map,vec2(u-.84*clock,UV.y*.17)).rg;
        float d = abs(UV.y+.55*u*(grain.r-.47));
        float flame = 1.-smoothstep(.07,.66,d+.38*(.45-grain.g));
        float core = line(d,.075+.055*grain.g)*(1.-smoothstep(.1,.95,u));
        float lip = 1.-smoothstep(.39,.93,edge);
        ink *= .46+.49*flame;
        glint = ink*(.64*flame+.47*core)+vec3(1.25,.77,.49)*core;
        a *= lip*(.29+.68*flame+.38*core);
    } else if (brush == 12) {
        // The inward fold leaves a dark aperture inside a torn violet lip.
        vec2 p = vec2(2.*UV.x-1.,UV.y);
        float r = length(p);
        float spin = atan(p.y,p.x+.00001)*.63662-r*1.33+seed;
        float fold = texture(flow_map,vec2(spin,r*.26)).g;
        float iris = r+.11*(fold-.5);
        float arc = line(iris-.67,.026);
        float haze = smoothstep(.32,.68,iris);
        glint = ink*(arc*.91+haze*fold*.6);
        ink = mix(vec3(.011,.004,.022),ink,haze*.68);
        a *= (1.-smoothstep(.68,.97,iris))*(.77+.2*arc);
    } else if (brush == 13) {
        // Diffraction from a bright point: narrow spectral rays, no solid star.
        vec2 p = vec2(2.*UV.x-1.,UV.y);
        float r = length(p);
        float beam = exp(-18.*abs(p.y))+exp(-27.*abs(p.x))*.75;
        float core = exp(-8.*r);
        vec3 spectrum = mix(vec3(.21,.68,1.),vec3(1.,.32,.43),smoothstep(-.4,.4,p.x));
        glint = spectrum*beam+vec3(1.64)*core;
        a *= min(1.,.21+beam+core)*(1.-smoothstep(.01,1.,r));
    } else if (brush == 14) {
        // A narrow ionized channel and falloff in a single strip.
        float noise = texture(flow_map,vec2(UV.x*2.,clock*.41)).g;
        float d = abs(UV.y+(noise-.46)*.17);
        float wire = line(d,.08);
        float field = exp(-3.7*d);
        glint = ink*(.71*field+.34*noise)+vec3(1.29,1.14,.88)*wire;
        a *= min(1.,wire+.93*field)*(1.-smoothstep(.79,1.,edge));
    } else if (brush == 15) {
        // The cone narrows toward the socket. Measure the band pitch in
        // world units so the stream keeps its speed as the crystal closes in.
        edge /= 1.-.75*UV.x;
        float phase = UV.x*seed-113.*clock+5.*edge*edge;
        float wave = abs(mod(phase+11.,22.)-11.);
        float band = 1.-smoothstep(.36,1.32,wave);
        float trail = exp(-wave*.39);
        float guide = line(edge-.79,.024);
        float spine = exp(-5.*edge);
        glint = ink*(.48*band+.36*guide)+vec3(.39,.84,1.)*band*spine;
        a *= (.09+.24*spine+.56*guide+.68*band+.27*trail)*(1.-smoothstep(.81,.98,edge));
    } else if (brush == 16) {
        // Static, compressed snow with a bank of powder along the outer lip.
        vec2 grain = texture(flow_map,vec2(UV.x,UV.y*.19+seed*.28)).rg;
        float groove = UV.y*seed+.46*(grain.r-.5);
        float lip = smoothstep(-.02,.38,groove);
        ink = mix(vec3(.024,.07,.13),vec3(.89,.96,1.),lip)*(.72+.54*grain.g);
        a *= (1.-smoothstep(.58+.15*grain.r,1.,abs(groove)))*(.81+.19*grain.g);
    }
    if (!dim && brush < 9 && brush != 2) {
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
