shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform vec3 zenith : source_color;
uniform vec3 dusk : source_color;
uniform vec3 weather;
uniform vec2 pan;
uniform float wind;
uniform float seed_offset;
uniform float open_sky;
uniform float sun_slope;

float vapor(vec2 q) {
    float n = .55*noise_at(q);
    q = mat2(vec2(1.8,1.1),vec2(-1.1,1.8))*q;
    return n+.27*noise_at(q+31.)+.12*noise_at(q*2.18)+.06*noise_at(q*4.72);
}

void fragment() {
    vec2 p = VERTEX.xy*vec2(1.,-1.)/400.+vec2(seed_offset,.5);
    vec3 haze = mix(zenith,dusk,.19+.09*weather.z);
    vec2 clouds = p+pan*.075+vec2(wind,0.);
    float n = vapor(clouds*vec2(3.6,10.));
    float wisp = noise_at((p+pan*.095+vec2(1.6*wind,0.))*vec2(7.,54.));
    float cover = n+.22*weather.x+.11*weather.y+.081*(wisp-.5);
    float belt = smoothstep(-.09,.28,clouds.y);
    float opacity = smoothstep(.44,.61,cover)*(.17+.65*belt);
    float silver = smoothstep(.42,.52,cover)*(1.-smoothstep(.52,.62,cover));
    float lit = clamp(.63+.31*(-sun_slope)+.28*sin(clouds.x*4.),.18,1.);
    vec3 shade = mix(zenith*.43,haze,.24+.61*belt);
    vec3 color = shade*(1.05-.54*smoothstep(.42,.82,cover));
    color += (haze+.12*dusk)*silver*lit*(.7+.65*weather.z);
    // A near and a far ridgeline occlude the lower limb of a setting moon.
    // Their contours have no wind term: clouds can pass across the rock.
    vec2 far_p = p+pan*.115;
    vec2 near_p = p+pan*.16;
    float far_edge = .49-.19*noise_at(vec2(far_p.x*6.,2.))-.048*noise_at(vec2(far_p.x*33.,1.));
    float near_edge = .57-.22*noise_at(vec2(near_p.x*4.2,4.))-.07*noise_at(vec2(near_p.x*18.,4.));
    float far_mask = smoothstep(far_edge,far_edge+.006,far_p.y);
    float near_mask = smoothstep(near_edge,near_edge+.005,near_p.y);
    float glow = .39*exp(-13.*abs(far_p.y-far_edge));
    color = mix(color,haze*1.37,glow);
    color = mix(color,haze*(.81+.22*lit),far_mask);
    color = mix(color,zenith*(.61+.35*n),near_mask);
    opacity = max(opacity,max(glow,max(far_mask,near_mask)));
    // The bank also veils the orbit as the rider enters a cave or reef.
    vec3 interior = zenith*(.49+.54*smoothstep(.02,.65,p.y)+.39*n);
    ALBEDO = mix(interior,color,open_sky);
    ALPHA = mix(1.,opacity,open_sky);
}
