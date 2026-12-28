shader_type spatial;
uniform vec3 sky_tint : source_color = vec3(.48,.8,1.);
uniform vec3 mineral : source_color = vec3(0.);
uniform float travel;
varying vec2 glass;
void vertex() {
    // Continue the reflection around both rounded corners onto the nose.
    glass = vec2(VERTEX.x+.38*(.5-abs(VERTEX.z)),VERTEX.y);
}
void fragment() {
    // Wrap the reflected skyline around the bevel and slide it with the helmet's yaw.
    float x = glass.x + .06*NORMAL.x;
    float h = glass.y + .08*x - .09*x*x;
    float horizon = smoothstep(-.04,.11,h);
    float gleam = x-.14*glass.y;
    float pixel = clamp(fwidth(gleam)*.55,.002,.1);
    float pane = min(abs(gleam-.24)-.033,abs(gleam-.326)-.009);
    float glint = (1.-smoothstep(-pixel,pixel,pane))*smoothstep(-.27,.23,h);
    float u = x+travel;
    float ridge = .081*sin(u*12.)+.046*sin(u*27.)+.026*sin(u*54.);
    float sky = smoothstep(.06,.12,h-ridge);
    float gasket = smoothstep(.37,.49,abs(glass.y));
    float highlight = smoothstep(.17,.38,h-ridge*.47)*(1.-gasket);
    float strip = 1.-smoothstep(.022,.135,abs(h+.035));
    float lip = 1.-smoothstep(.02,.055,abs(h+.26));
    bool equipped = dot(mineral,mineral) > 0.;
    // Bare glass stays black, with a narrow reflection across the bevel.
    ALBEDO = (equipped ? mineral*(.043+.48*horizon) : vec3(.002+.009*horizon))*(1.-.85*gasket);
    METALLIC = equipped ? .58 : .88;
    ROUGHNESS = .19;
    EMISSION = mineral*(.09+.25*horizon+.52*sky+1.65*strip+.25*lip)
              + vec3(.67,.84,1.)*(equipped ? 1.14 : .32)*glint
              + sky_tint*highlight*(equipped ? .63 : .085);
    if (!equipped) {
        // A cool horizon and a faint bounce from the deck beneath the glass.
        EMISSION += vec3(.023,.064,.125)*sky+sky_tint*(.048*lip+.037*strip);
    }
    EMISSION *= 1.-.84*gasket;
}
