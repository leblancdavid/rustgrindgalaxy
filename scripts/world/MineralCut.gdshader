shader_type spatial;
render_mode fog_disabled;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"

// The polished cuts carry their own facet colors. For the uncut quartz,
// raw_ore holds sRGB and MineralType + 1, or the batch supplies both in COLOR.
instance uniform int cut = -1;
instance uniform vec4 raw_ore = vec4(0.);
uniform vec3 sky_tint : source_color = vec3(.48,.8,1.);
uniform bool dim;
varying vec3 local;

void vertex() {
    local = cut < 0 ? VERTEX : VERTEX/14.;
}

void fragment() {
    bool raw = cut < 0;
    vec4 stone = raw_ore.w > 0. ? raw_ore : vec4(COLOR.rgb,round(COLOR.a*255.));
    int kind = raw ? int(stone.w)-1 : cut;
    vec3 color = pow(clamp(stone.rgb,0.,1.),vec3(2.2));
    // The slanted projection keeps the veins continuous over the crown.
    vec2 p = vec2(local.x+.46*local.z,-local.y+.18*local.z);
    float layer = kind==0 ? FAULT : kind==1 ? BASALT : kind==2 ? ICE :
                  kind==4 ? NACRE : kind==5 ? CRYSTAL : finish_layer;
    float amount = kind==0 ? 1.13 : kind==1 ? .86 : kind==4 ? .61 : .36;
    float rough = .4;
    vec2 grain_uv = kind==1 && !raw ? UV*.84 : p;
    vec3 grain = surface_finish(grain_uv+.5,layer,amount,VERTEX,color,NORMAL,rough);
    vec3 n = normalize(NORMAL);
    vec3 ray = reflect(-VIEW,n);
    float rim = pow(1.-clamp(dot(n,VIEW),0.,1.),2.7);
    float facing = dot(n,normalize(vec3(-.72,.81,.35)));
    float sky = smoothstep(-.53,.83,facing);
    float span = ray.y+.37*ray.x+.87*p.x-.34*p.y;
    float aa = min(.17,fwidth(span)*.55);
    float ribbon = 1.-smoothstep(.018,.104+aa,abs(span-.41));
    float echo = 1.-smoothstep(.0,.037+aa,abs(span-.58));
    vec3 reflection = mix(vec3(.58,.83,1.),sky_tint,.54);
    vec3 body = color*mix(vec3(.38,.24,.57),vec3(1.21,1.32,1.44),sky);
    vec3 shine = vec3(0.);
    METALLIC = 0.;
    if (kind == 0) {
        // Cinder: broken basalt crust over hot seams.
        float split = 1.-smoothstep(.06,.26,grain.g);
        float ember = smoothstep(.61,.82,grain.r);
        body *= .68+.57*grain.r;
        body += vec3(1.05,.21,.018)*split+vec3(.62,.33,.06)*ember;
        rough = clamp(rough,.64,.93);
        shine = vec3(.62,.26,.13)*rim;
    } else if (kind == 1) {
        // Verdant: rough cleavage and stepped bands through the cubes.
        vec2 bed = abs(grain_uv+vec2(.03,.06));
        float edge = max(bed.x,bed.y)+.14*min(bed.x,bed.y)+.096*(grain.b-.4);
        float vein = 1.-smoothstep(.003,.018+min(.026,fwidth(edge)),abs(fract(edge*6.)-.5)/6.);
        body *= vec3(.56,.83,1.07)*(.76+.54*grain.b);
        body += vec3(.06,.21,.11)*vein+vec3(.22,.37,.19)*smoothstep(.53,.7,grain.g);
        rough = .17+.65*rough;
        shine = reflection*(.13*rim+.09*vein);
    } else if (kind == 2) {
        // Azure: fractured ice under a polished face.
        float fracture = smoothstep(.71,.93,grain.g);
        body += vec3(.024,.17,.26)*fracture;
        shine = reflection*(.71*ribbon+.37*echo+.42*rim+.22*smoothstep(.3,.85,ray.y));
        rough = .14+.24*rough;
    } else if (kind == 3) {
        // Solar: parallel striations across the gold faces.
        float score = 156.*(p.y-.42*p.x)+grain.g*4.;
        float brush = .5+.5*sin(score)*(1.-smoothstep(1.,3.14,fwidth(score)));
        float foil = .5+.5*cos(11.*span+1.9*grain.g);
        body *= .74+.4*foil+.12*brush;
        shine = vec3(1.,.82,.32)*(.72*ribbon+.35*rim+.47*foil*foil);
        METALLIC = .57;
        rough = .24+.12*brush;
    } else if (kind == 4) {
        // Lumen: a soft pearl film. The colors turn with the viewing angle.
        vec3 pearl = .5+.5*cos(7.*grain.g+2.4*span+vec3(0.,2.1,4.2));
        body *= (.55+.38*pearl)/(1.+.28*body);
        shine = (vec3(.16,.18,.24)+.23*pearl)*(.38+rim+sky*.63);
        rough = .3+.18*rough;
    } else {
        // Umbra: dark glass with a sharp reflection above the recessed eye.
        float horizon = smoothstep(.03,.19,span);
        body *= .51+.57*horizon;
        shine = mix(reflection,vec3(.87,.49,1.),.53)*(.86*ribbon+.32*echo+.34*rim+.17*horizon);
        rough = .12+.2*rough;
    }
    // A thin reflected seam below the surface follows the cut as it turns.
    // Keep rough ore and Cinder matte. Fade out before it becomes subpixel.
    if (!raw && kind!=0) {
        float depth = .07*ray.x-.11*ray.y;
        float seam = abs(p.y+.36*p.x+depth+.12*(grain.b-.5));
        float pixel = fwidth(seam);
        float vein = (1.-smoothstep(.002,.017+pixel,seam))*(1.-smoothstep(.025,.095,pixel));
        shine += reflection*vein*(.12+.29*sky);
        body *= .88+.19*smoothstep(-.32,.28,local.y);
    }
    float highlight = dim ? .42 : 1.;
    ROUGHNESS = rough;
    SPECULAR = highlight*.16;
    // Keep the body visible in shadow and reserve the lamp response for
    // small highlights. A work light can otherwise bleach an entire facet.
    ALBEDO = color*(raw ? .17 : .075);
    EMISSION = body*(raw ? .46+.43*(local.y+.5) : .9)+shine*highlight;
}
