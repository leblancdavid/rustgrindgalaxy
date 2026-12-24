shader_type spatial;
render_mode unshaded;
#include "res://scripts/world/RingDust.gdshaderinc"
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

float rock_hash(vec2 p) {
    vec3 q = fract(p.xyx*vec3(.1031,.103,.0973));
    q += dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}

float rock_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 t = smoothstep(vec2(0.),vec2(1.),fract(p));
    return mix(mix(rock_hash(i),rock_hash(i+vec2(1.,0.)),t.x),
               mix(rock_hash(i+vec2(0.,1.)),rock_hash(i+1.),t.x),t.y);
}

vec3 moon(vec3 point) {
    vec2 uv = point.xy/(1.28+point.z)+terrain_offset;
    float cliffs = rock_noise(uv*6.)*.56+rock_noise(uv*16.)*.28+rock_noise(uv*51.)*.16;
    float grit = rock_noise(uv*112.);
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
    vec2 storm = (n.xy-vec2(-.31,.23))*vec2(1.,2.2);
    float vortex = length(storm);
    float latitude = n.y + .025*sin(8.*n.x+4.*n.y)
                     + .014*sin(23.*n.x+11.*n.y) + .14*exp(-19.*vortex*vortex);
    float bands = .54 + .15*sin(latitude*18.) + .08*sin(latitude*53.)
                  + .12*smoothstep(.55,.85,sin(latitude*31.));
    bands += .065*sin(98.*latitude+sin(n.x*17.)) + .19*exp(-7.*vortex)*cos(54.*vortex);
    float light = day*(1.-.63*ring_shadow);
    return mix(night*(.39+.52*bands),sunlit,bands*light*.92);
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
