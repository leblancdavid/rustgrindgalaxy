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
    vec2 fray = texture(flow_map,uv*3.13+curl*.19-vec2(0.,age*.24)).rg;
    float billow = dot(fold,vec2(.59,.13))+dot(curl,vec2(.14,.06))+.08*fray.r;
    float r = length(p);
    float d = .68-r+(billow-.46)*1.56-(.32+.53*fray.g)*age*age;
    float density = smoothstep(-.14,.13,d)*(1.-smoothstep(.73,1.,r));
    float rim = smoothstep(-.09,.06,d)*(1.-smoothstep(.06,.2,d));
    float bright = smoothstep(.35,.67,billow+.19*curl.g+.15*fray.g-.16);
    vec3 base = COLOR.rgb*COLOR.rgb;
    vec3 soot = base*(.25+.81*bright+.28*rim);
    float heat = UV2.y<0. ? (1.-smoothstep(.04,.53,age)) : 0.;
    float coal = smoothstep(.46,.73,.68*curl.g+.32*fray.r);
    vec3 ember = vec3(1.,.19,.023)*heat*(.07+.28*rim+.74*coal*(.31+rim));
    ALBEDO = soot;
    // The cards rotate in the XY plane; transform the puff normal with
    // them so a track lamp always lights its near side.
    vec2 slope = .73*p+.71*(curl-.47)+.38*(fray-.48);
    NORMAL = normalize(TANGENT*slope.x-BINORMAL*slope.y+NORMAL*.89);
    EMISSION = soot*(dim ? .15 : .31) + ember*(dim ? .08 : .82);
    ALPHA = COLOR.a*density*(.61+.34*bright)*(1.-smoothstep(.36,1.,age));
}
