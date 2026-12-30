// Only damaged actors bind a worn variant of their original material.
uniform float damage = 0.;
uniform sampler2D impact_map : filter_linear_mipmap, repeat_disable;
uniform sampler2DArray armor_prints : filter_linear_mipmap_anisotropic, repeat_disable;
// Local projections captured at the instant of contact. The same mark can
// span several plates and stay attached when their joints separate.
instance uniform vec4 impact_u = vec4(0.);
instance uniform vec4 impact_v = vec4(0.);
instance uniform vec3 impact_state = vec3(0.); // coverage, residual heat, mineral + 1
varying vec2 impact_uv;

// Set only on the courier. Preserve steel, ivory stripes, brass and status lamps.
instance uniform vec3 hull_tint = vec3(0.);
// Only the rider carries a local sky sample. The reflection rolls across
// upward-facing bevels as individual plates turn through the view.
instance uniform vec3 sky_return = vec3(0.);
vec3 coat_reflection(vec3 normal, vec3 eye, float gloss) {
    if (sky_return == vec3(0.)) return vec3(0.);
    vec3 ray = reflect(-eye,normal);
    float line = 1.-smoothstep(.03,.22,abs(ray.y-.14+.15*ray.x));
    // Broaden the cool rim in shadow. In pale skies keep just the grazing
    // highlight so the shoulders and helmet retain their dark side planes.
    float light = smoothstep(.09,.65,dot(sky_return,vec3(.213,.715,.072)));
    float edge = pow(1.-clamp(dot(normal,eye),0.,1.),mix(1.65,3.45,light));
    vec3 rim = mix(vec3(.44,.87,1.),sky_return,.46)*mix(1.26,.84,light);
    return rim*edge+sky_return*(.17*line*gloss+.098*smoothstep(.1,.9,ray.y));
}
vec3 rider_paint(vec3 paint) {
    if (hull_tint != vec3(0.) && paint.r > paint.g*2.1 && paint.r > paint.b*2.) {
        return hull_tint*paint.r*1.18;
    }
    return paint;
}

// Red encodes the shadow and bright return of each recess. Apply the two
// fixed inks over the chosen livery, before grain, soot and hit effects.
vec3 panel_paint(vec3 paint, vec2 point, float design) {
    vec3 ink = texture(armor_prints,vec3(.5+point*vec2(1.,-1.),design-1.)).rgb;
    float shade = ink.r*(255./128.);
    vec3 panel = mix(vec3(.007,.012,.021),paint,min(1.,shade));
    panel += max(0.,shade-1.)*(paint+.14);
    panel = mix(panel,vec3(.91,.81,.58),ink.g);
    return mix(panel,vec3(.8,.37,.064),ink.b);
}

vec2 impact_coords(vec3 point) {
    vec4 v = vec4(point,1.);
    return vec2(dot(impact_u,v),dot(impact_v,v));
}

float pit(vec2 cell) {
    vec3 p = fract(cell.xyx*vec3(.1031,.103,.0973));
    p += dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z);
}

void battle_wear(vec2 p, inout vec3 coat, inout float rough, inout float metal, inout vec3 heat) {
    if (damage > .0) {
        float grit = pit(floor(p*2.2));
        vec2 uv = vec2(p.x*.65,p.y+.46*p.x);
        vec2 cell = floor((uv+4.)/9.);
        vec2 d = uv-9.*cell+vec2(pit(cell+2.)-.5,pit(cell+7.)-.5)*4.;
        float cut = abs(d.y+.22*abs(d.x)+.3*sin(3.*d.x)+.52*(grit-.5));
        float r = length(vec2(.48*d.x,cut*1.6));
        float size = sqrt(damage)*(1.3+pit(cell+19.)*2.6);
        float soot = 1.-smoothstep(.24*size,size+.85,r+grit*.57);
        float scratch = (1.-smoothstep(.04,.36,cut))*soot;
        coat = mix(coat,vec3(.016,.011,.014),soot*.96);
        coat = mix(coat,vec3(.46,.42,.37),scratch*grit);
        rough = mix(rough,.92,soot);
        heat += vec3(2.1,.24,.012)*smoothstep(.47,.9,damage)*scratch*grit;
    }
    if (impact_state.x > 0.) {
        vec3 mark = texture(impact_map,impact_uv).rgb;
        float soot = mark.r;
        float crack = mark.g;
        float chip = mark.b;
        float mask = clamp(soot*.96+.63*crack,0.,1.)*impact_state.x;
        int kind = int(impact_state.z);
        vec3 base = vec3(.018,.014,.021);
        vec3 lip = vec3(.58,.52,.46);
        vec3 glow = vec3(1.35,.49,.095);
        float gouge = .97*chip+.27*crack;
        float energy = .44*chip+.33*crack;
        float matte = .87;
        if (kind == 1) { // Cinder: a black core, blistered copper and hot cracks.
            base = vec3(.012,.005,.008)+vec3(.12,.024,.004)*(1.-soot);
            lip = vec3(.31,.075,.019);
            glow = vec3(3.1,.39,.016);
            energy = crack*(.53+.7*crack)+.24*chip;
        } else if (kind == 2) { // Verdant: etched paint and a wet, pitted rim.
            base = vec3(.023,.072,.011);
            lip = vec3(.39,.62,.038);
            gouge = .41*crack+.97*chip;
            glow = vec3(.51,1.38,.019);
            energy = .42*crack+.87*chip+.36*(1.-soot);
            matte = .32;
        } else if (kind == 3) { // Azure: hoarfrost with a network of bright faults.
            base = vec3(.085,.31,.58);
            lip = vec3(.73,.93,1.);
            gouge = 1.5*crack+.32*chip;
            glow = vec3(.21,1.12,1.74);
            energy = .64*crack+.2*soot;
            matte = .39;
        } else if (kind >= 4) {
            glow = kind == 4 ? vec3(2.4,.93,.04) :
                (kind == 5 ? vec3(1.73,1.45,.86) : vec3(.79,.13,2.18));
            lip = .39*glow;
            gouge = 1.23*crack;
            energy = 1.31*crack+.23*chip;
        }
        coat = mix(coat,mix(base,lip,min(1.,gouge)),mask);
        rough = mix(rough,matte-.21*chip,mask);
        metal = mix(metal,.05+.56*chip,mask);
        heat = heat*(1.-mask*.94)+glow*mask*energy*impact_state.y;
    }
}
