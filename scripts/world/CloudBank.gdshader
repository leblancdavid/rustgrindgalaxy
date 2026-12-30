shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform vec3 zenith : source_color;
uniform vec3 dusk : source_color;
uniform vec3 weather;
varying vec2 panorama;
uniform float wind;
uniform float seed_offset;
uniform float open_sky;
uniform float sun_slope;
uniform float night;
uniform vec4 terrain; // Sand, woodland, alpine, mesas
uniform float district;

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
    // Cool shadow slopes and a broken line of sunlit snow high on the range.
    float frost = terrain.z*(1.-smoothstep(.012,.105,drop+.045*(crag-shelf)));
    color = mix(color,haze*vec3(1.12,1.37,1.59),frost*(.21+.63*light));
    color += terrain.x*haze*.12*sin(104.*drop+1.2*crag)*edge;
    return mix(color,haze,.46*mist);
}

// Keep the distant silhouettes tied to the same two ridges through a
// transition. Even the soft contour of a sand sea has a leeward edge.
float profile(float x,float base) {
    float broad = noise_at(vec2(x*3.9,7.));
    float basin = .49-.09*broad-.037*sin(x*11.+broad*2.)-.018*sin(x*21.);
    float forest = .5-.17*broad-.046*noise_at(vec2(x*24.,9.))-.021*noise_at(vec2(x*95.,8.));
    float peak = base-.16*pow(abs(2.*broad-1.),1.35);
    float mesa = .47-.13*smoothstep(.35,.53,broad)-.034*noise_at(vec2(x*33.,2.));
    return base+dot(terrain,vec4(basin,forest,peak,mesa)-base);
}

void vertex() {
    panorama = VERTEX.xy*vec2(1.,-1.)/400.;
}

void fragment() {
    vec2 p = panorama+vec2(seed_offset,.5);
    vec3 haze = mix(zenith,dusk,(.19+.09*weather.z)*(1.-.68*night));
    vec2 clouds = p+vec2(wind,0.);
    float n = vapor(clouds*vec2(3.6,10.));
    float wisp = noise_at((p+vec2(1.6*wind,0.))*vec2(7.,54.));
    float curl = noise_at(clouds*vec2(33.,69.)+n*4.);
    float cover = n+.22*weather.x+.11*weather.y+.081*(wisp-.5)+.04*(curl-.5);
    float belt = smoothstep(-.09,.28,clouds.y);
    float opacity = smoothstep(.43,.65,cover)*(.16+.59*belt);
    float silver = smoothstep(.42,.52,cover)*(1.-smoothstep(.52,.62,cover));
    float lit = clamp(.63+.31*(-sun_slope)+.28*sin(clouds.x*4.),.18,1.);
    vec3 shade = mix(zenith*.43,haze,.24+.61*belt);
    vec3 color = shade*(1.05-.54*smoothstep(.42,.82,cover));
    color += (haze+.12*dusk)*silver*lit*(.7+.65*weather.z);
    // A near and a far ridgeline occlude the lower limb of a setting moon.
    // Their contours have no wind term: clouds can pass across the rock.
    float far_edge = .49-.19*noise_at(vec2(p.x*6.,2.))-.048*noise_at(vec2(p.x*33.,1.));
    float near_edge = .57-.22*noise_at(vec2(p.x*4.2,4.))-.07*noise_at(vec2(p.x*18.,4.));
    far_edge -= .013*noise_at(vec2(p.x*92.,8.));
    near_edge -= .024*noise_at(vec2(p.x*51.,7.))+.008*noise_at(vec2(p.x*114.,4.));
    far_edge = profile(p.x,far_edge)-.046;
    near_edge = profile(p.x+37.,near_edge)+.048*dot(terrain,vec4(1.));
    float block = floor(p.x*16.);
    float tower = hash(vec2(block,1.));
    float side = abs(fract(p.x*16.)-.5);
    float roof = .405-.192*tower;
    if (district > .001) {
        float cap = 1.-smoothstep(.25,.29,side);
        float mast = (1.-smoothstep(.011,.049,side))*step(.68,tower);
        far_edge = mix(far_edge,roof-.023*cap-.046*mast,district);
        near_edge += district*.055;
    }
    float far_mask = smoothstep(far_edge,far_edge+.0026,p.y);
    float near_mask = smoothstep(near_edge,near_edge+.002,p.y);
    float glow = .39*exp(-13.*abs(p.y-far_edge));
    color = mix(color,haze*1.37,glow);
    if (far_mask > 0. && near_mask < 1.) {
        vec3 distant = hillside(p,far_edge,haze*.86,haze*1.16);
        if (district > .001) {
            vec2 pane = vec2(p.x*80.,(p.y-roof)*56.);
            vec2 edge = abs(fract(pane)-.5);
            float windows = (1.-smoothstep(.14,.34,max(edge.x,edge.y*1.5)))
                *smoothstep(.65,.91,hash(floor(pane)))*smoothstep(.0,.018,p.y-roof);
            vec3 facade = haze*(.76+.4*tower-.19*smoothstep(.37,.48,side));
            facade += dusk*(.29*windows+.054*exp(-340.*abs(p.y-roof)));
            distant = mix(distant,facade,district);
        }
        color = mix(color,distant,far_mask);
    }
    if (near_mask > 0.)
        color = mix(color,hillside(p,near_edge,zenith*.84,haze*.87),near_mask);
    opacity = max(opacity,max(glow,max(far_mask,near_mask)));
    // The bank also veils the orbit as the rider enters a cave or reef.
    vec3 interior = zenith*(.49+.54*smoothstep(.02,.65,p.y)+.39*n);
    ALBEDO = mix(interior,color,open_sky);
    ALPHA = mix(1.,opacity,open_sky);
}
