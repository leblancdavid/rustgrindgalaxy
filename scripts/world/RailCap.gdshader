shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"

uniform float clock;
instance uniform bool worn = false;
instance uniform bool sticky = false;
instance uniform vec2 miter;
instance uniform vec4 section; // distance at start, finish layer, exposed left and right ends
instance uniform vec3 substrate;
varying vec3 edge;
varying vec2 ends;

void vertex() {
    float width = length(MODEL_MATRIX[0].xyz);
    float down = (.5-VERTEX.y)*length(MODEL_MATRIX[1].xyz);
    ends = vec2(.5+VERTEX.x,.5-VERTEX.x)*width;
    edge = vec3(section.x+ends.x,down,.5-VERTEX.z);
    // The top endpoints stay on the simulated line. Below them cut both
    // joining faces along the same bisector, even on a banked approach.
    VERTEX.x -= down*mix(miter.x,miter.y,VERTEX.x+.5)/width;
}

void fragment() {
    float x = edge.x;
    float layer = section.y;
    float metal = float(layer < BASALT);
    float across = edge.z*9.-edge.y;
    float lip = abs(edge.y)+abs(edge.z)*2.;
    float aa = clamp(fwidth(lip)*.55,.12,.59);
    float line = 1.-smoothstep(.39-aa,.39+aa,lip);
    float falloff = exp(-lip*1.87);
    float glint = pow(max(0.,cos(x*.028-clock*1.46)),36.);
    float polish = smoothstep(.46,1.7,lip)*(1.-smoothstep(1.7,3.2,lip));
    ALBEDO = substrate*(.74+.42*polish);
    ROUGHNESS = .67-.27*metal-.18*polish;
    METALLIC = .45*metal;
    vec3 grain = surface_finish(vec2(x/48.,across/21.),layer,.91,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
    // Two recessed, inward-facing strokes at a real catch or release point.
    // Shared joints and the bends of a cable have no extra markers.
    float dist = min(ends.x+64.*(1.-section.z),ends.y+64.*(1.-section.w));
    float slot = abs(abs(dist-7.+edge.y*.58)-2.2);
    float stamp = (1.-smoothstep(.61,1.24,slot))*smoothstep(.62,1.32,edge.y);
    ALBEDO *= .66+.34*smoothstep(9.,13.,dist);
    EMISSION = substrate*(.14+.27*polish);
    if (worn) {
        // Unfold the top and front face around the lip. A dark fissure
        // forks part way down, with a thin exposed edge on one side.
        float cell = floor(x/38.);
        float seed = fract((cell+3.71)*.618034);
        seed = fract(seed*(seed+13.7));
        float u = mod(x,38.)-11.-16.*seed;
        float v = -across;
        float side = seed < .5 ? -1. : 1.;
        float seam = side*u-.52*v+1.65*abs(1.-abs(v-1.3-seed)*.81)-.62*abs(v);
        float branch = abs(seam+1.8*(v-1.2)) + max(0.,1.2-v)*3.;
        float cut = min(abs(seam),branch+.16);
        float extent = smoothstep(-6.,-1.,v)*(1.-smoothstep(4.+seed,6.,v));
        float crack = (1.-smoothstep(.28,.98,cut))*extent;
        float rim = (1.-smoothstep(.2,.86,abs(seam-.83)))*extent;
        ALBEDO *= 1.-.88*crack;
        EMISSION = EMISSION*(1.-crack)+vec3(.34,.11,.04)*rim;
    }
    vec3 honey = vec3(1.,.61,.11);
    float sparkle = (.8+.36*grain.g)*(.85+.31*glint);
    EMISSION += honey*(sparkle*(.74*line+.32*falloff)+stamp*1.1);
    EMISSION += vec3(1.,.91,.58)*line*(.72*glint+.42*(1.-smoothstep(0.,16.,dist)));
    if (sticky) {
        float flux = pow(.5+.5*cos(.086*x-clock*5.),5.);
        float rim = 1.-smoothstep(.32,.82,abs(edge.y-3.9));
        vec3 pink = vec3(1.,.013,.53);
        ALBEDO = pink*(.31+.29*flux);
        EMISSION = pink*(.57+.38*flux+.83*rim)+vec3(1.,.51,.92)*(line+stamp);
    }
}
