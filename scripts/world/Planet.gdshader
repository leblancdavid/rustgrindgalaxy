shader_type spatial;
render_mode unshaded;
uniform vec3 sunlit : source_color;
uniform vec3 night : source_color;

void fragment() {
    vec3 n = normalize(NORMAL);
    vec2 storm = (n.xy-vec2(-.31,.23))*vec2(1.,2.2);
    float vortex = length(storm);
    float latitude = n.y + .23*n.x + .025*sin(8.*n.x+4.*n.y)
                     + .014*sin(23.*n.x+11.*n.y) + .14*exp(-19.*vortex*vortex);
    float bands = .54 + .15*sin(latitude*18.) + .08*sin(latitude*53.)
                  + .12*smoothstep(.55,.85,sin(latitude*31.));
    bands += .065*sin(98.*latitude+sin(n.x*17.)) + .19*exp(-7.*vortex)*cos(54.*vortex);
    float day = smoothstep(-.34,.84,dot(n,normalize(vec3(-.8,.74,.22))));
    float limb = pow(1.-clamp(n.z,0.,1.),3.);
    ALBEDO = mix(night,sunlit,bands*day*.86) + limb*(sunlit+.15)*(.18+.6*day)
             + vec3(.14,.24,.32)*limb*limb;
}
