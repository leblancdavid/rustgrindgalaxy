shader_type spatial;
instance uniform float windup = 0.;
instance uniform float pitch = 0.;
instance uniform int aperture_kind = 0;
varying vec3 aperture;

void vertex() {
    aperture = VERTEX;
}

void fragment() {
    vec2 p = aperture.xy*vec2(1.35,1.8);
    // A raider's glass wraps around the nose between the two side lenses.
    if (aperture_kind == 5) {
        p.x = mix(p.x,abs(aperture.z)*1.8,smoothstep(.29,.48,aperture.x));
    }
    vec2 iris = p-vec2(.08,pitch*.24);
    float radius = length(iris*vec2(1.2,.82));
    float lens = 1.-smoothstep(.25,.83,radius);
    float slit = 1.-smoothstep(.055,.19,abs(iris.y));
    float core = 1.-smoothstep(.07,.25+.1*windup,radius);
    float collar = 1.-smoothstep(.02,.09,abs(radius-.42));
    // Keep a common red warning and vary the shape of the illuminated glass.
    // Narrow vertical pupil, expanding coil, rangefinder or three emitters.
    if (aperture_kind == 1) {
        slit = 1.-smoothstep(.05,.21,abs(iris.x)+abs(iris.y)*.14);
        collar = 1.-smoothstep(.04,.14,abs(abs(iris.x)+abs(iris.y)*.48-.41));
    } else if (aperture_kind == 2) {
        slit = 1.-smoothstep(.05,.14,abs(radius-.29-.16*windup));
        collar = 1.-smoothstep(.03,.1,abs(radius-.58));
    } else if (aperture_kind == 3) {
        slit = (1.-smoothstep(.035,.1,min(abs(iris.x),abs(iris.y))))*smoothstep(.21,.33,radius);
        collar = 1.-smoothstep(.036,.095,abs(radius-.38+.11*windup));
    } else if (aperture_kind == 4) {
        vec2 spot = vec2(abs(iris.x+.054)-.36,iris.y);
        slit = 1.-smoothstep(.05,.21,length(spot));
        collar = 1.-smoothstep(.025,.095,abs(radius-.58));
    }
    float glint = 1.-smoothstep(.04,.125,length(p-vec2(-.24,.41)));
    ALBEDO = vec3(.065,.004,.011);
    ROUGHNESS = .19;
    METALLIC = .31;
    EMISSION = vec3(1.65,.018,.045)*(.13+.58*lens+slit+.54*collar)
             + vec3(1.,.37,.12)*(core*1.42+.68*slit+windup*windup*(lens*2.+slit))
             + vec3(1.,.72,.65)*glint;
}
