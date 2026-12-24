shader_type spatial;
varying vec2 glass;
void vertex() {
    glass = VERTEX.xy;
}
void fragment() {
    float h = glass.y + .08*glass.x;
    float horizon = smoothstep(-.04,.11,h);
    float glint = 1.-smoothstep(.02,.09,abs(glass.x-.12*glass.y-.23));
    float strip = 1.-smoothstep(.04,.15,abs(h+.035));
    ALBEDO = mix(vec3(.043,.016,.009),vec3(.52,.19,.025),horizon);
    METALLIC = .58;
    ROUGHNESS = .19;
    EMISSION = vec3(1.,.37,.035)*(.12+.44*horizon+1.26*strip)
             + vec3(.85,.74,.52)*glint*horizon;
}
