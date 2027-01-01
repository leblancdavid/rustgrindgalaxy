shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;

// The attack timer drives the entire warning. Marks stay fixed when the
// attack is slowed or paused. The path runs from the attacker toward +X.
instance uniform bool path = false;
instance uniform bool dim = false;
instance uniform bool contrast = false;
instance uniform float charge = 0.;
varying vec2 extent;

void vertex() {
    extent = vec2(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz));
}

float cover(float d) {
    float aa = clamp(.55*fwidth(d),.06,.82);
    return 1.-smoothstep(-aa,aa,d);
}

void fragment() {
    vec2 p = (UV-.5)*extent;
    float ink;
    float light;
    float heat;
    float halo;
    float marks;
    float border = contrast ? 1.04 : .55;
    if (path) {
        // The fine red line remains visible end to end. Three fixed
        // arrowheads fill in order, leaving the rider and the ground clear.
        float y = abs(p.y);
        float step_id = clamp(floor(UV.x*4.),1.,3.);
        float x = (UV.x-.125-.25*step_id)*extent.x;
        float arrow = max(abs(x+y*.89)-.68,y-3.65);
        float d = min(y-.42-.19*charge,arrow);
        ink = cover(d-border);
        light = cover(d);
        marks = cover(arrow);
        heat = marks*smoothstep(.29*step_id-.2,.29*step_id,charge);
        halo = exp(-y*.84)*(.14+.31*charge);
    } else {
        // Both halves charge from the bottom up. All ticks lie inside
        // the perimeter, including on the wider pulse and bomb warnings.
        float r = length(p);
        float inset = .5*extent.x-r;
        float angle = atan(abs(p.x),p.y+.00001)/PI;
        float tick = abs(fract(angle*6.+.5)-.5)*r*(PI/6.);
        float notch = max(tick-.66,abs(inset-2.22)-1.7);
        float d = min(abs(inset-.91)-.54,notch);
        ink = cover(d-border);
        light = cover(d);
        marks = cover(notch);
        heat = smoothstep(angle-.025,angle+.025,charge);
        halo = exp(-abs(inset)*.52)*(.27+.43*charge);
    }
    vec3 red = mix(vec3(1.,.026,.042),vec3(1.82,.18,.047),heat);
    if (dim) red = min(red,vec3(1.,.112,.05));
    // High-contrast marks also show the timer by luminance alone.
    if (contrast) red = mix(red,mix(vec3(.8,.36,.08),vec3(1.,.96,.77),heat),marks);
    ALBEDO = mix(vec3(.036,.004,.014),red,max(light,1.-ink));
    ALPHA = max(ink*(contrast ? .98 : .67+.23*charge),halo*(dim ? .3 : 1.));
}
