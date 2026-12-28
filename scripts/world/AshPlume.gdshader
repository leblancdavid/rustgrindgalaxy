shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform float clock;
instance uniform bool furnace = false;
varying float phase;

void vertex() {
    // Use the unchanging scale to offset successive vents as the camera moves.
    phase = length(MODEL_MATRIX[0].xyz)*.29;
}

void fragment() {
    float h = 1.-UV.y;
    float x = UV.x-.5-.17*h*h;
    vec2 q = vec2(x*4.+phase,h*3.-clock*.36);
    float swirl = noise_at(q);
    float curl = noise_at(2.7*q+swirl*1.8);
    float grit = noise_at(6.3*q+curl);
    float ash = swirl*.55+curl*.31+grit*.14;
    float width = .095+.24*h;
    float d = abs(x+(curl-.5)*width*.82)/width;
    float plume = (1.-smoothstep(.24,1.32,d+.7*(.5-ash)))*(.45+.45*ash);
    float fire = (1.-smoothstep(.0,.38,h+.13*(.55-curl)))*(.74+.34*grit);
    vec3 smoke = mix(vec3(.055,.018,.03),vec3(.29,.135,.105),ash);
    if (furnace) {
        smoke = mix(vec3(.035,.044,.071),vec3(.37,.41,.49),ash);
        plume *= .71;
        fire *= .15;
    }
    ALBEDO = mix(smoke,vec3(1.25,.28,.045),fire);
    ALPHA = plume*smoothstep(0.,.038,h)*(1.-smoothstep(.41,1.,h))
        *smoothstep(.0,.075,min(UV.x,1.-UV.x));
}
