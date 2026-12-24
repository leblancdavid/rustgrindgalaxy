shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"
uniform sampler2D rail : filter_nearest, repeat_enable;
uniform float clock;
instance uniform bool worn = false;
varying float distance_along;
varying float height;
varying float depth;
void vertex() {
    distance_along = VERTEX.x*length(MODEL_MATRIX[0].xyz);
    height = VERTEX.y+.5;
    depth = VERTEX.z;
}
void fragment() {
    float pattern = texture(rail,vec2(fract(distance_along/32.),1.-height)).r;
    float hot = smoothstep(.38,.58,height);
    float glint = pow(max(0.,cos(distance_along*.036-clock*2.4)),42.);
    vec3 amber = mix(vec3(.98,.26,.012),vec3(1.,.68,.14),height);
    ALBEDO = mix(vec3(.1,.13,.2)*(.38+pattern),amber,hot);
    EMISSION = hot*(amber*.74+glint*vec3(1.1,1.,.65));
    float clamp_mark = abs(mod(distance_along+32.,64.)-32.);
    ALBEDO = mix(ALBEDO,vec3(.46,.52,.63),(1.-hot)*(1.-smoothstep(1.,2.,clamp_mark)));
    if (worn) {
        // Keep a gold lip above the broken red and charcoal warning stripes.
        float stripe = step(.43,fract((distance_along+height*7.)/18.));
        vec3 warning = mix(vec3(.045,.018,.025),vec3(1.,.045,.012),stripe);
        float lip = step(.8,height);
        ALBEDO = mix(warning,amber,lip);
        EMISSION = mix(warning*(.7+.3*sin(clock*7.)),amber,lip);
    }
    METALLIC = .36;
    ROUGHNESS = .41;
    surface_finish(vec2(distance_along/88.,depth*.38-height*.31),finish_layer,.46,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
}
