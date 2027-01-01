shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform bool sand;
uniform bool molten;
uniform float clock;
uniform float phase;
uniform float burst;
uniform vec2 rider;
uniform vec2 extent;

// Crossfade two moving currents. Interpolating their speeds before sampling
// stretches the noise into finer lines every second the mission runs.
vec4 gust(float x, float y, float high) {
    x += clock*mix(2.4,-3.7,high);
    float wave = noise_at(vec2(x*.63,y*1.6));
    vec2 flow = vec2(x,y+.19*wave+.07*sin(1.6*x+clock));
    float billow = noise_at(flow*vec2(.92,4.));
    float grit = noise_at(flow*vec2(12.,59.)+billow);
    float stream = smoothstep(.56,.88,noise_at(flow*vec2(3.,27.))+.18*grit);
    // The dense leading tuft runs ahead of a long, tapering dust trail.
    vec2 streak = vec2(mix(-x,x,high)*.82,flow.y*6.);
    vec2 fleck = fract(streak);
    float tail = smoothstep(.1,.8,fleck.x)*(1.-smoothstep(.8,.86,fleck.x));
    float tip = tail*(1.-smoothstep(.01,.09,abs(fleck.y-.22-.56*hash(floor(streak)))));
    float veil = (1.-high)*(.16+.32*billow)+stream*(.59-.19*high)+tip*.79;
    vec3 dust = mix(vec3(.61,.19,.038),vec3(1.3,.82,.34),billow*.72+stream*.54);
    dust = mix(dust,vec3(.61,.94,1.),high);
    return vec4(dust+tip*.38,min(1.,veil));
}

vec4 sand_bands(vec2 uv) {
    float y = uv.y*3.;
    // Bend both wind bands around the board. The lower eddy stays anchored
    // to the deck while the upper, faster current can follow a jump.
    vec2 d = (vec2(uv.x,y)-rider)*extent;
    float wake = 1.-smoothstep(4.,86.,length(d*vec2(.65,1.)));
    y += wake*(.18*sin(d.x*.07-clock*5.)+.32*clamp(d.x/32.,-1.,1.));
    float high = smoothstep(.87,1.13,y);
    float x = uv.x*10.;
    vec4 wind = vec4(0.);
    if (high < 1.) wind += (1.-high)*gust(x,y,0.);
    if (high > 0.) wind += high*gust(x,y,1.);
    float rim = exp(-abs(length(d)-28.)*.12);
    wind.a = min(1.,wind.a+.34*rim)*(1.-smoothstep(1.52,2.97,y))*smoothstep(0.,.045,min(uv.x,1.-uv.x));
    return wind;
}

vec4 plume(vec2 uv) {
    float t = clock*(molten ? .91 : 1.47)+phase;
    float lift = .88+.13*sin(5.4*t)+.08*sin(8.7*t)+.34*sin(PI*burst);
    float y = uv.y/lift;
    // Fast vertical strands break apart as the column slows near its crest.
    vec2 flow = vec2(uv.x,y*(.84+.52*y)-t);
    float swell = noise_at(flow*vec2(8.,4.));
    flow.x += (.03+.13*y)*(swell-.5)+.016*sin(17.*flow.y);
    float ribbon = noise_at(flow*vec2(25.,6.));
    float spray = noise_at(flow*vec2(68.,19.)+swell);
    float heat = .44*swell+.37*ribbon+.19*spray;
    float edge = abs(flow.x-.5);
    float width = .29-.28*y+.14*(heat-.5);
    float height = .36+.53*heat-.73*edge;
    float body = (1.-smoothstep(width-.05,width+.055,edge))*(1.-smoothstep(height-.09,height+.065,y));
    float foam = smoothstep(.51,.79,heat+.16*spray);
    vec3 color;
    float opacity;
    if (molten) {
        float fuel = heat+.23-.72*edge-.33*y;
        color = mix(vec3(.78,.021,.002),vec3(1.7,.26,.006),smoothstep(.24,.55,fuel));
        color += vec3(.72,.82,.23)*smoothstep(.51,.84,fuel);
        opacity = body*(.79+.43*foam);
    } else {
        // Two thinner fans peel out of the main upwelling and curl away.
        float distance_to_fan = abs(edge-(.12+.56*y*y+.026*spray));
        float fan = (1.-smoothstep(.01,.082,distance_to_fan))*(1.-smoothstep(.16,.53,y+.31*(.5-heat)));
        float froth = smoothstep(.57,.96,spray+.22*ribbon)*(1.-smoothstep(.15,.53,edge+y*.43));
        color = mix(vec3(.003,.18,.48),vec3(.026,.83,1.12),smoothstep(.26,.66,heat));
        color = mix(color,vec3(.82,1.25,1.36),max(froth,foam*(.47+.47*fan)));
        opacity = body*(.36+.57*ribbon)+fan*(.32+.51*foam)+.67*froth;
    }
    return vec4(color,min(opacity,1.)*(1.-smoothstep(.86,1.,uv.y))*smoothstep(0.,.08,min(uv.x,1.-uv.x)));
}

void fragment() {
    vec2 uv = vec2(UV.x,1.-UV.y);
    vec4 current = sand ? sand_bands(uv) : plume(uv);
    ALBEDO = current.rgb;
    ALPHA = current.a;
}
