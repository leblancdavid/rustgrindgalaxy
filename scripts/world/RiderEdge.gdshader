shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, fog_disabled;

// Only the boss wears this overlay. Opaque depth already clips it against
// visible parts of the rider. Test the joint depth too, especially for the
// translucent board and the gaps between the arms.
uniform vec3 joints[15];
uniform float distance_to_plane;
uniform bool board;
uniform bool dim;

float span(vec3 p, int a, int b, float radius) {
    vec3 axis = joints[b] - joints[a];
    float t = clamp(dot(p.xy-joints[a].xy,axis.xy)/max(.001,dot(axis.xy,axis.xy)),0.,1.);
    vec3 delta = p - (joints[a]+t*axis);
    return delta.z > 0. ? length(delta.xy)-radius : 100.;
}

void fragment() {
    vec3 p = vec3(VERTEX.xy * (distance_to_plane / -VERTEX.z), VERTEX.z);
    float aa = max(.25,fwidth(p.x)*.65);
    float suit = min(span(p,0,1,7.6), span(p,2,3,7.7));
    suit = min(suit,span(p,4,5,5.3));
    for (int i=6;i<12;i+=3) {
        suit = min(suit,min(span(p,i,i+1,3.9),span(p,i+1,i+2,3.5)));
    }
    float deck = board ? min(span(p,12,13,1.8),span(p,13,14,1.8)) : 100.;
    float edge = min(abs(suit),abs(deck));
    float line = 1.-smoothstep(.64-aa,.64+aa,edge);
    float rim = 1.-smoothstep(1.55-aa,1.55+aa,edge);
    ALBEDO = mix(vec3(.002,.021,.056),vec3(.36,.86,1.)*(dim ? .79 : 1.25),line);
    ALPHA = max(min(suit,deck)<0. ? .38 : 0.,rim*.98);
}
