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
    float line = 1.-smoothstep(.06,.5,abs(y-.46*wave));
    float arc = 1.-smoothstep(.04,.36,abs(y+sin(x*.61-clock*8.)*1.48));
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
    float rail = 1.-smoothstep(-aa,aa,max(abs(tab-14.)-4.15,abs(y)-1.51));
    rail *= smoothstep(4.9,6.35,across);
    float inlay = 1.-smoothstep(-aa,aa,min(abs(tab-12.85)-.79,abs(tab-15.28)-.42));
    float stud = 1.-smoothstep(.12,.54,length(vec2(abs(tab-14.)-3.22,y)));
    energy += 1.67*power*(edge*.61+arc*.55+trace*.46+line*.66+seal);
    // Compress white highlights so the currents remain distinct on a bare board.
    ALBEDO = mineral*energy*.88/(1.+.22*energy*min(mineral.r,min(mineral.g,mineral.b)))
        + vec3(.32)*core;
    vec3 insert = vec3(.028,.044,.077)+.08*mineral+.12*smoothstep(-1.,1.5,y);
    ALBEDO = mix(ALBEDO,insert+mineral*(1.36*inlay+.61*stud),rail);
    if (profile.w >= 2.) ALBEDO = mix(ALBEDO,vec3(1.3,.68,.13),rail*inlay);
    ALPHA = max(ALPHA,opacity*rail*.89);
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
