shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_disabled;

uniform float clock;
uniform float power = 1.;
varying vec2 half_size;
varying float phase;
varying vec3 tint;

void vertex() {
    // The outer five pixels of each side are reserved for scattered light.
    // Lamp quads have unit depth, so Z carries just the mount's uniform scale.
    half_size = .5*vec2(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz))
                / length(MODEL_MATRIX[2].xyz);
    phase = float(INSTANCE_ID)*2.39996;
    tint = pow(COLOR.rgb,vec3(2.2));
}

void fragment() {
    vec2 edge = abs(UV*2.-1.)*half_size-half_size+5.;
    float distance_px = length(max(edge,vec2(0.)));
    float core = 1.-smoothstep(-.45,.65,max(edge.x,edge.y));
    float halo = 1.-smoothstep(0.,5.,distance_px);
    float breathe = 1.+.12*sin(phase+clock*.87);
    ALBEDO = tint*power*breathe;
    ALPHA = .72*core+.16*halo*halo;
}
