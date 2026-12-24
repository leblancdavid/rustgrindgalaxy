shader_type spatial;
render_mode unshaded, shadows_disabled;
varying vec3 globe;

void vertex() {
    globe = NORMAL;
}

void fragment() {
    vec3 p = normalize(globe);
    float longitude = atan(p.z,p.x);
    vec2 cells = vec2(longitude*2.54648,p.y*5.);
    vec2 edge = abs(fract(cells+.5)-.5);
    vec2 line = 1.-smoothstep(vec2(.01),vec2(.02)+fwidth(cells),edge);
    float grid = max(line.x,line.y);
    float land = sin(8.*p.x+3.*p.y)+cos(7.*p.z-4.*p.y)+.48*sin(16.*p.y+8.*p.x);
    float rim = pow(1.-clamp(NORMAL.z,0.,1.),2.);
    ALBEDO = vec3(.003,.04,.11)+vec3(.02,.56,.69)*smoothstep(.4,.67,land)
            +vec3(.06,.62,.83)*grid+vec3(.2,.82,1.)*rim;
}
