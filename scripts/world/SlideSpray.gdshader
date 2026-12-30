shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform bool snow;
uniform float sweep;
uniform float amount;
uniform float direction;
varying float age;
varying float seed;
varying float flake;

void vertex() {
    float i = float(INSTANCE_ID);
    seed = hash(vec2(i,11.));
    float a = hash(vec2(i,7.));
    float b = hash(vec2(i,4.));
    age = fract(seed+sweep*(1.48+b*.68));
    flake = step(24.,i);
    vec3 p;
    float size;
    if (flake>.5) {
        p = vec3((b-.45)*(58.+125.*age),7.+4.*age*(1.-age)*(23.+62.*a),11.+6.*seed);
        size = 1.+2.7*b;
    } else {
        p = vec3(55.*(a-.55)+age*(64.+64.*b),8.+age*(11.+58.*a),-14.-8.*seed);
        size = (14.+17.*b)*(1.+.62*age);
    }
    p.x *= direction;
    VERTEX = p+vec3(VERTEX.xy*size,0.);
}

void fragment() {
    vec2 p = UV*2.-1.;
    float billow = noise_at(p*3.+seed*32.+vec2(0.,age*2.));
    float body = 1.-smoothstep(.18,.97,length(p)+(.5-billow)*.56);
    float fade = smoothstep(0.,.1,age)*(1.-smoothstep(.5,1.,age));
    ALBEDO = snow ? mix(vec3(.24,.49,.81),vec3(1.,1.16,1.24),billow+.37*flake)
                  : mix(vec3(.24,.076,.037),vec3(.93,.57,.28),billow);
    ALPHA = amount*body*fade*(snow ? .83 : .54);
}
