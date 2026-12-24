shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform vec3 tint : source_color;
uniform bool sand;
uniform float clock;

void fragment() {
    // Compress the vertical texture coordinate as the flow accelerates.
    float y = UV.y;
    float t = clock*(sand ? .54 : .92);
    vec2 flow = vec2(UV.x,sqrt(.06+y)-t);
    float swell = noise_at(flow*vec2(12.,5.));
    flow.x += .026*(swell-.5)+.06*(1.-smoothstep(0.,.22,y));
    float curls = noise_at(flow*vec2(39.,11.));
    float thread = noise_at(flow*vec2(110.,19.)+curls*.55);
    float fall = .54*swell+.31*curls+.15*thread;
    float edge = abs(flow.x-.48)+.09*(.5-fall);
    float sheet = 1.-smoothstep(.24,.32,edge+.05*(thread-.5));
    float strands = smoothstep(.5,.82,fall+.08*thread);
    float lace = smoothstep(.57,.93,curls*thread);
    float lip = 1.-smoothstep(.003,.035,abs(y-.033+swell*.018+.018*(thread-.5)));
    float fog = noise_at(UV*vec2(12.,27.)+vec2(curls,t*2.4));
    float spray = smoothstep(.76,.98,y+.11*(fog-.5))* (1.-smoothstep(.28,.48,edge));
    float foam = min(1.,spray*(.74+.65*fog)+lip*sheet*(.34+.78*curls));
    vec3 highlight = mix(tint,vec3(1.),sand ? .25 : .78);
    vec3 body = tint*(.29+.54*fall)+highlight*(.41*strands+.34*lace);
    ALBEDO = mix(body,highlight,foam);
    ALPHA = min(.95,sheet*(.52+.41*strands)+foam*.84)
        *smoothstep(.0,.023,y)*(1.-smoothstep(.974,1.,y));
}
