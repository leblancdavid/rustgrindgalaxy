shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform vec3 tint : source_color;
uniform bool sand;
uniform bool molten;
uniform bool snow;
uniform float clock;

// Powder tumbles in clumps. Let the outside flakes drift further out than
// the dense core and gather a second, slower cloud over the snowbank.
vec4 avalanche(vec2 uv, float time) {
    float y = uv.y;
    vec2 flow = vec2(uv.x-.19-.24*y,sqrt(.07+y)-time*.57);
    float fold = noise_at(flow*vec2(9.,17.));
    float curl = noise_at(flow*vec2(21.,37.)+fold*.85);
    float dust = noise_at(flow*vec2(75.,99.)+curl);
    float billow = .54*fold+.32*curl+.14*dust;
    float edge = abs(flow.x)+.24*(.5-billow);
    float width = .055+.18*y;
    float sheet = 1.-smoothstep(width*.52,width+.08,edge);
    float drift = noise_at(uv*vec2(10.,16.)-vec2(time*.9,time*.3));
    float foot = smoothstep(.84,1.,y+.16*(drift-.5)+.08*curl)
        *(1.-smoothstep(.23,.51,abs(uv.x-.45)));
    vec2 cell = uv*vec2(24.,33.)-vec2(time*2.7,time*12.);
    cell.x += .47*sin(cell.y*.48+time*2.);
    vec2 seed = floor(cell);
    vec2 flake = fract(cell)-.17-.66*vec2(hash(seed),hash(seed+8.));
    float grain = 1.-smoothstep(.03,.095+.09*hash(seed+17.),length(flake));
    grain *= 1.-smoothstep(width+.08,width+.34,edge);
    vec3 powder = mix(vec3(.31,.48,.71),vec3(.99,1.,1.),smoothstep(.19,.82,billow));
    float alpha = max(sheet*(.5+.54*billow),max(foot*.93,grain));
    return vec4(mix(powder,vec3(1.),max(.55*foot,grain)),alpha*smoothstep(0.,.02,y)
        *(1.-smoothstep(.976,1.,y))*smoothstep(0.,.06,min(uv.x,1.-uv.x)));
}

vec4 cascade(vec2 uv) {
    // Compress the vertical texture coordinate as the flow accelerates.
    float y = uv.y;
    float t = clock*(molten ? .34 : sand ? .54 : .92);
    vec2 flow = vec2(uv.x,sqrt(.06+y)-t);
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
    float fog = noise_at(uv*vec2(12.,27.)+vec2(curls,t*2.4));
    float spray = smoothstep(.76,.98,y+.11*(fog-.5))* (1.-smoothstep(.28,.48,edge));
    float foam = min(1.,spray*(.74+.65*fog)+lip*sheet*(.34+.78*curls));
    vec3 highlight = mix(tint,vec3(1.),sand ? .25 : .78);
    vec3 body = tint*(.29+.54*fall)+highlight*(.41*strands+.34*lace);
    if (molten) {
        highlight = vec3(1.55,.53,.045);
        body = mix(vec3(.25,.009,.004),tint,smoothstep(.17,.6,fall));
        body = mix(body,highlight,strands+.17*lace);
    }
    float alpha = min(.95,sheet*((molten ? .86 : .52)+.41*strands)+foam*.84)
        *smoothstep(.0,.023,y)*(1.-smoothstep(.974,1.,y));
    return vec4(mix(body,highlight,foam),alpha);
}

void fragment() {
    vec4 fall = snow ? avalanche(UV,clock) : cascade(UV);
    ALBEDO = fall.rgb;
    ALPHA = fall.a;
}
