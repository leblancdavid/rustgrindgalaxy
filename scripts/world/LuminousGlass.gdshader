shader_type spatial;
render_mode unshaded;

instance uniform vec4 glass_tint = vec4(1.);
varying vec3 local;

void vertex() {
    local = VERTEX;
}

void fragment() {
    vec3 n = normalize(NORMAL);
    float facing = clamp(n.z,0.,1.);
    float edge = pow(1.-facing,2.);
    float reflection = pow(max(0.,dot(n,normalize(vec3(-.55,.52,.66)))),14.);
    float filament = exp(-16.*abs(local.x+.13));
    float core = smoothstep(.0,.85,facing)*(1.-smoothstep(.12,.54,abs(local.y)));
    vec3 color = glass_tint.rgb;
    ALBEDO = color*(.28+.85*core+.64*edge+.54*filament)
        + vec3(.82,.95,1.)*(.42*reflection+.14*edge+.22*core*filament);
}
