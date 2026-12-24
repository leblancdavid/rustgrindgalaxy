shader_type spatial;
instance uniform float windup = 0.;
instance uniform float pitch = 0.;
varying vec2 aperture;

void vertex() {
    aperture = VERTEX.xy;
}

void fragment() {
    vec2 p = aperture*vec2(1.35,1.8);
    vec2 iris = p-vec2(.08,pitch*.24);
    float radius = length(iris*vec2(1.2,.82));
    float lens = 1.-smoothstep(.25,.83,radius);
    float slit = 1.-smoothstep(.055,.19,abs(iris.y));
    float core = 1.-smoothstep(.07,.25+.1*windup,radius);
    float collar = 1.-smoothstep(.02,.09,abs(radius-.42));
    float glint = 1.-smoothstep(.04,.125,length(p-vec2(-.24,.41)));
    ALBEDO = vec3(.065,.004,.011);
    ROUGHNESS = .19;
    METALLIC = .31;
    EMISSION = vec3(1.65,.018,.045)*(.21+.65*lens+slit+.54*collar)
             + vec3(1.,.37,.12)*(core*1.68+windup*windup*(lens*2.+slit))
             + vec3(1.,.72,.65)*glint;
}
