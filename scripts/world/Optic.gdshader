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
    // A polished outer lens sits above the tracking aperture. The two
    // reflections stay on the glass as the iris follows the rider.
    float aa = clamp(.54*fwidth(radius),.012,.17);
    float focus = 1.-smoothstep(.018-aa,.018+aa,abs(radius-.551));
    float bezel = smoothstep(.49,.72,radius);
    float glint = 1.-smoothstep(.025,.092+aa,length((p-vec2(-.24,.41))*vec2(.76,1.36)));
    glint += .68*(1.-smoothstep(.012,.049+aa,length(p-vec2(-.39,.33))));
    float bounce = (1.-smoothstep(.01,.074+aa,abs(p.y+.41-.24*p.x*p.x)))*(1.-bezel);
    ALBEDO = mix(vec3(.071,.006,.012),vec3(.012,.005,.015),bezel);
    ROUGHNESS = .16;
    METALLIC = .31;
    EMISSION = vec3(1.65,.018,.045)*(.07+.48*lens+slit+.72*collar+.17*focus)
             + vec3(1.,.37,.12)*(core*1.42+.68*slit+windup*windup*(lens*2.+slit))
             + vec3(1.,.72,.65)*glint + vec3(.42,.074,.09)*bounce;
}
