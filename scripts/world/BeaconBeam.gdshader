shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

instance uniform float age = 0.;
instance uniform bool steady = false;
instance uniform bool dim = false;
varying vec2 local;

void vertex() {
    local = VERTEX.xy;
}

void fragment() {
    float y = local.y;
    float x = abs(local.x);
    // Accelerate away from the emitter until the head is beyond the view.
    float t = min(age, 1.);
    float front = t * (530. + 1170. * t);
    float head = steady || dim ? 0. : exp(-abs(y - front) * .068);
    float launch = 1. - smoothstep(.26, .78, t);
    float spread = mix(1., .43, smoothstep(0., 340., y)) * (1. + .44 * launch);
    float d = x / spread;
    float core = 1. - smoothstep(.53, 1.19, d);
    float rail = 1. - smoothstep(.18, .64, abs(d - 2.9));
    float phase = fract(y / 82. - (steady ? 0. : age * 1.36) + d * .01);
    float arrow = (1. - smoothstep(.012, .028, abs(phase - .5))) * (1. - smoothstep(4., 6., d));
    float halo = exp(-.30 * d) * (1. - smoothstep(11., 16., x));
    float line = max(core, max(.65 * rail, arrow));
    vec3 color = mix(vec3(.015, .64, 1.1), vec3(.64, 1.77, 2.), max(core, arrow));
    ALBEDO = color * (dim ? .68 : 1. + .42 * launch + 1.3 * head);
    ALPHA = min(1., line + halo * (.28 + head)) * (dim ? .76 : .94)
        * (1. - smoothstep(front - 6., front + 5., y + d * 2.));
}
