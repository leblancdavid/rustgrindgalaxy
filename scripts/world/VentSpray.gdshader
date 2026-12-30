shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform bool molten;
uniform float clock;
uniform float phase;
uniform float burst;
uniform vec2 contact;
uniform vec2 rider;

varying float age;
varying float seed;
varying float kind;

// All trajectories are local to one vent. The ride clock stops on pause and
// stays at zero for reduced motion, leaving a full column visible on approach.
void vertex() {
    float id = float(INSTANCE_ID);
    vec2 key = vec2(id,phase);
    seed = hash(key);
    float a = hash(key+15.);
    float b = hash(key+91.);
    float side = mod(id,2.)*2.-1.;
    vec2 pos;
    vec2 shape = VERTEX.xy;
    if (id < 64.) {
        // Bubbles rise out of the top of the view. Larger pockets of gas
        // weave more slowly and swell on their way to the ceiling.
        bool smoke = molten && id < 26.;
        kind = smoke ? 1. : molten ? 2. : 0.;
        age = fract(seed+clock*(molten ? .45+.42*a : .29+.30*a));
        float wobble = sin(age*(11.+14.*b)+id);
        pos.x = side*(5.+a*(30.+56.*age))+(6.+11.*age)*wobble;
        pos.y = age*(molten ? 273. : 470.);
        if (smoke) {
            // A narrow hot plume mushrooms and drifts downwind as it cools.
            pos.y = 65.+232.*age;
            pos.x = pos.x*.56+age*age*76.;
            shape *= (24.+23.*b)*(1.+.82*age);
        } else if (molten) {
            shape *= vec2(.84+1.5*b,1.8+3.*b);
        } else {
            vec2 away = pos-rider;
            float wake = 1.-smoothstep(0.,102.,length(away));
            pos += (away*.85+vec2(side*9.,14.))*wake;
            shape *= (1.25+4.25*b*b)*(1.+.72*age)*vec2(1.06+.08*wobble,1.-.08*wobble);
        }
    } else {
        // Free droplets follow parabolas. Stretch along the tangent, then
        // round off at the peak. The last 32 fire once from under the board.
        bool hit = id>=112.;
        kind = 3.;
        age = hit ? 1.-burst : fract(seed+clock*(.88+.71*b));
        float height = hit ? 26.+62.*b : (molten ? 177. : 114.)*(.2+.83*b);
        float span = side*(hit ? 35.+74.*a : 43.+92.*a);
        pos = hit ? contact : vec2(side*(6.+17.*seed),1.);
        pos += vec2(span*age,4.*height*age*(1.-age));
        vec2 tangent = vec2(span,4.*height*(1.-2.*age));
        vec2 axis = normalize(tangent);
        shape *= vec2(1.,1.+length(tangent)*.0046)*(.9+1.9*seed);
        if (molten) shape *= 1.+.82*seed*seed;
        shape = mat2(vec2(axis.y,-axis.x),axis)*shape;
        if (hit && burst<=0.) shape = vec2(0.);
    }
    VERTEX = vec3(pos+shape,seed*5.);
}

void fragment() {
    vec2 p = 2.*UV-1.;
    float d = length(p);
    float fade = smoothstep(0.,.08,age)*(1.-smoothstep(.74,1.,age));
    if (kind < .5) {
        float rim = 1.-smoothstep(.045,.23,abs(d-.79));
        float glint = 1.-smoothstep(.07,.29,length(p+vec2(.32,.5)));
        float pool = 1.-smoothstep(.47,.86,d);
        ALBEDO = mix(vec3(.026,.37,.66),vec3(.79,1.26,1.42),.46*rim+glint);
        ALPHA = fade*min(1.,.15*pool+rim*(.51-.29*p.y)+glint);
    } else if (kind < 1.5) {
        vec2 flow = p*2.6+seed*23.+vec2(-age,age*3.);
        float cloud = .63*noise_at(flow)+.37*noise_at(flow*2.8);
        float soot = 1.-smoothstep(.25,.8,d+.77*(.5-cloud));
        vec3 ash = mix(vec3(.008,.006,.014),vec3(.14,.125,.15),cloud*cloud);
        ALBEDO = ash+vec3(.8,.14,.018)*(1.-smoothstep(.04,.37,age-.14*p.y))*cloud;
        ALPHA = fade*.78*soot;
    } else {
        float core = 1.-smoothstep(.21,.91,d);
        vec3 hot = mix(vec3(1.08,.024,.002),vec3(1.96,.78,.09),core);
        vec3 cool = mix(vec3(.06,.64,.95),vec3(.81,1.28,1.46),core);
        ALBEDO = molten ? hot : cool;
        ALPHA = fade*(1.-smoothstep(.61,1.,d));
    }
}
