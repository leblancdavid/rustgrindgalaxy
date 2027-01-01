shader_type spatial;
render_mode unshaded;

instance uniform vec4 glass_tint = vec4(1.);
// Fixture in LightProps.cs. The wet deck, pool and halo keep the original tint.
instance uniform int fixture = 0;
const int STREET = 0;
const int BEACON = 1;
const int STRIP = 2;
const int CRYSTAL = 3;
const int BLOOM = 4;
varying vec3 local;

void vertex() {
    local = VERTEX;
}

float line(float d, float radius) {
    float aa = clamp(.53*fwidth(d),.002,.11);
    return 1.-smoothstep(radius-aa,radius+aa,abs(d));
}

void fragment() {
    vec3 n = normalize(NORMAL);
    float rim = pow(1.-clamp(n.z,0.,1.),2.);
    float reflection = pow(max(0.,dot(n,normalize(vec3(-.55,.52,.66)))),22.);
    vec3 color = glass_tint.rgb;
    vec3 glint = vec3(.76,.9,1.);
    float x = local.x;
    float y = local.y;
    if (fixture == STREET || fixture == STRIP) {
        // Ceramic separators between the individual reflector cups.
        float u = x*(fixture == STREET ? 5. : 7.);
        float cell = abs(u-round(u));
        float cup = line(cell,.42)*line(y,.38);
        float filament = line(y+.055,.144)*line(cell,.34);
        float lip = line(y-.32,.028)*cup;
        ALBEDO = color*(.11+cup*(1.02-.73*cell)+1.65*filament+.22*rim)
                + sqrt(color)*.53*filament+glint*(.28*filament+.14*lip);
    } else if (fixture == CRYSTAL) {
        // Unequal planes, stepped growth lines and a thin, luminous spine.
        float face = clamp(.52-.45*n.x+.27*n.y,0.,1.);
        float v = y+.31*abs(x-.09)+.08*x;
        float cut = line(v-.21,.008)+.46*line(v-.15,.006)+.67*line(v+.17,.012);
        float core = exp(-13.*abs(x+.075-.22*y))*line(y,.34);
        float tip = smoothstep(.29,.49,y);
        vec3 shade = mix(vec3(.17,.44,.78),vec3(.65,1.,1.),face);
        ALBEDO = color*shade*(.13+.63*face+.36*rim+.46*tip+.27*cut+core)
                + glint*(.19*core+.18*tip+.27*reflection);
    } else if (fixture == BLOOM) {
        // Ribs converge on the crown of each seed pod.
        float rib = cos(8.*atan(local.z,x+.0001)+1.3*y);
        float seed = smoothstep(.59,1.,rib)*line(y+.04,.31);
        float heart = 1.-smoothstep(.04,.48,length(vec2(x*.85,y-.12)));
        ALBEDO = color*(.18+.79*heart+.091*rib+.4*seed+.39*rim)
                + vec3(1.,.96,.51)*(.53*heart*heart+.2*seed)+glint*(.51*reflection+.16*rim);
    } else {
        float glint_line = line(x+.33-.06*y,.017)*line(y-.09,.28);
        float bulb;
        if (fixture == BEACON) {
            float coil = abs(y+.21*x*x);
            bulb = line(x,.22)*(.44+.74*line(coil-.21,.073))+.52*line(x,.061);
        } else {
            float jewel = abs(x)*1.31+abs(y);
            bulb = .52*line(jewel,.34)+.49*line(jewel-.34,.022)+.83*line(jewel,.16);
        }
        ALBEDO = color*(.13+.36*rim+bulb)+sqrt(color)*(.24*bulb+.09*exp(-6.*abs(x)))
                + glint*(.5*reflection+.28*glint_line+.17*bulb*bulb);
    }
}
