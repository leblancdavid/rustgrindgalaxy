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

float grain(vec2 cell) {
    vec3 v = fract(cell.xyx*vec3(.1031,.103,.0973));
    v += dot(v,v.yzx+33.33);
    return fract((v.x+v.y)*v.z);
}

void fragment() {
    // Resolve brush marks only in close-ups; fade to satin metal at ride distance.
    vec2 p = plane.z >= max(plane.x,plane.y) ? local.xy :
        (plane.y > plane.x ? local.xz : local.zy);
    float detail = 1.-smoothstep(.09,.46,length(fwidth(p)));
    float brush = grain(floor(p*vec2(1.5,11.)));
    float scratch = grain(floor(vec2(p.x*.65,(p.y-.32*p.x)*8.)));
    float layer = round(COLOR.a*255.);
    vec3 paint = pow(COLOR.rgb,vec3(2.2));
    if (layer != COPPER) paint = rider_paint(paint);
    float polish = detail*smoothstep(.959,1.,scratch);
    ALBEDO = mix(paint*(1.+detail*.27*(brush-.5)),vec3(.45,.51,.54),.38*polish);
    ROUGHNESS = .48+detail*(brush-.5)*.21-polish*.24;
    METALLIC = layer == CARBON ? .04 : .32+.36*polish;
    float pitch = layer == CARBON ? 12. : 23.;
    vec3 tint = surface_finish(p/pitch,layer,.72,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
    if (layer == COPPER) {
        float patina = smoothstep(.02,.19,tint.g-tint.r);
        ALBEDO = mix(ALBEDO,vec3(.052,.19,.16),patina*.52);
        METALLIC = .64-.43*patina;
    }
    float rim = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),2.);
    float key = smoothstep(.1,.85,NORMAL.y-.3*NORMAL.x);
    float bevel = smoothstep(.09,.53,1.-plane.z)*key;
    float polish_edge = (layer == CARBON ? .14 : .52)*bevel;
    EMISSION = vec3(.12,.25,.36)*(rim*key+polish_edge)+paint*(.079+.083*key);
    battle_wear(p,ALBEDO,ROUGHNESS,METALLIC,EMISSION);
}
