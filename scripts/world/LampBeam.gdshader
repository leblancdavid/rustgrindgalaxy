shader_type spatial;
render_mode blend_add, depth_draw_never, unshaded, shadows_disabled;
uniform vec3 tint : source_color;
varying vec3 local;
void vertex() {
    local = VERTEX;
}
void fragment() {
    float t = clamp(.5-local.y/88.,0.,1.);
    float radial = abs(local.x)/(10.+33.*t);
    float falloff = pow(max(0.,1.-radial*radial),2.);
    float haze = .92+.08*sin(local.x*.6+TIME*.85+t*5.);
    ALBEDO = tint;
    ALPHA = .27*falloff*haze*(1.-t)*(1.-t)*smoothstep(.0,.04,t);
}
