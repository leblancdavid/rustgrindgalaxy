shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled;
instance uniform float age = 0.;
instance uniform bool dim = false;

float hash(vec2 p) {
    vec3 q = fract(p.xyx*vec3(.1031,.103,.0973));
    q += dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}

float density(vec2 p) {
    vec2 i = floor(p);
    vec2 t = smoothstep(vec2(0.),vec2(1.),fract(p));
    return mix(mix(hash(i),hash(i+vec2(1.,0.)),t.x),
               mix(hash(i+vec2(0.,1.)),hash(i+1.),t.x),t.y);
}

void fragment() {
    vec2 p = UV*2.-1.;
    p.y += age*.27;
    float r = length(p);
    vec2 uv = p/(.23+sqrt(age)) + vec2(3.,age*.8);
    vec2 twist = mat2(vec2(.8,.6),vec2(-.6,.8))*uv;
    float curl = density(uv*3.)*.53+density(twist*7.)*.29+density(uv*15.)*.18;
    float front = .13+.55*(1.-exp(-age*7.));
    float d = r+(curl-.48)*.83-front;
    float smoke = (1.-smoothstep(-.23,.16,d))*smoothstep(-.8,-.36,d);
    float hot = (1.-smoothstep(-.36,.01,d))*(1.-smoothstep(.04,.52,age));
    float coal = smoothstep(.52,.75,curl)*(1.-smoothstep(-.22,.025,d))*(1.-smoothstep(.18,.65,age));
    vec3 soot = mix(vec3(.018,.017,.026),vec3(.22,.17,.15),smoothstep(.27,.73,curl));
    ALBEDO = soot + (vec3(1.,.16,.018)*(hot+coal)+vec3(.82,.51,.13)*hot*hot)*(dim ? .28 : 1.32);
    ALPHA = clamp(.84*smoke+hot+coal,0.,1.)*(1.-smoothstep(.4,1.,age))*(dim ? .65 : 1.)
            *(1.-smoothstep(.82,1.,length(UV*2.-1.)));
}
