shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"
#include "res://scripts/world/BattleWear.gdshaderinc"
// The salvage canister holds its reading. The Keeper drives this from its press.
instance uniform vec2 dial_axis = vec2(.6,.8);
// Center axle, pitch and travel in links. Each track is part of the chassis draw.
instance uniform vec4 tread = vec4(0.);
varying vec3 local;
varying vec3 plane;

void vertex() {
    local = VERTEX;
    if (UV2.y < -.5 && tread.z > 0.) {
        // Five straight links between axles and four around each half wheel.
        // The second half is the same path rotated 180 degrees.
        float step = -1.-UV2.y+tread.w;
        float side = step < 9. ? 1. : -1.;
        float u = mod(step,9.);
        float a = max(0.,u-5.)*PI*.25;
        vec2 tangent = side*vec2(cos(a),-sin(a));
        mat2 turn = mat2(tangent,vec2(-tangent.y,tangent.x));
        vec2 axle = tread.xy+vec2(side*tread.z*(min(u,5.)-2.5),0.);
        VERTEX.xy = axle+turn*(VERTEX.xy+vec2(0.,tread.z*4./PI));
        NORMAL.xy = turn*NORMAL.xy;
    }
    impact_uv = impact_coords(VERTEX);
    plane = abs(NORMAL);
}

// ArmorDetails.Mark: the face owns the ink, including its grain and hit marks.
// q spans -1..1 across the design. Filter the edges down to ride scale.
vec3 face_paint(vec3 paint, vec2 q, float mark) {
    if (abs(mark-28.) < .5) { // PanelPrint.Gauge
        vec3 dial = panel_paint(paint,q*.5,mark);
        float needle = length(q-dial_axis*clamp(dot(q,dial_axis),-.17,.68));
        float aa = clamp(length(fwidth(q))*.38,.005,.18);
        float d = min(needle-.067,length(q)-.158);
        dial = mix(vec3(.015,.018,.026),dial,smoothstep(-aa,aa,d));
        return mix(vec3(.86,.091,.026),dial,smoothstep(.09-aa,.09+aa,length(q)));
    }
    if (mark > 5.5) return panel_paint(paint,q*.5,mark);
    vec2 pixel = max(fwidth(q)*.55,vec2(.002));
    if (mark > 4.5) {
        // Convex status glass inside the machined sockets on Ren's pack and headset.
        float aa = min(.24,max(pixel.x,pixel.y));
        float r = length(q);
        float spot = 1.-smoothstep(.17-aa,.17+aa,length(q-vec2(-.28,.32)));
        float rim = 1.-smoothstep(.045,.075+aa,abs(r-.76));
        float seal = smoothstep(.78-aa,.92+aa,r);
        return mix(paint*(.54-.37*q.y+.65*rim)+vec3(.91,.99,1.)*spot,vec3(.012,.022,.035),seal);
    }
    if (mark > 3.5) return paint*mix(.26,1.4,smoothstep(-.29,.3,q.y));
    if (mark < 1.5) return courier_seal(paint,q);
    float x = q.x-.15*q.y;
    if (mark < 2.5) return intake(paint,vec2(x,q.y));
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
    bool skin = layer == CLADDING;
    bool glass = abs(UV2.x-4.) < .5;
    vec2 tile = skin ? p*vec2(.081,-.117)+vec2(.13,.27) : p/pitch;
    vec3 tint = surface_finish(tile,layer,glass ? 0. : skin ? .95 : .64,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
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
    if (abs(UV2.x-5.)<.5) EMISSION += paint*.78;
    // Keep the ivory and brass legible inside the recessed Bridge medals.
    if (UV2.x > 20.5 && UV2.x < 26.5) EMISSION += paint*.40;
    if (UV2.y > .5) EMISSION += paint*(.28+1.29*plane.z);
    if (glass) {
        vec3 ray = reflect(-VIEW,NORMAL);
        float horizon = UV.y+.27*UV.x+.65*ray.y;
        float sky = smoothstep(-.21,.14,horizon);
        float glint = 1.-smoothstep(.02,.22,abs(horizon-.19));
        EMISSION += paint*(.24+.69*sky)+vec3(.12,.22,.28)*glint;
        METALLIC = .19;
        ROUGHNESS = .14;
    } else if (skin) {
        float seam = 1.-smoothstep(.12,.45,tint.g);
        ALBEDO *= 1.-.51*seam;
        EMISSION *= 1.-.78*seam;
        METALLIC = .24+.33*smoothstep(.58,.84,tint.b);
    }
    if (layer == PRISM) {
        // A sharp highlight moves from facet to facet as a joint turns.
        vec3 ray = reflect(-VIEW,NORMAL);
        float shine = 1.-smoothstep(.035,.21,abs(ray.y+.31*ray.x-.45));
        EMISSION += paint*(.36+.54*key+.41*tint.g)+vec3(.48,.68,.81)*shine;
        ROUGHNESS = .15;
        METALLIC = .08;
    }
    if (layer == CARBON) ROUGHNESS = max(.68,ROUGHNESS);
    else if (layer == ARMOR) ROUGHNESS = mix(ROUGHNESS,.27,.46);
    EMISSION += coat_reflection(NORMAL,VIEW,1.-ROUGHNESS);
    battle_wear(p,ALBEDO,ROUGHNESS,METALLIC,EMISSION);
}
