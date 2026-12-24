shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform vec3 zenith : source_color;
uniform vec3 dusk : source_color;
uniform vec3 weather; // overcast, mist, sunlight
uniform vec2 travel;
uniform float open_sky;
uniform float polar;
uniform bool orbital = false;
uniform sampler2D nebula_map : source_color, filter_linear, repeat_enable;

float billows(vec2 p) {
    float n = noise_at(p)*.57;
    p = mat2(vec2(1.8,1.1),vec2(-1.1,1.8))*p;
    n += .27*noise_at(p+31.);
    n += .12*noise_at(p*2.18);
    return n+.04*noise_at(p*4.72);
}

void fragment() {
    vec2 uv = SCREEN_UV;
    vec2 p = vec2((uv.x-.5)*VIEWPORT_SIZE.x/VIEWPORT_SIZE.y,uv.y);
    p.x += travel.x;
    float light = smoothstep(.02,.65,p.y);
    vec3 stars = texture(nebula_map,vec2(p.x*.34+.35,p.y*.86+.19)).rgb;
    vec3 horizon = mix(zenith,dusk,.19+.09*weather.z);
    vec3 color = mix(zenith*.32,horizon*1.32,light);
    // A tilted band of dust, with a second, finer filament at its lit edge.
    vec2 band = vec2(p.x,p.y+.24*sin(1.8*p.x)+.04);
    float dust = billows(band*vec2(3.,9.));
    float stripe = 1.-smoothstep(.02,.31,abs(band.y-.15+.19*(dust-.5)));
    color += (zenith+.1*dusk)*stripe*smoothstep(.29,.77,dust)*.88;
    color += dusk*.08*stripe*smoothstep(.57,.64,dust);
    color += stars*(.52+.09*weather.z)*(1.-.61*weather.x);
    if (polar > .001) {
        float fold = .13*sin(4.3*p.x)+.034*sin(16.*p.x)+dust*.08;
        float curtain = p.y - .21 - fold;
        float strands = noise_at(vec2(p.x*118.+p.y*14.,1.));
        vec3 ice = mix(vec3(.25,.12,.83),vec3(.055,.92,.62),smoothstep(-.13,0.,curtain));
        color += ice*polar*(1.-.68*weather.x)*(.16+.27*strands)
            *smoothstep(-.22,0.,curtain)*(1.-smoothstep(.0,.034,curtain));
    }
    // Cloud banks drift more slowly than the weather in front of the mountains.
    vec2 cloud = vec2((p.x+travel.y)*3.4,p.y*10.);
    float n = billows(cloud);
    float cover = n + .21*weather.x + .12*weather.y;
    float shape = smoothstep(.46,.61,cover)*smoothstep(.01,.33,p.y);
    float silver = smoothstep(.43,.53,cover)*(1.-smoothstep(.53,.59,cover));
    vec3 shade = mix(zenith*.5,horizon,.68*light);
    color = mix(color,shade,shape*.8);
    color += (horizon+.12*dusk)*silver*.37*light;
    // Two independent ridgelines leave a luminous break at the horizon.
    float far_edge = .49-.19*noise_at(vec2(p.x*6.,2.))-.048*noise_at(vec2(p.x*33.,1.));
    float near_edge = .56-.22*noise_at(vec2(p.x*4.2,4.))-.07*noise_at(vec2(p.x*18.,4.));
    color += (horizon+.11*dusk)*.23*exp(-12.*abs(p.y-far_edge));
    color = mix(color,horizon*(.68+.38*dust),smoothstep(far_edge,far_edge+.006,p.y));
    color = mix(color,zenith*(.59+.27*n),smoothstep(near_edge,near_edge+.005,p.y));
    if (orbital) {
        float nebula = billows(vec2(p.x*2.7,(p.y+p.x*.29)*6.));
        float cloud_light = smoothstep(.24,.82,nebula+.19*stripe);
        color = zenith*(.39+2.*cloud_light)+dusk*cloud_light*cloud_light*(.19+.56*dust);
        color = color*.59 + stars*.86;
    }
    ALBEDO = mix(zenith*(.47+.78*light+.25*dust),color,open_sky);
}
