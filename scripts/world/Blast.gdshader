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
    vec2 origin = UV*2.-1.;
    vec2 p = origin+vec2(0.,age*.31);
    float r = length(p);
    float expansion = 1.-exp(-age*8.);
    vec2 uv = p/(.86+1.35*expansion)+shift+vec2(0.,age*.22);
    vec2 fold = texture(flow_map,uv).rg;
    vec2 fine = texture(flow_map,uv*1.93+fold*.2-vec2(age*.24,0.)).rg;
    vec2 wisps = texture(flow_map,uv*3.71+.21*fine+vec2(0.,age*.47)).rg;
    float curl = dot(fold,vec2(.55,.15))+dot(fine,vec2(.21,.09));
    float angle = atan(p.y,p.x+.00001);
    float rays = pow(abs(sin(angle*7.+sin(angle*5.)+shift.x*6.)),14.);
    float kick = 1.-smoothstep(.05,.32,age);
    float front = .11+.51*expansion;
    float d = front-r+(curl-.46)*1.16+kick*rays*.19+.16*(wisps.r-.46);
    float body = smoothstep(-.1,.055,d);
    // Wind the plasma through the ash, then expose incandescent cracks
    // between the cooling folds. Preserve the hull color at ignition.
    float pocket = .51*fine.g+.26*fold.g+.23*wisps.r;
    float fire = smoothstep(.035,.22,d-.54*age+.63*(pocket-.49));
    float heat = (1.-smoothstep(.12,.59,age))*fire;
    float core = (1.-smoothstep(.04,.29,r-.1*curl))*kick;
    float fissure = smoothstep(.51,.68,pocket+.14*(wisps.g-.49))*smoothstep(-.02,.16,d);
    float coal = fissure*(1.-smoothstep(.26,.77,age));
    vec3 ash = mix(vec3(.014,.011,.024),vec3(.16,.115,.105),smoothstep(.36,.68,curl));
    vec3 flame = mix(vec3(1.12,.071,.009),plasma.rgb*1.62,.36+.62*plasma.b);
    flame *= .42+.94*smoothstep(.31,.68,pocket);
    // A thin, interrupted compression wave outruns the ejecta.
    float rim = length(origin)-.18-.73*expansion+.032*(fine.r-.5);
    float arc = (1.-smoothstep(.003,.021,abs(rim)))*kick*smoothstep(.16,.56,fold.g);
    float shock = (1.-smoothstep(0.,.12,abs(rim+.03)))*kick*(.21+.41*wisps.g);
    vec3 hot = flame*heat + vec3(1.44,.21,.026)*coal + vec3(1.25,1.17,.73)*core
             + plasma.rgb*(1.65*arc+.32*shock);
    ALBEDO = ash + hot*(dim ? .18 : 1.);
    ALPHA = clamp(body*(.72+heat+coal)+arc+shock,0.,1.)*(1.-smoothstep(.43,1.,age))
            *(dim ? .62 : 1.)*(1.-smoothstep(.88,1.,length(origin)));
}
