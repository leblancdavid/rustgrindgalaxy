shader_type spatial;
render_mode unshaded;
uniform vec3 sunlit : source_color;
uniform vec3 night : source_color;

void fragment() {
    vec3 n = normalize(NORMAL);
    float latitude = n.y + .23*n.x + .025*sin(8.*n.x+4.*n.y);
    float bands = .54 + .15*sin(latitude*18.) + .08*sin(latitude*53.)
                  + .12*smoothstep(.55,.85,sin(latitude*31.));
    float day = smoothstep(-.45,.88,dot(n,normalize(vec3(-.8,.74,.22))));
    float limb = pow(1.-clamp(n.z,0.,1.),3.);
    ALBEDO = mix(night,sunlit,bands*day*.8) + limb*(sunlit+.15)*(.18+.6*day);
}
