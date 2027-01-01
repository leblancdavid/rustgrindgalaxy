shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled;

uniform vec3 tint;
uniform vec4 sweep;
uniform vec2 scan_range = vec2(-14.,14.);
uniform bool dim;
varying vec2 offset;

void vertex() {
    // All facets and gear teeth share one scan in the moving pickup's frame.
    vec3 delta = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz - sweep.xyz;
    offset = (mat3(VIEW_MATRIX) * delta).xy;
}

void fragment() {
    vec2 cell = floor(offset * 1.24);
    vec3 seed = fract(cell.xyx * vec3(.1031,.1030,.0973));
    seed += dot(seed,seed.yzx+33.33);
    float noise = fract((seed.x+seed.y)*seed.z);
    float h = offset.y + (noise - .5) * 6. - mix(scan_range.x, scan_range.y, sweep.w);
    if (h < 0.) discard;
    float scan = 1. - smoothstep(0., 5., h);
    float prism = .46 + .54 * max(0., NORMAL.z);
    vec3 color = mix(tint, vec3(.16,.76,1.), .35 + .55 * sweep.w);
    ALBEDO = color * (prism + noise * .54) + vec3(.67,1.32,1.7) * scan * (dim ? .24 : 1.);
}
