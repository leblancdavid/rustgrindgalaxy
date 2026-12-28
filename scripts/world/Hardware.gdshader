shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"
#include "res://scripts/world/BattleWear.gdshaderinc"
varying vec3 local;
varying vec3 plane;

void vertex() {
    impact_uv = impact_coords(VERTEX);
    local = VERTEX;
    plane = abs(NORMAL);
}

// ArmorDetails.Mark: the face owns the ink, including its grain and hit marks.
// q spans -1..1 across the design. Filter the edges down to ride scale.
vec3 face_paint(vec3 paint, vec2 q, float mark) {
    if (mark > 4.5) return panel_paint(paint,q*.5,mark);
    vec2 pixel = max(fwidth(q)*.55,vec2(.002));
    if (mark < 1.5) return courier_seal(paint,q);
    float x = q.x-.15*q.y;
    if (mark < 2.5) return intake(paint,vec2(x,q.y));
    if (mark > 3.5) {
        // Pressure scale, needle and pivot on a single enamel face.
        vec2 p = vec2(abs(q.x),q.y);
        float ticks = min(length(p-vec2(0.,.76)),min(length(p-vec2(.43,.63)),length(p-vec2(.7,.3))));
        vec2 axis = vec2(.6,.8);
        float needle = length(q-axis*clamp(dot(q,axis),0.,.62));
        float aa = min(.3,max(pixel.x,pixel.y));
        vec3 dial = mix(vec3(.008,.015,.024),paint,smoothstep(.109-aa,.109+aa,min(ticks,needle)));
        return mix(vec3(.5,.041,.016),dial,smoothstep(.21-aa,.21+aa,length(q)));
    }
    float slash = abs(abs(x)-.35)-.18;
    float stripes = (1.-smoothstep(-pixel.x,pixel.x,slash))*(1.-smoothstep(.82-pixel.y,.82+pixel.y,abs(q.y)));
    return mix(paint,vec3(.79,.77,.65),stripes);
}

void fragment() {
    vec2 p = plane.z >= max(plane.x,plane.y) ? local.xy :
        (plane.y > plane.x ? local.xz : local.zy);
    float layer = round(COLOR.a*255.);
    // MSAA can extrapolate a color gradient past the rim of a thin triangle.
    // A negative base here would send an invalid pixel into the glow pass.
    vec3 paint = pow(clamp(COLOR.rgb,vec3(0.),vec3(1.)),vec3(2.2));
    if (layer != COPPER) paint = rider_paint(paint);
    if (UV2.x > .5) paint = face_paint(paint,UV,UV2.x);
    ALBEDO = paint;
    ROUGHNESS = .49;
    METALLIC = layer == CARBON ? .04 : .31;
    float pitch = layer == CARBON ? 12. : 23.;
    vec3 tint = surface_finish(p/pitch,layer,.56,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
    if (layer == COPPER) {
        float patina = smoothstep(.02,.19,tint.g-tint.r);
        ALBEDO = mix(ALBEDO,vec3(.052,.19,.16),patina*.52);
        METALLIC = .64-.43*patina;
    }
    float rim = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),2.);
    float key = smoothstep(.1,.85,NORMAL.y-.3*NORMAL.x);
    float bevel = smoothstep(.09,.53,1.-plane.z)*key;
    float polish_edge = (layer == CARBON ? .08 : .26)*bevel;
    EMISSION = vec3(.12,.25,.36)*(.75*rim*key+polish_edge)+paint*(.079+.083*key);
    if (layer == CARBON) ROUGHNESS = max(.68,ROUGHNESS);
    else if (layer == ARMOR) ROUGHNESS = mix(ROUGHNESS,.27,.46);
    EMISSION += coat_reflection(NORMAL,VIEW,1.-ROUGHNESS);
    battle_wear(p,ALBEDO,ROUGHNESS,METALLIC,EMISSION);
}
