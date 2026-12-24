shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled;
uniform float strength = 1.;
instance uniform float accent = 0.;

void fragment() {
    // Fixed screen rows keep the projection legible without an animated flash.
    float scan = .5+.5*cos(FRAGCOORD.y*1.5707963);
    vec3 n = normalize(NORMAL);
    float rim = pow(1.-clamp(n.z,0.,1.),2.);
    float top = max(0.,dot(n,normalize(vec3(-.42,.78,.46))));
    ALBEDO = mix(vec3(.012,.16,.29),vec3(.09,.77,.94),top)
             + vec3(.21,.74,.85)*rim + accent*vec3(.28,.59,.67);
    ALPHA = strength*(.31+.28*rim+.14*top+.24*accent)*(.69+.31*scan);
}
