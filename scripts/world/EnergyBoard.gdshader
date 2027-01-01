shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled;
uniform float clock;
uniform float power;
uniform float opacity;
uniform float contact = 0.;
uniform float charge = 1.;
uniform vec3 mineral : source_color = vec3(1.);
// Kicktail rise and power match the sampled deck. Pattern 0 is the stock field.
uniform vec4 profile = vec4(3.3,6.,0.,0.);
varying vec3 local;

void vertex() {
    local = VERTEX;
}

void fragment() {
    float x = local.x;
    float tip = pow(abs(x)/22.,profile.y);
    float y = local.y-profile.x*tip;
    float wave = sin(x*.39+clock*6.+local.z*.28);
    float phase = x*.42+clock*4.;
    if (profile.z == 1.) wave = 2.4*abs(sin(phase))-1.;
    if (profile.z == 2.) wave = sin(phase)+.64*sin(phase*2.-local.z);
    if (profile.z == 3.) wave = 1.65*asin(sin(phase))*.64;
    if (profile.z == 4.) wave = cos(abs(x)*.85-clock*5.)*1.85;
    if (profile.z == 5.) wave = .8*sign(local.z);
    if (profile.z == 6.) wave = sin(phase*.6)*2.*cos(local.z*.42);
    float line_y = y-.46*wave;
    float arc_y = y+sin(x*.61-clock*8.)*1.48;
    float line = 1.-smoothstep(.04,.44+min(.34,.42*fwidth(line_y)),abs(line_y));
    float arc = 1.-smoothstep(.03,.29+min(.35,.42*fwidth(arc_y)),abs(arc_y));
    float rim = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),1.7);
    float current = .5+.5*cos(.62*x-clock*11.+local.z*.7);
    float field = mix(.19,.61,current);
    float edge = smoothstep(.16,.84,rim)+tip*.72;
    // The conductors fork around the seal and meet at each kicktail.
    float across = abs(local.z);
    float path = across-4.8+2.3*tip;
    float trace = 1.-smoothstep(.12,.58,abs(path));
    float turn = clamp((abs(x)-8.)*.66,0.,2.);
    float bus = 1.-smoothstep(.04,.37,abs(path+turn));
    float cuts = smoothstep(-.22,.26,cos((abs(x)+across*.36)*1.57));
    float surge = pow(max(0.,cos(.21*x-clock*6.)),8.);
    float spine = (1.-smoothstep(.46,1.25,abs(local.z)))*surge;
    // Show the courier seal on the underside as the board rolls through a flip.
    vec2 emblem = abs(local.xz);
    float diamond = abs(emblem.x+emblem.y-3.);
    float wings = abs(emblem.y-1.7+.22*(emblem.x-4.));
    float seal = (1.-smoothstep(.17,.74,diamond))+
        (1.-smoothstep(.16,.66,wings))*smoothstep(3.,4.,emblem.x)*(1.-smoothstep(8.,9.,emblem.x));
    seal *= smoothstep(.5,1.8,-y);
    float wire = edge+arc*.46+trace*(.36+cuts*.5)+bus*.58;
    if (profile.w > 0.) wire += .9*(1.-smoothstep(.08,.55,abs(across-2.4)))*cuts;
    float core = line*(.64+surge)+spine+edge*.48+seal;
    float energy = (field+1.25*wire+1.18*core)*(.58+power*.68);
    // Let the scenery show through the field while keeping the currents distinct.
    ALPHA = clamp(opacity*(.52+edge+line*.55+arc*.32+trace*.5+seal*.5),0.,1.);
    // Graphite inserts cup the curved rail without covering the central field.
    float tab = abs(x)-.54*y;
    float aa = clamp(.5*fwidth(tab),.06,.62);
    vec2 cut = abs(vec2(tab-14.,y))-vec2(4.15,1.51);
    float border = max(max(cut.x,cut.y),.71*(cut.x+cut.y+.59));
    float rail = 1.-smoothstep(-aa,aa,border);
    rail *= smoothstep(4.9,6.35,across);
    float inlay = 1.-smoothstep(-aa,aa,min(abs(tab-12.85)-.79,abs(tab-15.28)-.42));
    float stud = 1.-smoothstep(.12,.54,length(vec2(abs(tab-14.)-3.22,y)));
    energy += 1.67*power*(edge*.61+arc*.55+trace*.46+line*.66+seal);
    // The rounded tips and rim used to saturate well before the centerline.
    // Reserve white for thin wires, with a cool return in the stock glass.
    float sheen = energy/(1.52+energy);
    float hot = max(seal,max(line,.86*arc));
    float lip = smoothstep(.64,.94,rim);
    vec3 glass = profile.z == 0. ? mix(vec3(.15,.41,.64),vec3(.89,.97,1.),sheen) : mineral;
    ALBEDO = glass*(sheen*(.48+.97*sheen)+.38*hot+.32*lip)
        + vec3(.29,.32,.36)*(hot+.57*lip+.25*trace*cuts);
    // A dark return just inside the edge separates the power traces from
    // bright skies. Break the conductor into short contacts at either end.
    float gap = abs(path+.67);
    float shoulder = smoothstep(.35,1.69,abs(y));
    float blur = clamp(.48*fwidth(path),.035,.46);
    float inset = (1.-smoothstep(.09,.24+blur,gap))*shoulder;
    float terminals = smoothstep(10.,13.,abs(x))*(1.-smoothstep(18.,20.,abs(x)));
    float contact_pad = trace*cuts*terminals*shoulder;
    ALBEDO = mix(ALBEDO,vec3(.027,.067,.103),inset*.78);
    ALBEDO += (mineral*.42+vec3(.19,.21,.23))*contact_pad;
    ALPHA = max(ALPHA,opacity*.91*inset);
    // Follow the kicktail around the cap even on a tall, thin fitted deck.
    float cap = tip+.015625*across*across;
    float seam = smoothstep(.58,.82,tip)*(1.-smoothstep(.025,.092,abs(cap-.88)));
    ALBEDO *= 1.-.59*seam;
    ALPHA = max(ALPHA,opacity*(.44+.34*sheen));
    float bevel = smoothstep(-.41-aa,-.25+aa,border);
    vec3 insert = vec3(.018,.03,.052)+.036*mineral+.064*smoothstep(-1.,1.5,y);
    insert += vec3(.16,.21,.26)*bevel*(.63+.27*y);
    ALBEDO = mix(ALBEDO,insert+glass*(1.14*inlay+.75*stud),rail);
    if (profile.w >= 2.) ALBEDO = mix(ALBEDO,vec3(1.3,.68,.13),rail*inlay);
    ALPHA = max(ALPHA,min(1.,opacity*rail*1.22));
    // Trace the lower edge in the deck's own curved coordinates. The dark
    // runner separates the field from luminous rail caps, even on a slide.
    float runner = contact*smoothstep(-.74,.48,-y)*smoothstep(2.8,5.3,across);
    ALBEDO = mix(ALBEDO,vec3(.009,.018,.043)+mineral*.024,runner);
    ALPHA = max(ALPHA,runner*min(1.,opacity*1.75));
    if (charge < 1.) {
        vec3 cell = floor(local * .55);
        float noise = fract(sin(dot(cell,vec3(12.9898,78.233,37.719)))*43758.5453);
        float remaining = charge - (.52*abs(x)/22. + .48*noise);
        if (remaining < 0.) discard;
        ALBEDO += (mineral+vec3(.7))*(1.-smoothstep(0.,.09,remaining));
    }
}
