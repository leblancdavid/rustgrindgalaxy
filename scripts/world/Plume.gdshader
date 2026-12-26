shader_type spatial;
render_mode depth_draw_never, cull_disabled, specular_disabled, shadows_disabled;
uniform sampler2D flow_map : repeat_enable, filter_linear_mipmap;
uniform bool dim;

void fragment() {
    vec2 p = vec2(UV.x*2.-1.,UV.y);
    float age = UV2.x;
    float seed = abs(UV2.y);
    // Advect the small curls through slower, larger folds. The last thin
    // wisps break open on the inside instead of fading as an entire disc.
    vec2 uv = p*.34+vec2(seed,age*.16);
    vec2 fold = texture(flow_map,uv).rg;
    vec2 curl = texture(flow_map,uv*1.83+vec2(age*.13,seed)+.18*fold).rg;
    float billow = dot(fold,vec2(.66,.13))+dot(curl,vec2(.15,.06));
    float r = length(p);
    float d = .65-r+(billow-.46)*1.56-.55*age*age;
    float density = smoothstep(-.14,.13,d)*(1.-smoothstep(.73,1.,r));
    float rim = smoothstep(-.09,.06,d)*(1.-smoothstep(.06,.2,d));
    float bright = smoothstep(.37,.65,billow+.15*curl.g-.07);
    vec3 base = COLOR.rgb*COLOR.rgb;
    vec3 soot = base*(.3+.95*bright+.31*rim);
    float heat = UV2.y<0. ? (1.-smoothstep(.06,.53,age)) : 0.;
    vec3 ember = vec3(1.,.22,.034)*heat*(.13+.64*rim+.26*bright);
    ALBEDO = soot;
    NORMAL = normalize(vec3(p.x,-p.y+.3,.84));
    EMISSION = soot*(dim ? .18 : .36) + ember*(dim ? .11 : .87);
    ALPHA = COLOR.a*density*(.66+.31*bright)*(1.-smoothstep(.36,1.,age));
}
