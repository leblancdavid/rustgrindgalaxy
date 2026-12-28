shader_type spatial;
render_mode unshaded, fog_disabled;
#include "res://scripts/world/RingDust.gdshaderinc"
#include "res://scripts/world/ValueNoise.gdshaderinc"
uniform vec3 sunlit : source_color;
uniform vec3 night : source_color;
uniform vec3 sun_dir;
uniform vec3 ring_normal = vec3(0.);
uniform vec4 craters[16];
uniform vec2 terrain_offset;
varying vec3 sphere;

void vertex() {
    sphere = NORMAL;
}

vec3 moon(vec3 point) {
    vec2 uv = point.xy/(1.28+point.z)+terrain_offset;
    float cliffs = noise_at(uv*6.)*.56+noise_at(uv*16.)*.28+noise_at(uv*51.)*.16;
    float grit = noise_at(uv*112.);
    float floor_tint = .38+.31*smoothstep(.39,.58,cliffs)+.14*grit;
    vec3 n = point;
    for (int i=0;i<16;i++) {
        vec3 delta = point-craters[i].xyz;
        float radius = length(delta)/craters[i].w+.065*(grit-.5);
        if (radius > 1.5) continue;
        float bowl = smoothstep(.22,.86,radius)*(1.-smoothstep(.86,1.02,radius));
        float lip = smoothstep(.94,1.05,radius)*(1.-smoothstep(1.05,1.47,radius));
        n += (.44*lip-.78*bowl)*delta/craters[i].w;
        floor_tint *= .67+.33*smoothstep(.6,.94,radius)+.24*lip;
    }
    float light = max(0.,dot(normalize(n),sun_dir));
    return mix(night*.48,sunlit,floor_tint*(.09+.84*light));
}

vec3 giant(vec3 point, float day) {
    vec3 n = point;
    n.y = dot(point,ring_normal);
    float ring_shadow = 0.;
    float elevation = dot(ring_normal,sun_dir);
    if (abs(elevation) > .001) {
        float t = -dot(point,ring_normal)/elevation;
        float r = length(point+t*sun_dir);
        if (t > 0.) ring_shadow = ring_dust(r,.026+.014*t);
    }
    // Vary the storm latitude and wind field by destination. Curving cloud
    // filaments wrap around the storm and compress toward the limb.
    vec2 flow = n.xy/(1.+.42*point.z)+terrain_offset;
    float eddy = noise_at(flow*vec2(6.,15.))-.5;
    float wisps = noise_at(flow*vec2(14.,58.)+eddy*2.);
    vec2 storm = (n.xy-vec2(-.31,.23+.13*sin(terrain_offset.x)))*vec2(1.,2.2);
    float vortex = length(storm);
    float latitude = n.y + .025*sin(8.*n.x+4.*n.y)
                     + .014*sin(23.*n.x+11.*n.y) + .14*exp(-19.*vortex*vortex)
                     + .039*eddy+.009*(wisps-.5);
    float bands = .54 + .15*sin(latitude*18.) + .08*sin(latitude*53.)
                  + .12*smoothstep(.55,.85,sin(latitude*31.));
    bands += .065*sin(98.*latitude+sin(n.x*17.)) + .19*exp(-7.*vortex)*cos(54.*vortex);
    float light = day*(1.-.71*ring_shadow);
    float thread = noise_at(vec2(flow.x*33.+eddy,latitude*115.+1.75*wisps));
    float foam = smoothstep(.57,.92,wisps+.18*(thread-.5))*smoothstep(.42,.72,bands);
    bands += .105*(thread-.5)+.08*foam;
    vec3 clouds = mix(sunlit*vec3(.74,.51,.58),sunlit,clamp(bands,0.,1.));
    clouds = mix(clouds,vec3(1.,.9,.77),.24*foam+.09*smoothstep(.67,.8,bands));
    return mix(night*(.39+.52*bands),clouds,clamp(bands*light*1.12,0.,1.));
}

void fragment() {
    vec3 point = normalize(sphere);
    float day = smoothstep(-.16,.96,dot(point,sun_dir));
    float limb = pow(1.-clamp(normalize(NORMAL).z,0.,1.),3.);
    vec3 surface;
    if (dot(ring_normal,ring_normal)>.5) surface = giant(point,day);
    else surface = moon(point);
    ALBEDO = surface + limb*(sunlit+.11)*(.07+.68*day)
             + vec3(.14,.24,.32)*limb*limb*(.34+day);
}
