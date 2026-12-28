shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, fog_disabled, cull_disabled;

uniform float clock;
uniform bool dim;
instance uniform vec3 tint;
varying float phase;

void vertex() {
    // Face the camera even when the crystal is edge-on. Retain the size
    // inherited from the gear, crystal or container.
    MODELVIEW_MATRIX = mat4(vec4(length(MODEL_MATRIX[0].xyz),0.,0.,0.),
                            vec4(0.,length(MODEL_MATRIX[1].xyz),0.,0.),
                            vec4(0.,0.,1.,0.), MODELVIEW_MATRIX[3]);
    phase = clock * 3.3 + MODEL_MATRIX[3].x * .016;
}

float gleam(vec2 p) {
    p = abs(p);
    float d = min(p.x * 4. + p.y, p.y * 5. + p.x * 1.4);
    return 1. - smoothstep(.0, .165, d);
}

void fragment() {
    vec2 p = UV * 2. - 1.;
    float r = length(p);
    // Feather out from the mesh, without a bright ring around the item.
    float aura = (1. - smoothstep(.0, .9, r)) * (.19 + .018 * sin(phase));
    float star = gleam(p - vec2(.43, -.46)) * (.38 + .25 * sin(phase));
    ALBEDO = tint * aura + mix(tint, vec3(1.), .74) * star;
    ALPHA = dim ? .52 : 1.;
}
