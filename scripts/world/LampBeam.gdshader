shader_type spatial;
render_mode blend_add, depth_draw_never, unshaded, shadows_disabled;
uniform vec3 tint : source_color;
uniform float intensity = 1.;
uniform float clock;
varying vec3 local;
void vertex() {
    local = VERTEX;
}
void fragment() {
    float t = clamp(.5-local.y/88.,0.,1.);
    float radial = local.x/(10.+33.*t);
    float falloff = pow(max(0.,1.-radial*radial),2.);
    float haze = .87+.08*sin(radial*18.+clock*.48)+.05*sin(radial*37.-clock*.31);
    ALBEDO = tint;
    ALPHA = intensity*.36*falloff*haze*(1.-t*.78)*smoothstep(.0,.035,t)*(1.-smoothstep(.83,1.,t));
}
