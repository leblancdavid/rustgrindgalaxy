shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform float clock;
uniform float pulse;

void fragment() {
    // The same current runs under the metal rim of both gates.
    vec2 p = (UV-.5)*2.;
    float r = length(p);
    float turn = 4.2*r-.63*clock;
    vec2 flow = mat2(vec2(cos(turn),sin(turn)),vec2(-sin(turn),cos(turn)))*p;
    float curl = noise_at(6.*flow)+.42*noise_at(13.*flow);
    float arc = pow(.5+.5*cos(32.*r+4.*curl+clock*2.),5.);
    float ring = 1.-smoothstep(.012,.055,abs(r-.563));
    float inner = 1.-smoothstep(.53,.63,r);
    vec3 gas = mix(vec3(.016,.024,.11),vec3(.11,.18,.54),curl);
    // Both coils discharge on the transfer tick, then the throat fades.
    float discharge = pulse * (.55 + .8*arc + .65*ring);
    ALBEDO = gas+vec3(.05,.85,1.2)*(ring+.37*arc*curl)+vec3(.28,.77,1.3)*discharge;
    ALPHA = inner*(.65+.25*arc)+.09*(1.-smoothstep(.59,1.,r));
}
