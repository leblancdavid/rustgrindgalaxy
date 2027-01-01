shader_type spatial;
render_mode unshaded, shadows_disabled;
varying vec3 globe;

void vertex() {
    globe = NORMAL;
}

void fragment() {
    vec3 p = normalize(globe);
    float longitude = atan(p.z,p.x);
    vec2 cells = vec2(longitude*1.90986,p.y*4.);
    vec2 edge = abs(fract(cells+.5)-.5);
    // Measure the pixel footprint on the sphere, across the longitude seam.
    float pixel = clamp(length(fwidth(p)),.006,.16);
    vec2 width = min(vec2(.2),pixel*vec2(1.2,2.4));
    vec2 line = 1.-smoothstep(vec2(.0),width+.018,edge);
    float grid = max(line.x*smoothstep(.15,.47,length(p.xz)),line.y);
    float land = sin(8.*p.x+3.*p.y)+cos(7.*p.z-4.*p.y)+.48*sin(16.*p.y+8.*p.x)
            +.21*sin(24.*p.z-13.*p.x+11.*p.y)-.49;
    float coast = 1.-smoothstep(.05,.12+pixel*4.,abs(land));
    float rim = pow(1.-clamp(dot(normalize(NORMAL),VIEW),0.,1.),2.);
    float day = smoothstep(-.8,.84,dot(NORMAL,vec3(-.65,.71,.24)));
    vec3 water = mix(vec3(.004,.02,.093),vec3(.006,.13,.32),day);
    vec3 terrain = mix(vec3(.01,.25,.34),vec3(.058,.72,.6),day);
    ALBEDO = mix(water,terrain,smoothstep(-pixel,pixel,land))
            +vec3(.15,.57,.51)*coast+vec3(.04,.37,.59)*grid+vec3(.21,1.1,1.6)*rim;
}
