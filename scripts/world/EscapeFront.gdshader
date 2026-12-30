shader_type spatial;
render_mode unshaded, depth_draw_never, depth_test_disabled, fog_disabled, shadows_disabled, cull_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform sampler2D flow_map : repeat_enable, filter_linear_mipmap;
uniform vec4 front; // Catch X, board height, deck height, rider's lead (mission pixels).
uniform vec4 motion[2]; // Form, Spray and the velocity of loose material.
uniform vec4 shadow_tint[2] : source_color;
uniform vec4 mid_tint[2] : source_color;
uniform vec4 edge_tint[2] : source_color;
uniform float transition;
uniform float clock;
uniform bool still;
uniform bool dim;
uniform bool contrast;
varying vec2 point;

// EscapeFront.Form and EscapeFront.Spray
const int CLOUD = 0, FIRE = 1, FLOOD = 2, FRACTURE = 3, ARC = 4;
const int PULSE = 5, EXHAUST = 6, RIFT = 7, THORNS = 8, LAVA = 9;
const int SAND = 0, SPARKS = 1, SPORES = 2, LEAVES = 3, SNOW = 4, BUBBLES = 5;
const int ROCKS = 6, BLOCKS = 7, SHARDS = 8, METAL = 9, METEORS = 10, RAIN = 11;

void vertex() {
    point = (MODEL_MATRIX * vec4(VERTEX,1.)).xy - vec2(front.x,0.);
}

// Roll the surface back into itself. A curl grows, spills over, then unwinds
// as it rises or falls out of view. Adjacent curls have independent lifetimes.
vec2 eddy(vec2 p, float span, float speed, float seed) {
    float row = (p.y-clock*speed)/span;
    vec2 id = vec2(floor(row),seed);
    float phase = clock*(1.45+hash(id)*1.32)+TAU*hash(id+5.);
    float age = .5+.5*sin(phase);
    vec2 center = vec2(.23*hash(id+11.)-.16+.07*cos(phase),.5+.035*sin(phase));
    vec2 v = vec2(p.x/span,fract(row))-center;
    float weight = 1.-smoothstep(.015,.38+.08*age,length(v));
    float turn = (still ? .85 : .75+4.25*age)*weight*sign(hash(id+4.)-.5);
    float c = cos(turn), s = sin(turn);
    return p + (vec2(c*v.x-s*v.y,s*v.x+c*v.y)-v)*span;
}

// Align streaks with the flow. Larger fragments tumble around their own
// centers. Keep their outlines inside the cells at every angle of rotation.
vec4 spray(vec2 p, int kind, vec2 velocity, vec3 dark, vec3 tint, vec3 light) {
    vec2 axis = normalize(velocity);
    vec2 uv = vec2(dot(p,axis),dot(p,vec2(-axis.y,axis.x)));
    uv.y += 10.*sin(uv.x*.023-clock*2.6)+4.*sin(uv.x*.053+clock*1.4);
    vec2 cell = kind==SAND || kind==SPARKS || kind==RAIN ? vec2(34.,15.) :
                kind==METEORS ? vec2(106.,42.) : vec2(42.,38.);
    float lane = hash(vec2(floor(uv.y/cell.y),9.));
    uv.x -= length(velocity)*clock*(.71+.62*lane)+180.*lane;
    vec2 id = floor(uv/cell);
    float seed = hash(id);
    vec2 q = (fract(uv/cell)-.5-.34*(vec2(hash(id+7.),hash(id+18.))-.5))*cell;
    q /= .42+.58*seed;
    float r = length(q);
    vec3 color = light;
    float alpha;
    if (kind==SAND || kind==SPARKS || kind==RAIN) {
        float streak = length(q*vec2(kind==SPARKS ? .24 : .1,1.));
        alpha = 1.-smoothstep(.3,1.25,streak);
        if (kind==SPARKS) {
            color += vec3(1.,.53,.12)*exp(-r*.3);
            alpha += .45*exp(-r*.44);
        }
    } else if (kind==SPORES || kind==BUBBLES) {
        float rim = 1.-smoothstep(.2,1.1,abs(r-5.));
        float bead = 1.-smoothstep(.65,1.6,length(q-vec2(2.,2.)));
        color = mix(tint,light,clamp(rim+bead+.3,0.,1.));
        alpha = rim*.76+bead+(kind==SPORES ? exp(-.038*r*r) : .11*(1.-smoothstep(4.,5.,r)));
    } else if (kind==SNOW) {
        alpha = 1.-smoothstep(.5,3.4,r);
    } else if (kind==METEORS) {
        float tail = smoothstep(-36.,0.,q.x)*(1.-smoothstep(.0,1.,abs(q.y)/max(.1,8.+q.x*.22)));
        float head = 1.-smoothstep(5.,6.,r);
        color = mix(light*(1.+tail),dark,head*.95);
        alpha = max(head,tail*(1.-smoothstep(1.,5.,q.x)));
    } else {
        float angle = seed*TAU + clock*(1.+seed*3.)*sign(seed-.5);
        vec2 v = vec2(cos(angle),sin(angle));
        q = vec2(dot(q,v),dot(q,vec2(-v.y,v.x)));
        vec2 a = abs(q);
        float edge;
        if (kind==LEAVES) {
            edge = a.y+.055*a.x*a.x-4.2;
            color = mix(tint,light,.24+.42*step(0.,q.y)+.32*exp(-a.y*2.));
        } else if (kind==SHARDS) {
            edge = a.x*.34+a.y-3.8;
            color = mix(tint,light,step(0.,q.y))+.58*exp(-a.y*2.);
        } else {
            vec2 size = kind==METAL ? vec2(8.,2.6) : vec2(8.,6.);
            edge = max(a.x-size.x,a.y-size.y);
            if (kind==ROCKS) edge = max(edge,a.x*.72+a.y-7.4);
            color = mix(dark,tint,step(1.,q.x+q.y*.5)*.66);
            color = mix(color,light,smoothstep(-1.8,-.5,edge)*.77);
        }
        alpha = 1.-smoothstep(-.55,.55,edge);
    }
    return vec4(color,clamp(alpha,0.,1.)*(.5+.5*seed));
}

// Return premultiplied layers so a change of region cannot expose a gap.
vec4 hazard(int i, vec2 p, float wind) {
    int form = int(motion[i].x);
    int kind = int(motion[i].y);
    vec2 velocity = motion[i].zw;
    vec3 dark = shadow_tint[i].rgb;
    vec3 tint = mid_tint[i].rgb;
    vec3 light = edge_tint[i].rgb;
    vec4 layer = vec4(0.);
    // Two different scales of overturning wind carry the same drifting
    // material. Let the loose spray peel away from the faster moving crest.
    vec2 q = p;
    if (p.x < 180.) {
        float rise = (velocity.y < 0. ? -26. : 26.)+.19*velocity.y;
        float gust = noise_at(vec2(p.y*.012-clock*.28,clock*1.15))-.5;
        q.x -= gust*76.+13.*sin(p.y*.033+1.9*clock);
        q = eddy(q,166.+abs(velocity.x)*.26,rise,13.);
        q = eddy(q,81.+abs(velocity.y)*.17,-.63*rise,31.);
        q = mix(q,p,smoothstep(110.,180.,p.x));
        float h = q.y-front.z;
        vec2 flow = q-clock*velocity*.34;
        vec2 uv = flow/vec2(247.,213.);
        vec3 fold = texture(flow_map,uv).rgb;
        vec3 curl = texture(flow_map,uv*1.83+fold.rg*.21+vec2(clock*.13,0.)).rgb;
        float cloud = dot(fold.rg,vec2(.53,.17))+dot(curl.rg,vec2(.21,.09));
        float swell = sin(flow.y*.053+fold.g*2.)*9.+(cloud-.46)*52.;
        vec2 ribbon = vec2(flow.x*.003,flow.y*.021+sin(q.x*.031-clock*2.4)*.19);
        float silk = texture(flow_map,ribbon+.075*fold.rg).r;
        float lip = swell;
        float width = 10.;
        float tone = smoothstep(.18,.75,cloud);
        float hot = .0;
        if (form==CLOUD) {
            // Scalloped banks roll over each other while the finer grit
            // blows horizontally through them. Snow tumbles down instead.
            float roll = sin(flow.y*.082+curl.g*2.+clock*1.3);
            lip += 12.*roll-14.*smoothstep(25.,160.,h);
            width = 18.;
            float band = .62*silk+.38*noise_at(flow*vec2(.028,.31)+fold.rg*3.);
            tone += (band-.5)*(kind==SAND ? .42 : .18)+.13*roll;
            hot = smoothstep(.71,.95,band)*smoothstep(.36,.7,cloud)*.46;
        } else if (form==FIRE) {
            float flame = texture(flow_map,flow/vec2(216.,65.)+curl.rg*.17).g;
            lip += 41.*(flame-.46);
            tone = smoothstep(.33,.74,cloud+.38*(flame-.5));
            hot = smoothstep(.53,.87,cloud+.22*flame)*1.18;
            if (kind==METEORS) {
                tone *= .57;
                hot *= .34;
            }
        } else if (form==LAVA || form==FLOOD) {
            // A curling crest over a low foot. The cooled plates on the
            // lava tear open along the blue channel of the shared flow map.
            float top = h + 13.*sin(clock*2.3+q.x*.04)+34.*(curl.r-.5);
            lip += 27.*sin(top*.064-.7)-36.*smoothstep(65.,140.,top);
            if (form==LAVA) {
                float vein = texture(flow_map,flow/vec2(238.,135.)+.23*fold.rg).b;
                float melt = smoothstep(.35,.73,vein*.44+cloud+.24*(silk-.5));
                float smoke = smoothstep(76.,139.,top);
                tone = mix(.09+1.52*melt,.23*cloud,smoke);
                hot = (1.-smoke)*melt*(.20+.73*vein+.31*silk);
            } else {
                float foam = smoothstep(.48,.79,.56*silk+.44*curl.g);
                tone = .26+.41*cloud+.36*silk+.13*sin(h*.08+fold.g*5.);
                hot = foam*(.32+.83*smoothstep(-100.,0.,q.x));
            }
        } else if (form==FRACTURE) {
            float ledge = hash(vec2(floor(flow.y/24.),4.));
            lip = 41.*(ledge-.5)+swell*.65;
            tone = .21+.57*floor(cloud*5.)*.25+.19*ledge;
            hot = smoothstep(.42,.88,fold.b)*(.19+.78*curl.r);
            if (kind==SHARDS) hot += .61*smoothstep(.52,.85,curl.b);
            width = 4.;
        } else if (form==ARC) {
            // Each branch follows the same slower trunk. Vary its lateral
            // displacement continuously so there is no strobing on/off cycle.
            float trunk = (noise_at(vec2(q.y*.035,clock*2.))-.5)*52.;
            float fork = (noise_at(vec2(q.y*.14,clock*3.))-.5)*16.;
            lip = trunk+fork;
            float wire = abs(q.x-lip+43.+43.*sin(q.y*.052+clock)+fork*1.6);
            float branch = abs(wire-64.*smoothstep(.28,.82,fold.r));
            hot = 1.38*exp(-wire*.7)+.74*exp(-wire*.13)+.92*exp(-branch*1.1);
            tone *= .62;
            width = 3.;
        } else if (form==PULSE) {
            lip = -min(55.,h*h*.0017)+fold.g*14.;
            float band = fract((q.x-lip)*.025-clock*1.15);
            float ticks = step(.23,fract(q.y/13.+.5*floor(q.x/40.)));
            hot = exp(-band*14.)*(.38+.75*ticks);
            tone = .14+.48*band+.21*cloud;
            width = 5.;
        } else if (form==EXHAUST) {
            vec2 jet = flow*vec2(.016,.13);
            float stream = noise_at(jet+vec2(0.,fold.r));
            lip = 75.*(stream-.5)+swell*.52;
            float cones = abs(abs(fract(jet.x)-.5)-abs(fract(jet.y*.2)-.5));
            tone = stream;
            hot = stream*stream+.46*exp(-cones*13.);
        } else if (form==RIFT) {
            float twist = sin(h*.045+clock+fold.r*3.);
            lip = swell*.6+14.*twist;
            float spiral = abs(sin(q.x*.071+twist+clock*2.));
            tone *= .22;
            hot = exp(-spiral*8.)*(.23+.77*curl.r);
        } else if (form==THORNS) {
            float vine = q.y+19.*sin(q.x*.045-clock*2.)+12.*fold.r;
            float spine = abs(fract(vine*.022)-.5);
            float thorn = abs(fract((q.x-clock*28.)*.039+spine*.54)-.5);
            float barb = max(0.,.34-thorn*2.2);
            lip = 46.*(1.-smoothstep(.0,.3,spine))+swell*.58-14.;
            tone = mix(.61*cloud,.94-spine,1.-smoothstep(.09,.14,spine-barb));
            hot = .54*exp(-abs(spine-barb-.12)*41.);
            width = 3.;
        }
        // At board height the crest intersects the actual loss boundary,
        // including during jumps. Only its outer folds and spray run ahead.
        float d = mix(p.x,q.x-lip,smoothstep(0.,62.,abs(p.y-front.y)));
        float body = 1.-smoothstep(-width,width,d);
        float rim = exp(-abs(d)/(form==CLOUD ? 16. : 5.));
        float mist = exp(-abs(d)*.041)*(.24+.52*curl.g);
        float wisp = smoothstep(.49,.84,silk+.27*cloud)*(1.-smoothstep(0.,94.,abs(d-12.)));
        float edge = (form==ARC || form==PULSE || form==RIFT) ? 1.32 : .67;
        hot += rim*(edge+.28*fold.g)+.36*wisp+(contrast ? .85*exp(-abs(d)*.43) : 0.);
        vec3 color = mix(dark,tint,clamp(tone,0.,1.));
        color += light*hot*(dim ? .46 : 1.);
        float alpha = max(body*(.64+.34*tone),mist+rim*.52+.41*wisp);
        if (form==ARC) alpha = max(alpha,hot);
        alpha = min(1.,alpha)*(1.-smoothstep(106.,180.,p.x));
        layer = vec4(color*alpha,alpha);
    }
    if (!still && wind>.001) {
        // Let wisps leave the curl and race ahead in uneven gusts. The
        // loose material travels at a different speed inside each gust.
        vec2 stream = mix(p,q,.22);
        float gust = noise_at(vec2(stream.y*.018,clock*.83))-.5;
        stream.y += (12.+19.*gust)*sin(stream.x*.026-clock*2.8+stream.y*.019);
        vec2 blown = stream-velocity*clock;
        vec2 dust = texture(flow_map,blown/vec2(225.,48.)).rg;
        float wisp = smoothstep(.48,.79,.58*dust.x+.42*dust.y+.17*gust);
        float haze = wind*(.035+.13*dust.y+.28*wisp);
        layer = mix(layer,vec4(mix(tint,light,.46*wisp),1.),haze);
        vec4 fleck = spray(mix(p,q,.14),kind,velocity,dark,tint,light);
        layer = mix(layer,vec4(fleck.rgb,1.),wind*fleck.a*(.67+.20*wisp+.13*dust.y));
    }
    return layer;
}

void fragment() {
    float approach = 1.-smoothstep(240.,1200.,front.w);
    float drift = (1.-smoothstep(0.,.18,SCREEN_UV.x))*(.32+.54*approach);
    float wind = max(drift,1.-smoothstep(8.,197.,point.x))*smoothstep(-278.,-65.,point.x);
    vec4 layer = hazard(1,point,wind);
    if (transition<1.) layer = mix(hazard(0,point,wind),layer,transition);
    ALBEDO = layer.rgb/max(.001,layer.a)*(dim ? .68 : 1.);
    // Keep Ren visible when spray curls around the board on a close chase.
    float clear = 1.-smoothstep(8.,37.,length(point-vec2(front.w,front.y+16.)));
    ALPHA = layer.a*(1.-.8*clear*smoothstep(0.,24.,front.w));
}
