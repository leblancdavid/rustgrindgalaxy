shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"

uniform float clock;
instance uniform bool worn = false;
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
        float phase = abs(fract((x+edge.y*.94)/16.)-.5);
        float stripe = (1.-smoothstep(.215,.263,phase))*smoothstep(.81,1.58,edge.y);
        ALBEDO = mix(vec3(.026,.013,.022),vec3(.76,.064,.022),stripe);
        EMISSION = vec3(.88,.037,.008)*stripe*(.46+.12*sin(clock*5.));
    }
    vec3 honey = vec3(1.,.61,.11);
    float sparkle = (.8+.36*grain.g)*(.85+.31*glint);
    EMISSION += honey*(sparkle*(.74*line+.32*falloff)+stamp*1.1);
    EMISSION += vec3(1.,.91,.58)*line*(.72*glint+.42*(1.-smoothstep(0.,16.,dist)));
}
