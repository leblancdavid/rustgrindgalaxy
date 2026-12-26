shader_type spatial;
uniform vec3 sky_tint : source_color = vec3(.48,.8,1.);
uniform float travel;
varying vec2 glass;
void vertex() {
    glass = VERTEX.xy;
}
void fragment() {
    // Wrap the reflected skyline around the bevel and slide it with the helmet's yaw.
    float x = glass.x + .16*NORMAL.x;
    float h = glass.y + .08*x - .09*x*x;
    float horizon = smoothstep(-.04,.11,h);
    float gleam = x-.14*glass.y;
    float glint = 1.-smoothstep(.016,.075,abs(gleam-.23));
    glint += .48*(1.-smoothstep(.005,.023,abs(gleam-.13)));
    float u = x+travel;
    float ridge = .081*sin(u*12.)+.046*sin(u*27.)+.026*sin(u*54.);
    float sky = smoothstep(.06,.12,h-ridge);
    float gasket = smoothstep(.37,.49,abs(glass.y));
    float highlight = smoothstep(.17,.38,h-ridge*.47)*(1.-gasket);
    float strip = 1.-smoothstep(.022,.135,abs(h+.035));
    float lip = 1.-smoothstep(.02,.055,abs(h+.26));
    ALBEDO = mix(vec3(.043,.016,.009),vec3(.52,.19,.025),horizon)*(1.-.85*gasket);
    METALLIC = .58;
    ROUGHNESS = .19;
    EMISSION = vec3(1.,.37,.035)*(.09+.25*horizon+.52*sky+1.65*strip+.25*lip)
             + vec3(1.3,1.14,.82)*glint*horizon
              + sky_tint*highlight*1.45;
    EMISSION *= 1.-.84*gasket;
}
