shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_disabled;

uniform float clock;
uniform float power = 1.;
varying vec2 half_size;
varying float phase;
varying vec3 tint;
varying flat float optic;

void vertex() {
    // The outer five pixels of each side are reserved for scattered light.
    // Lamp quads have unit depth, so Z carries just the mount's uniform scale.
    half_size = .5*vec2(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz))
                / length(MODEL_MATRIX[2].xyz);
    phase = float(INSTANCE_ID)*2.39996;
    tint = pow(COLOR.rgb,vec3(2.2));
    optic = COLOR.a;
}

void fragment() {
    vec2 point = (UV*2.-1.)*half_size;
    vec2 span = half_size-5.;
    vec2 edge = abs(point)-span;
    float distance_px = length(max(edge,vec2(0.)));
    float core = 1.-smoothstep(-.45,.65,max(edge.x,edge.y));
    float halo = 1.-smoothstep(0.,5.,distance_px);
    float breathe = 1.+.12*sin(phase+clock*.87);
    ALBEDO = tint*power*breathe;
    ALPHA = .72*core+.16*halo*halo;
    if (optic > .75) {
        // Expansion and compression along the plume. Anchor the hot core
        // at the bell; the cooling wake diffuses into the sky behind it.
        vec2 q = point/max(span,vec2(.01));
        float feed = smoothstep(-1.,.83,q.x)*(1.-smoothstep(.91,1.09,q.x));
        float cycle = (1.-q.x)*12.1;
        float cell = .5+.5*cos(cycle+.26*sin(clock*4.+phase));
        float width = .27+feed*(.36+.32*cell);
        float jet = 1.-smoothstep(.02,width,abs(q.y));
        float core_width = .17+.26*(1.-cell);
        float heat = (1.-smoothstep(.0,core_width,abs(q.y)))*(.68+.32*cell);
        ALBEDO = (tint+vec3(.32,.48,.64)*heat)*power*breathe;
        ALPHA = feed*(.45*jet+.45*heat+.17*halo*halo);
    } else if (optic > .25) {
        // A bevel, two reflections and a sill on the same quad as the spill.
        vec2 q = point/max(span,vec2(.01));
        float rim = max(max(edge.x,edge.y),(edge.x+edge.y+.44)*.707);
        float aa = clamp(.54*fwidth(rim),.045,.43);
        float pane = 1.-smoothstep(-aa,aa,rim);
        float line = q.y-.18*q.x+.07*sin(phase);
        float blur = clamp(.54*fwidth(line),.023,.43);
        float glint = 1.-smoothstep(.015,.16+blur,abs(line+.12));
        float sill = 1.-smoothstep(.08,.18+blur,abs(q.y-.71));
        float sky = 1.-smoothstep(-.68,.11,line);
        vec3 reflection = tint*(.54*sky+.42*sill)+vec3(.37,.48,.52)*(.18*sky+.29*glint);
        ALBEDO = (tint*.19+reflection*pane)*power*breathe;
        ALPHA = .84*pane+.11*halo*halo;
    }
}
