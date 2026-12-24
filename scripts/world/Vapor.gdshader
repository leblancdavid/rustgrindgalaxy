shader_type spatial;
render_mode depth_draw_never, cull_disabled, specular_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"
instance uniform vec2 flow;

void fragment() {
    vec2 p = UV*2.-1.;
    vec2 uv = p+vec2(flow.y,flow.x*1.3);
    float billow = noise_at(uv*2.3);
    vec2 fold = mat2(vec2(.8,.6),vec2(-.6,.8))*uv+billow*.48;
    float curl = billow*.57+noise_at(fold*4.)*.31+noise_at(uv*11.)*.12;
    float edge = length(p)+.65*(curl-.5);
    float density = (1.-smoothstep(.04,.88,edge))*(1.-smoothstep(.72,1.,length(p)));
    // A cool translucent body picks up illumination from nearby fixture lights.
    ALBEDO = mix(vec3(.28,.36,.47),vec3(.67,.8,.86),curl);
    EMISSION = ALBEDO*.21;
    NORMAL = normalize(vec3(p.x,-p.y+.38,1.));
    ALPHA = .54*density*smoothstep(0.,.08,flow.x)*(1.-smoothstep(.08,1.,flow.x));
}
