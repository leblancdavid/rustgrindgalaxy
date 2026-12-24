shader_type spatial;
render_mode blend_add, depth_draw_never, unshaded, shadows_disabled;
uniform vec3 tint : source_color;
uniform float intensity = 1.;
varying vec3 local;
void vertex() {
    local = VERTEX;
}
void fragment() {
    float t = clamp(.5-local.y/88.,0.,1.);
    float radial = abs(local.x)/(10.+33.*t);
    float falloff = pow(max(0.,1.-radial*radial),2.);
    float ray = local.x/(10.+33.*t);
    float haze = .87+.08*sin(ray*18.+TIME*.48)+.05*sin(ray*37.-TIME*.31);
    ALBEDO = tint;
    ALPHA = intensity*.36*falloff*haze*(1.-t*.78)*smoothstep(.0,.035,t)*(1.-smoothstep(.83,1.,t));
}
