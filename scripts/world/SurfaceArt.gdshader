shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"
#include "res://scripts/world/ValueNoise.gdshaderinc"
#include "res://scripts/world/Sunlight.gdshaderinc"
uniform sampler2D detail : filter_linear, repeat_enable;
uniform sampler2D alternate : filter_linear, repeat_enable;
uniform bool metal;
uniform bool deck;
uniform bool frozen;
uniform bool organic;
uniform bool sandstone;
uniform float rain = 0.;
uniform vec3 deposits;
uniform float clock;
uniform int source_count;
uniform vec4 sources[14];
uniform vec4 radiance[14];
uniform vec4 board; // center XY, projected half-width, emitted power
uniform vec3 flyover;
uniform vec3 board_tint : source_color = vec3(1.);
instance uniform vec4 lode = vec4(0.); // Linear deposit color and heat, on cliff meshes only.
varying vec3 pos;
varying vec3 plane;
varying float exposure;

// The droplets disturb the reflected light on the exposed metal. Their
// centers stay in deck space, independent of camera travel or board speed.
float rain_ring(vec2 p) {
    vec2 tile = floor(p/21.);
    float cycle = clock*1.58+hash(tile);
    vec2 seed = tile+floor(cycle)*7.;
    vec2 center = .32+.36*vec2(hash(seed+31.),hash(seed+21.));
    vec2 d = (fract(p/21.)-center)*21.;
    float age = fract(cycle);
    float edge = length(d)-6.5*age*(2.-age);
    float rim = 1.-smoothstep(.21,1.05,abs(edge));
    float echo = 1.-smoothstep(.14,.93,abs(edge+2.));
    return (rim+.4*echo)*(.62+.38*smoothstep(-2.,2.,d.y))*(1.-smoothstep(.18,.87,age));
}

void vertex() {
    pos = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    vec3 face = MODEL_NORMAL_MATRIX*NORMAL;
    plane = abs(face);
    exposure = max(face.y,0.);
}

void fragment() {
    vec2 uv = plane.z >= max(plane.x,plane.y) ? vec2(pos.x,-pos.y) :
              (plane.y > plane.x ? pos.xz : vec2(pos.z,-pos.y));
    // The normal turns across a weathered shoulder. Keep a single projection
    // through the bend so the rock grain never jumps to another plane.
    if (!metal) uv = vec2(pos.x+.29*pos.z,-pos.y+.68*pos.z);
    vec2 material_uv = uv/(deck ? 54. : metal ? 148. : 178.);
    uv /= vec2(textureSize(detail,0)) * (metal ? 1. : 1.35);
    float swap_tile = step(.5,fract(dot(floor(uv),vec2(.38197,.75488))));
    // Both maps repeat. Leave UVs continuous for filtering at the tile edges,
    // and fade the second sample back to the first at every shared boundary.
    vec2 margin = .5-abs(fract(uv)-.5);
    float blend = smoothstep(0.,.12,min(margin.x,margin.y));
    float value = mix(texture(detail,uv).r,texture(alternate,uv).r,swap_tile*blend);
    if (!metal) {
        // Offset two different scales of the rock grain to disguise repeated tiles.
        vec2 drift = mat2(vec2(.47,.26),vec2(-.26,.47))*uv;
        float broad = texture(alternate,drift*.56).r;
        float flake = texture(detail,drift*2.7+vec2(.6,.18)*broad).r;
        value = mix(value,.56*broad+.44*flake,.74);
    }
    float grit = clamp(value*2.,.28,1.62);
    // MSAA can extrapolate the shoulder tint beyond a thin triangle.
    // Keep the fractional power finite so a single edge pixel can't bloom.
    vec3 paint = pow(clamp(COLOR.rgb,0.,1.),vec3(2.2));
    vec3 tint = mix(vec3(.70,.78,.96),vec3(1.19,1.10,.96),value);
    ALBEDO = paint * tint * mix(1.,grit,deck ? .27 : .36);
    ROUGHNESS = metal ? .78-value*.39 : (frozen ? .32 : .9);
    METALLIC = metal ? .18 : 0.;
    vec3 pigment = surface_finish(material_uv,finish_layer,deck ? .77 : 1.,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
    if (sunlight.z > .001) {
        float gap = light_gap(pos.xy);
        float amount = (.39+.61*exposure)*sunlight.z;
        ALBEDO *= mix(vec3(1.),mix(vec3(.68,.74,.87),vec3(1.54,1.36,1.14),gap),amount);
        ROUGHNESS = max(.16,ROUGHNESS-gap*.13*amount);
        vec3 across = abs(flyover-vec3(pos.x+.42*pos.z)-sunlight.x*vec3(39.,68.,97.));
        float lane = min(across.x,min(across.y,across.z));
        float shade = 1.-smoothstep(11.,53.,lane);
        ALBEDO *= 1.-shade*amount*.39;
    }
    if (sunlight.w > .001) {
        // Uneven, intersecting arcs of refracted light on shallow shelves.
        vec2 q = vec2(pos.x+.33*pos.y,pos.z-.48*pos.y)/28.;
        q += sunlight.y*vec2(.21,.09);
        float a = noise_at(q);
        float b = noise_at(q.yx*1.42+vec2(4.,1.7)*a);
        float focus = 1.-smoothstep(.013,.096,abs(a-b));
        ALBEDO *= 1.+vec3(.35,1.1,1.3)*sunlight.w*focus*(.49+.51*exposure);
    }
    if (!metal) {
        // Broken strata wrap from the cliff onto the shoulder of natural trails.
        // The finer cracks continue through the shelves and across tile joints.
        vec2 rock_uv = vec2(pos.x+.19*pos.z,-pos.y+.56*pos.z)/vec2(111.,88.);
        vec3 fault = texture(pigments,vec3(rock_uv,FAULT)).rgb;
        float veins = smoothstep(.55,.84,fault.r);
        ALBEDO *= .69+.69*fault.g+.25*veins;
        float fold = noise_at(rock_uv*.46);
        float seam = pos.y + 6.*sin(pos.x*.035) + value*9. + pos.z*.16+34.*fold;
        float strata = cos(seam*(sandstone ? .38 : .19)+sin(seam*.083));
        float bed = smoothstep(.75,.99,strata)*(1.-plane.y);
        // Pick out the worn lip directly above each recessed bedding plane.
        float shelf = smoothstep(.68,.98,cos((seam-1.9)*(sandstone ? .38 : .19)+sin(seam*.083)));
        ALBEDO *= 1.-.31*bed+.15*shelf*(1.-plane.y);
        ALBEDO *= mix(vec3(.79,.83,.93),vec3(1.08,1.05,1.),smoothstep(-.78,.38,NORMAL.y));
        float ore = smoothstep(.58,.9,fold+.27*strata)*veins;
        ALBEDO += vec3(.21,.135,.064)*ore;
        if (organic) {
            float tufts = texture(pigments,vec3(pos.xy*vec2(.003,.002),finish_layer)).g;
            // Patchy moss follows the rock across the ledge and over its lip.
            // Leave some high, dry shelves bare even when they face the sun.
            float cover = tufts*.82+.34*exposure+.095*strata+pigment.g*.51;
            float moss = smoothstep(.43,.96,cover+.30*(value-.5))*clamp(COLOR.a,0.,1.);
            // Bare basalt shows through where moss has not taken root.
            vec3 stone = texture(pigments,vec3(material_uv*1.18,BASALT)).rgb;
            vec3 rock = vec3(.134,.149,.136)*stone*(.56+.75*value)*(.37+.63*COLOR.a)*(.62+.93*fault.g);
            ALBEDO = mix(rock,ALBEDO*(.90+pigment.g*.55),moss);
            float tips = smoothstep(.39,.68,pigment.g)*smoothstep(.32,.72,exposure);
            ALBEDO += vec3(.054,.068,.012)*moss*(.68*exposure+.66*tips);
            float damp = moss*smoothstep(.32,.79,fold+.19*strata+.32*(1.-exposure));
            ALBEDO *= mix(vec3(1.),vec3(.41,.68,.72),damp);
            ROUGHNESS = mix(ROUGHNESS,.28,damp);
        } else if (sandstone) {
            ALBEDO *= mix(vec3(.75,.54,.58),vec3(1.22,1.05,.89),.5+.5*strata);
        } else if (frozen) {
            float vein = smoothstep(.95,.998,strata)*.31+smoothstep(.69,.94,pigment.r)+.34*veins;
            EMISSION = vec3(.16,.37,.53)*vein*(.29+value);
            // Frost spreads the reflection on exposed facets. A mirror-like
            // cut can otherwise turn a whole triangle white in direct sun.
            ROUGHNESS = mix(ROUGHNESS,.46+.16*value,.58);
            float snow = smoothstep(.55,.92,exposure+.4*(fold-.5)+.41*(pigment.r-.45));
            ALBEDO = mix(ALBEDO,vec3(.72,.84,.94)*(.76+.34*value),.81*snow);
            EMISSION *= 1.-.79*snow;
            ROUGHNESS = mix(ROUGHNESS,.89,snow);
            SPECULAR = .33;
        } else if (finish_layer == REEF) {
            float coral = smoothstep(.23,.64,pigment.r-pigment.b*.2);
            ALBEDO += vec3(.22,.064,.027)*coral;
            EMISSION = vec3(.003,.14,.16)*smoothstep(.59,.84,pigment.g)*value;
        } else if (finish_layer == BASALT && lode.w == 0.) {
            float violet = smoothstep(.53,.85,value+.18*strata);
            float cracks = 1.-smoothstep(.16,.33,pigment.g);
            EMISSION = vec3(.19,.066,.56)*violet*cracks;
        }
        if (lode.w > 0.) {
            // Expose the same inclusions on adjacent facets. Thin seams
            // branch along existing faults, opening up into molten pools
            // in the caldera. Rock shelves occlude them naturally.
            vec2 q = pos.xy/vec2(108.,87.);
            float channel = noise_at(q+vec2(.31*fold,.18*value))
                + .23*(noise_at(q*3.7)-.5)+.11*(fault.g-.5);
            float width = .013+.031*lode.w*lode.w;
            float d = abs(channel-.49);
            float pool = smoothstep(.31,.68,fold+.16*value);
            float edge = 1.-smoothstep(width*.45,width+.015,d);
            float seam_light = edge*(.48+.7*value)+veins*(1.-smoothstep(.01,.16,d))*.8;
            float heat = lode.w*pool*max(seam_light,.24*veins);
            EMISSION += lode.rgb*(heat*(.86+1.7*lode.w)+.23*lode.w*pool*exp(-13.*d));
            ALBEDO *= 1.-.26*pool*(1.-edge);
        }
    } else if (!deck) {
        vec3 steel = texture(pigments,vec3(uv*vec2(.86,.72),BULKHEAD)).rgb;
        ALBEDO *= .67+.67*steel.g;
        ALBEDO += vec3(.17,.078,.018)*smoothstep(.2,.48,steel.r-steel.b);
    } else {
        // Offset the joints of the two shoulder plates. Their recessed
        // screws stay outside the board path and follow the same deck UVs
        // across successive slope samples.
        if (plane.y > .62) {
            float z = abs(pos.z);
            float joint = abs(mod(pos.x+(pos.z>0. ? 0. : 48.),96.)-48.);
            float shoulder = smoothstep(14.,18.,z);
            float gap = 1.-smoothstep(.32,1.1,joint);
            float stud = length(vec2(joint-4.,z-18.));
            float seat = 1.-smoothstep(1.36,2.16,stud);
            float head = 1.-smoothstep(.52,1.19,stud);
            float wear = 1.-smoothstep(.4,1.3,abs(z-14.));
            // Diamond plate ends at the polished lane. Keep the board path
            // smooth and the raised toes visible between the outer fasteners.
            float tread = texture(pigments,vec3(pos.xz/32.,DECK_PLATE)).g;
            float grip = smoothstep(17.,21.,z)*(1.-smoothstep(28.,31.,z));
            ALBEDO *= 1.+grip*(tread-.44)*.94;
            ROUGHNESS += grip*(.44-tread)*.26;
            ALBEDO *= 1.-.73*gap*shoulder-.78*seat;
            ALBEDO += vec3(.22,.26,.31)*(head+.33*wear*(.38+.62*value));
            ROUGHNESS = mix(ROUGHNESS,.26,max(head,wear*.58));
        }
        // Broken streaks run toward the camera on the wet shoulder. Height
        // rejection keeps an upper platform's lamp off the lower route.
        if (plane.y > .62 && rain > .001) {
            float grain = texture(alternate,pos.xz*vec2(.019,.18)).r;
            float film = rain*smoothstep(.07,.54,grain+.22*value);
            ALBEDO *= 1.-.36*film;
            ROUGHNESS = mix(ROUGHNESS,.19,film);
            float ring = rain_ring(pos.xz)*smoothstep(.67,.98,exposure);
            float ripple = sin(pos.z*1.3+clock*3.+value*12.)*1.6+ring*3.;
            vec3 shine = vec3(0.);
            for (int i=0; i<source_count; i++) {
                vec3 d = sources[i].xyz-pos;
                float range_px = sources[i].w;
                float falloff = 1.-smoothstep(.42,1.,length(d)/range_px);
                float dx = abs(d.x+ripple+(grain-.5)*10.);
                float trail = .42*(1.-smoothstep(2.,19.,dx))+.12*(1.-smoothstep(7.,48.,dx));
                shine += radiance[i].rgb*(radiance[i].w*.14)*falloff*trail;
            }
            float height = board.y-pos.y;
            float reach = smoothstep(-6.,2.,height)*(1.-smoothstep(6.,62.,height));
            float across = abs(board.x-pos.x+ripple+(grain-.5)*6.);
            float strip = 1.-smoothstep(board.z*.62,board.z+6.,across);
            float band = 1.-smoothstep(1.,13.,abs(pos.z-9.-height*.53+ripple));
            shine += board_tint*1.2*reach*strip*(.18+band)*board.w;
            shine += ring*(vec3(.16,.24,.32)+shine*.58);
            EMISSION = shine*film*(.48+.52*smoothstep(-24.,20.,pos.z));
        }
        if (plane.z > .95 && pos.z > 32.9) {
            float joint = abs(mod(pos.x+32.,64.)-32.);
            float gap = smoothstep(.65,1.8,joint);
            ALBEDO *= .45+.55*gap;
            EMISSION = paint*gap*(.49+.23*smoothstep(25.,31.,joint));
        }
        // Inlaid paired slashes on the near shoulder, clear of the grind line.
        if (plane.y > .62 && pos.z > 21. && pos.z < 29.) {
            float x = mod(pos.x-pos.z*.55,48.);
            float mark = 1.-smoothstep(1.,2.,min(abs(x-6.),abs(x-12.)));
            ALBEDO = mix(ALBEDO,vec3(.74,.79,.78),mark*.52);
        }
    }
    if (exposure > .15) {
        float cover = smoothstep(.41,.93,exposure+value*.41-.25);
        float damp = cover*deposits.x*(1.-rain);
        ALBEDO *= 1.-.27*damp;
        ROUGHNESS = mix(ROUGHNESS,.25,damp);
        float dust = deposits.z*cover*smoothstep(.12,.65,value);
        ALBEDO = mix(ALBEDO,vec3(.55,.28,.12),dust*.49);
        float drift = deposits.y*cover*smoothstep(.24,.66,value+.2*pigment.g);
        ALBEDO = mix(ALBEDO,vec3(.68,.81,.91),drift*.74);
        ROUGHNESS = mix(ROUGHNESS,.91,drift);
    }
}
