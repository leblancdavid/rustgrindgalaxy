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

// Slant the gullies away from the skyline, then lose their lower slopes
// in haze. All samples use the ridge's own parallax, independent of wind.
vec3 hillside(vec2 p, float height, vec3 rock, vec3 haze) {
    float drop = max(p.y-height,0.);
    float crag = noise_at(vec2(p.x*24.+p.y*12.,p.y*5.));
    float shelf = noise_at(p*vec2(59.,22.)+crag*1.9);
    float light = smoothstep(.24,.76,crag+.32*(shelf-.5)-.12*sun_slope);
    float mist = smoothstep(.018,.32,drop+.06*shelf);
    float edge = (1.-smoothstep(.0,.036,drop))*(.32+.68*light);
    vec3 color = rock*(.71+.38*light+.14*shelf);
    color += haze*(.18*edge+.09*light*light);
    return mix(color,haze,.46*mist);
}

void fragment() {
    vec2 p = VERTEX.xy*vec2(1.,-1.)/400.+vec2(seed_offset,.5);
    vec3 haze = mix(zenith,dusk,.19+.09*weather.z);
    vec2 clouds = p+pan*.075+vec2(wind,0.);
    float n = vapor(clouds*vec2(3.6,10.));
    float wisp = noise_at((p+pan*.095+vec2(1.6*wind,0.))*vec2(7.,54.));
    float curl = noise_at(clouds*vec2(33.,69.)+n*4.);
    float cover = n+.22*weather.x+.11*weather.y+.081*(wisp-.5)+.04*(curl-.5);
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
    far_edge -= .013*noise_at(vec2(far_p.x*92.,8.));
    near_edge -= .024*noise_at(vec2(near_p.x*51.,7.))+.008*noise_at(vec2(near_p.x*114.,4.));
    float far_mask = smoothstep(far_edge,far_edge+.0026,far_p.y);
    float near_mask = smoothstep(near_edge,near_edge+.002,near_p.y);
    float glow = .39*exp(-13.*abs(far_p.y-far_edge));
    color = mix(color,haze*1.37,glow);
    if (far_mask > 0. && near_mask < 1.)
        color = mix(color,hillside(far_p,far_edge,haze*.86,haze*1.16),far_mask);
    if (near_mask > 0.)
        color = mix(color,hillside(near_p,near_edge,zenith*.84,haze*.87),near_mask);
    opacity = max(opacity,max(glow,max(far_mask,near_mask)));
    // The bank also veils the orbit as the rider enters a cave or reef.
    vec3 interior = zenith*(.49+.54*smoothstep(.02,.65,p.y)+.39*n);
    ALBEDO = mix(interior,color,open_sky);
    ALPHA = mix(1.,opacity,open_sky);
}
