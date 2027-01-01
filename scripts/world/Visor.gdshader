shader_type spatial;
uniform vec3 sky_tint : source_color = vec3(.48,.8,1.);
uniform vec3 mineral : source_color = vec3(0.);
uniform float travel;
varying vec3 glass;
void vertex() {
    // Continue the reflection around both rounded corners onto the nose.
    glass = vec3(VERTEX.x+.38*(.5-abs(VERTEX.z)),VERTEX.yz);
}
void fragment() {
    // Wrap the reflected skyline around the bevel and slide it with the helmet's yaw.
    float x = glass.x + .06*NORMAL.x;
    float h = glass.y + .08*x - .09*x*x + .044*NORMAL.y;
    float horizon = smoothstep(-.04,.11,h);
    float gleam = x-.13*glass.y+.024*glass.y*glass.y;
    float pixel = clamp(fwidth(gleam)*.55,.002,.1);
    float pane = min(abs(gleam-.24)-.026,abs(gleam-.311)-.008);
    float glint = (1.-smoothstep(-pixel,pixel,pane))*smoothstep(-.27,.23,h);
    float u = x+travel+min(0.,glass.z)*.53;
    float ridge = .081*sin(u*12.)+.046*sin(u*27.)+.026*sin(u*54.);
    float aa = clamp(.5*fwidth(h-ridge),.009,.13);
    float sky = smoothstep(.062-aa,.062+aa,h-ridge);
    // A second, softer ridge sits behind the dark silhouette in the glass.
    float far_ridge = .17+.04*sin(17.*u+1.)+.047*sin(8.*u);
    float skyline = smoothstep(far_ridge-aa,far_ridge+aa,h)*sky;
    // Sunset caught between the two ridges. Fade the small disc and the
    // second reflection inside the lower rim as the lens shrinks on screen.
    float detail = (1.-smoothstep(.026,.13,fwidth(h)))*smoothstep(.08,.27,glass.z);
    float sun = length(vec2((x-.457)*3.7,h-.165));
    float disc = (1.-smoothstep(.113-aa,.113+aa,sun))*sky*detail;
    float shine = (1.-smoothstep(.06,.43,sun))*detail;
    float gasket = smoothstep(.37,.49,abs(glass.y));
    float highlight = smoothstep(.17,.38,h-ridge*.47)*(1.-gasket);
    float strip = 1.-smoothstep(.018,.108,abs(h+.035));
    float curve = h+.265+.046*sin(6.*x);
    float lip = 1.-smoothstep(.008,.022+aa,abs(curve));
    float bevel = 1.-smoothstep(.009,.024+aa,abs(glass.y-.34));
    float fresnel = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),2.);
    bool equipped = dot(mineral,mineral) > 0.;
    // Bare glass stays black, with a narrow reflection across the bevel.
    ALBEDO = (equipped ? mineral*(.025+.34*horizon) : vec3(.002+.009*horizon))*(1.-.85*gasket);
    METALLIC = equipped ? .58 : .88;
    ROUGHNESS = .145+.25*gasket;
    EMISSION = mineral*(.046+.12*horizon+.39*sky+.33*skyline+1.52*strip+.48*lip)
              + vec3(.67,.84,1.)*(equipped ? .92 : .39)*glint
              + sky_tint*highlight*(equipped ? .41 : .125);
    if (!equipped) {
        // A cool horizon and a faint bounce from the deck beneath the glass.
        EMISSION += vec3(.015,.043,.084)*sky+vec3(.02,.063,.114)*skyline;
        EMISSION += sky_tint*(.16*lip+.025*strip)+vec3(.205,.056,.016)*shine*sky;
    }
    EMISSION += vec3(1.24,.65,.23)*disc*(equipped ? .62 : 1.);
    EMISSION += (sky_tint+vec3(.035,.061,.084))*(.094*bevel+.33*fresnel);
    EMISSION += vec3(.11,.36,.52)*lip*detail*(1.-smoothstep(.05,.28,abs(gleam-.11)));
    EMISSION += vec3(.23,.48,.67)*glint*glint*sky*(1.-horizon*.28);
    EMISSION *= 1.-.84*gasket;
}
