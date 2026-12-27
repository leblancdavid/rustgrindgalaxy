shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

instance uniform float clock = 0.;
instance uniform bool dim = false;
varying vec3 local;

void vertex() {
    local = VERTEX;
}

// Distance to the edge of the nearest hexagonal cell.
float lattice(vec2 p) {
    vec2 pitch = vec2(1., 1.73205);
    vec2 a = mod(p, pitch) - .5 * pitch;
    vec2 b = mod(p + .5 * pitch, pitch) - .5 * pitch;
    vec2 q = abs(dot(a, a) < dot(b, b) ? a : b);
    return .5 - max(q.x, dot(q, vec2(.5, .866025)));
}

void fragment() {
    // The underside of the hemisphere must leave the track visible.
    if (local.y < .0001) discard;
    vec3 p = normalize(local);
    float facing = abs(dot(normalize(NORMAL), VIEW));
    float edge = 1. - smoothstep(.025, .18, facing);
    float rim = pow(1. - facing, 3.);
    float base = 1. - smoothstep(.002, .018, p.y);
    float seam = lattice(11. * p.xy / (1. + abs(p.z)));
    float cells = 1. - smoothstep(.009, .02 + .6 * fwidth(seam), seam);
    float sweep = exp(-18. * abs(p.y - (fract(clock * .31) * 1.5 - .25)));
    // A single grid on the near face keeps the rider and attack cues clear.
    float grid = FRONT_FACING ? cells * (.09 + .62 * rim + .23 * sweep) : 0.;
    float core = max(edge, base * .85);
    vec3 energy = mix(vec3(.84, .012, .085), vec3(1.9, .22, .09), rim + .2 * sweep);
    ALBEDO = mix(energy, vec3(2.6, .85, .42), core) * (dim ? .62 : 1.);
    ALPHA = min(1., .025 + .41 * rim + .04 * sweep + grid + core) * (dim ? .7 : 1.);
}
