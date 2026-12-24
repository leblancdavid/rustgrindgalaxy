shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"
#include "res://scripts/world/BattleWear.gdshaderinc"
varying vec3 local;

void vertex() {
    local = VERTEX;
}

float grain(vec2 cell) {
    vec3 v = fract(cell.xyx*vec3(.1031,.103,.0973));
    v += dot(v,v.yzx+33.33);
    return fract((v.x+v.y)*v.z);
}

void fragment() {
    // Resolve brush marks only in close-ups; fade to satin metal at ride distance.
    vec2 p = local.xy + vec2(.18,-.09)*local.z;
    float detail = 1.-smoothstep(.09,.46,length(fwidth(p)));
    float brush = grain(floor(p*vec2(1.5,11.)));
    float scratch = grain(floor(vec2(p.x*.65,(p.y-.32*p.x)*8.)));
    vec3 paint = pow(COLOR.rgb,vec3(2.2));
    float polish = detail*smoothstep(.959,1.,scratch);
    ALBEDO = mix(paint*(1.+detail*.27*(brush-.5)),vec3(.45,.51,.54),.38*polish);
    ROUGHNESS = .48+detail*(brush-.5)*.21-polish*.24;
    float layer = round(COLOR.a*255.);
    METALLIC = layer == CARBON ? .04 : .32+.36*polish;
    surface_finish(p/35.,layer,.55,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
    float rim = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),2.);
    float key = smoothstep(.1,.85,NORMAL.y-.3*NORMAL.x);
    EMISSION = vec3(.09,.19,.29)*rim*key + paint*.085;
    battle_wear(p,ALBEDO,ROUGHNESS,EMISSION);
}
