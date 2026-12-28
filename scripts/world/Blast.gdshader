shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled;
instance uniform float age = 0.;
instance uniform bool dim = false;
instance uniform vec4 plasma : source_color = vec4(1.,.55,.2,1.);
uniform sampler2D flow_map : repeat_enable, filter_linear_mipmap;
varying vec2 shift;

void vertex() {
    shift = fract(MODEL_MATRIX[3].xy*vec2(.147,.081));
}

void fragment() {
    vec2 p = UV*2.-1.;
    p.y += age*.31;
    float r = length(p);
    float expansion = 1.-exp(-age*8.);
    vec2 uv = p/(.86+1.35*expansion)+shift+vec2(0.,age*.22);
    vec2 fold = texture(flow_map,uv).rg;
    vec2 fine = texture(flow_map,uv*1.93+fold*.2-vec2(age*.24,0.)).rg;
    float curl = dot(fold,vec2(.55,.15))+dot(fine,vec2(.21,.09));
    float angle = atan(p.y,p.x+.00001);
    float rays = pow(abs(sin(angle*7.+sin(angle*5.)+shift.x*6.)),14.);
    float kick = 1.-smoothstep(.05,.32,age);
    float front = .11+.51*expansion;
    float d = front-r+(curl-.46)*1.32+kick*rays*.22;
    float body = smoothstep(-.1,.055,d);
    float fire = smoothstep(.01,.19,d-.52*age+.43*(fine.g-.42));
    float heat = (1.-smoothstep(.09,.55,age))*fire;
    float core = (1.-smoothstep(.12,.37,r-.15*curl))*kick;
    float coal = smoothstep(.6,.77,fine.g)*smoothstep(.08,.25,d)*(1.-smoothstep(.31,.8,age));
    vec3 ash = mix(vec3(.024,.021,.037),vec3(.24,.18,.19),smoothstep(.39,.64,curl));
    vec3 flame = mix(vec3(1.3,.078,.009),vec3(2.1,.73,.072),smoothstep(.36,.67,curl));
    flame = mix(flame,plasma.rgb*(1.1+curl),.44+.54*plasma.b);
    // A thin pressure front outruns the hot core and breaks into scallops.
    float rim = abs(length(UV*2.-1.)-.18-.73*expansion+.027*(fine.r-.5));
    float arc = (1.-smoothstep(.005,.028,rim))*kick*smoothstep(.2,.58,fold.g);
    vec3 hot = flame*heat + vec3(1.3,.13,.018)*coal + vec3(1.85,1.6,.72)*core + plasma.rgb*2.*arc;
    ALBEDO = ash + hot*(dim ? .18 : 1.);
    ALPHA = clamp(body*(.81+heat+coal)+arc,0.,1.)*(1.-smoothstep(.43,1.,age))
            *(dim ? .62 : 1.)*(1.-smoothstep(.88,1.,length(UV*2.-1.)));
}
