shader_type spatial;
instance uniform float windup = 0.;
varying vec2 aperture;

void vertex() {
    aperture = VERTEX.xy;
}

void fragment() {
    vec2 p = aperture*vec2(1.35,1.8);
    float lens = 1.-smoothstep(.22,.94,length(p));
    float slit = 1.-smoothstep(.055,.26,abs(p.y));
    float core = pow(max(0.,1.-length(p)),3.);
    ALBEDO = vec3(.17,.004,.011);
    ROUGHNESS = .19;
    METALLIC = .31;
    EMISSION = vec3(1.8,.03,.08)*(.56+lens+.85*slit)
             + vec3(1.,.45,.17)*(core*1.25+windup*windup*(lens*2.+slit));
}
