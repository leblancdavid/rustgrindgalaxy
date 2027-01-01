shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"

uniform float clock;
uniform vec3 board_shadow = vec3(0.);
instance uniform bool worn = false;
instance uniform bool sticky = false;
instance uniform vec2 miter;
instance uniform vec4 section; // distance at start, finish layer, exposed left and right ends
instance uniform vec3 substrate;
instance uniform vec3 inlay = vec3(0.);
instance uniform vec2 repair = vec2(0.); // progress and length across the entire worn line
varying vec3 edge;
varying vec2 ends;
varying float down_fraction;

void vertex() {
    float width = length(MODEL_MATRIX[0].xyz);
    down_fraction = .5-VERTEX.y;
    float down = down_fraction*length(MODEL_MATRIX[1].xyz);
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
    // The top is burnished along the board path. A pair of recessed scores
    // follows the full chain, with a bright return at the front of the tread.
    float width = clamp(.55*fwidth(across),.09,.86);
    float groove = abs(abs(across-4.5)-2.62);
    float score = 1.-smoothstep(.23-width,.23+width,groove);
    float track = 1.-smoothstep(1.55,2.62,abs(across-4.5));
    float heel = smoothstep(.62,.96,down_fraction);
    float channel = 1.-smoothstep(.025,.12+min(.14,.4*fwidth(down_fraction)),abs(down_fraction-.67));
    float brushed = .77+.46*grain.g;
    ALBEDO *= (1.-.56*score-.4*heel-.38*channel)*(1.+.31*track)*brushed;
    ROUGHNESS = mix(ROUGHNESS,.21+.16*grain.r,.84*track);
    METALLIC += metal*.21*track;
    // Two recessed, inward-facing strokes at a real catch or release point.
    // Shared joints and the bends of a cable have no extra markers.
    float dist = min(ends.x+64.*(1.-section.z),ends.y+64.*(1.-section.w));
    float slot = abs(abs(dist-7.+edge.y*.58)-2.2);
    float stamp = (1.-smoothstep(.61,1.24,slot))*smoothstep(.62,1.32,edge.y);
    ALBEDO *= .66+.34*smoothstep(9.,13.,dist);
    EMISSION = substrate*(.09+.24*polish+.17*track)*(1.-.68*channel-.31*heel);
    // Stainless ferrules stop short of the two painted strokes. Omit them
    // at every internal miter, just like the catch marks themselves.
    float collar = 1.-smoothstep(.68,1.28,abs(dist-12.6));
    float seat = 1.-smoothstep(1.1,2.2,abs(dist-12.6));
    ALBEDO = mix(ALBEDO,vec3(.034,.051,.079),seat);
    ALBEDO += vec3(.32,.39,.46)*collar*(1.-heel);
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
    vec3 trim = worn ? vec3(1.,.43,.08) : vec3(.72,.8,.87);
    float sparkle = (.8+.36*grain.g)*(.85+.31*glint);
    EMISSION += trim*(sparkle*(.74*line+.32*falloff)+stamp*1.1);
    EMISSION += trim*line*(.72*glint+.42*(1.-smoothstep(0.,16.,dist)));
    if (dot(inlay,inlay)>0.) {
        float flux = pow(.5+.5*cos(.086*x-clock*5.),5.);
        if (sticky) {
            // Keep a broad black face and trace the two rims in silver.
            float rim = 1.-smoothstep(.19,.74,abs(edge.y-5.9));
            METALLIC = .08;
            ROUGHNESS = .78;
            EMISSION = inlay*((1.1+.43*flux)*line+.54*rim+stamp);
        } else {
            float glass = (1.-.78*heel)*(1.-.48*channel-.51*score);
            ALBEDO = mix(substrate*.16,inlay*(.32+.19*polish)*brushed,glass);
            EMISSION = inlay*((.56+.41*flux)*glass+.72*line+.24*track)+vec3(.71)*stamp;
            EMISSION += vec3(.15,.17,.21)*collar*glass;
        }
    }
    if (repair.y > 0.) {
        // Two cyan traces meet at the middle. Return to amber as the line solidifies.
        float to_end = min(x,repair.y-x);
        float front = mix(-16.,repair.y*.5+16.,smoothstep(.08,.88,repair.x));
        float band = 1.-smoothstep(0.,14.,abs(to_end-front));
        float trail = smoothstep(-12.,38.,front-to_end);
        float ghost = 1.-smoothstep(.76,1.,repair.x);
        vec3 cyan = vec3(.11,.82,1.);
        EMISSION = mix(EMISSION,cyan*(.12+line*(.36+trail)+1.7*band),ghost);
        ALBEDO = mix(ALBEDO,cyan*.24,ghost);
    }
    // Let the mineral show on either side of a grind. Evaluate in world
    // coordinates so this contact shadow crosses a joint with the board.
    if (board_shadow.z>0.) {
        vec2 offset = (INV_VIEW_MATRIX*vec4(VERTEX,1.)).xy-board_shadow.xy;
        float d = length(offset/vec2(board_shadow.z+7.,18.));
        float contact = 1.-smoothstep(.56,1.15,d);
        EMISSION *= 1.-.88*contact;
        ALBEDO *= 1.-.82*contact;
        ROUGHNESS = mix(ROUGHNESS,.93,contact);
    }
}
