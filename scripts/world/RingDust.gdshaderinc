// Radius in planet radii. Share gaps between the visible rings and their shadow.
float ring_dust(float r, float blur) {
    vec3 enter = smoothstep(vec3(1.15,1.29,1.65)-blur,vec3(1.15,1.29,1.65)+blur,vec3(r));
    vec3 leave = smoothstep(vec3(1.25,1.59,1.73)-blur,vec3(1.25,1.59,1.73)+blur,vec3(r));
    float depth = dot(enter-leave,vec3(.52,.94,.74));
    float gap = 1.-smoothstep(.004-blur,.014+blur,abs(r-1.48));
    float outer = 1.-smoothstep(.001-blur,.006+blur,abs(r-1.55));
    return depth*(1.-.84*gap-.57*outer);
}
