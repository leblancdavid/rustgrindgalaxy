shader_type canvas_item;

uniform float health : hint_range(0, 1) = 1.0;

void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float r = length(p);
    float surface = 1.0 - health * 2.0;
    float y = p.y + 0.022 * sin(6.0 * p.x + TIME * 2.4) * sin(health * 3.14159);
    float light = clamp(1.0 - length(p - vec2(0.0, 0.38)), 0.0, 1.0);
    vec3 blood = mix(vec3(0.43, 0.01, 0.08), vec3(1.0, 0.105, 0.08), sqrt(light));
    blood += vec3(0.4, 0.13, 0.07) * exp(-abs(y - surface) * 32.0);
    vec3 glass = mix(vec3(0.095, 0.04, 0.085), blood, step(surface, y));
    glass *= 1.0 - 0.62 * pow(r, 5.0);
    float glint = length((p - vec2(-0.34, -0.56)) * vec2(0.72, 1.55));
    glass += vec3(0.95, 0.72, 0.65) * (0.34 * exp(-glint * 4.0) + 0.48 * (1.0 - smoothstep(0.08, 0.16, glint)));
    glass += vec3(0.55, 0.33, 0.31) * smoothstep(0.84, 0.96, r);
    COLOR = vec4(glass, 1.0 - smoothstep(0.97, 1.0, r));
}
