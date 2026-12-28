shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled;
uniform float clock;
uniform float power;
uniform float opacity;
uniform float charge = 1.;
uniform vec3 mineral : source_color = vec3(1.);
varying vec3 local;

void vertex() {
    local = VERTEX;
}

void fragment() {
    float x = local.x;
    float tip = pow(abs(x)/22.,6.);
    float y = local.y-3.3*tip;
    float wave = sin(x*.39+clock*6.+local.z*.28);
    float line = 1.-smoothstep(.06,.5,abs(y-.46*wave));
    float arc = 1.-smoothstep(.04,.36,abs(y+sin(x*.61-clock*8.)*1.48));
    float rim = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),1.7);
    float current = .5+.5*cos(.62*x-clock*11.+local.z*.7);
    float field = mix(.19,.61,current);
    float edge = smoothstep(.16,.84,rim)+tip*.72;
    // Twin conductors continue around the underside during a flip.
    float trace = 1.-smoothstep(.12,.58,abs(abs(local.z)-4.8+.9*tip));
    float cuts = smoothstep(.45,.68,fract((abs(x)+local.z*.36)/4.));
    float surge = pow(max(0.,cos(.21*x-clock*6.)),8.);
    float spine = (1.-smoothstep(.46,1.25,abs(local.z)))*surge;
    // Show the courier seal on the underside as the board rolls through a flip.
    vec2 emblem = abs(local.xz);
    float diamond = abs(emblem.x+emblem.y-3.);
    float wings = abs(emblem.y-1.7+.22*(emblem.x-4.));
    float seal = (1.-smoothstep(.17,.74,diamond))+
        (1.-smoothstep(.16,.66,wings))*smoothstep(3.,4.,emblem.x)*(1.-smoothstep(8.,9.,emblem.x));
    seal *= smoothstep(.5,1.8,-y);
    float wire = edge+arc*.46+trace*(.36+cuts*.5);
    float core = line*(.64+surge)+spine+edge*.48+seal;
    float energy = (field+1.25*wire+1.18*core)*(.58+power*.68);
    // Let the scenery show through the field while keeping the currents distinct.
    ALPHA = clamp(opacity*(.52+edge+line*.55+arc*.32+trace*.5+seal*.5),0.,1.);
    // Recess two ivory stripes into the rail at each kicktail.
    float tab = abs(x)-.54*y;
    float rail = smoothstep(9.,11.,tab)*(1.-smoothstep(17.,18.8,tab));
    rail *= (1.-smoothstep(1.07,1.8,abs(y)))*smoothstep(4.8,6.7,abs(local.z));
    float inlay = 1.-smoothstep(.32,.86,abs(abs(tab-14.)-1.32));
    energy = mix(energy,.36+1.5*inlay,rail*.91);
    energy += 1.67*power*(edge*.61+arc*.55+trace*.46+line*.66+seal);
    // Compress white highlights so the currents remain distinct on a bare board.
    ALBEDO = mineral*energy*.88/(1.+.22*energy*min(mineral.r,min(mineral.g,mineral.b)))
        + vec3(.32)*mix(core,inlay,rail);
    ALPHA = max(ALPHA,opacity*rail*.89);
    if (charge < 1.) {
        vec3 cell = floor(local * .55);
        float noise = fract(sin(dot(cell,vec3(12.9898,78.233,37.719)))*43758.5453);
        float remaining = charge - (.52*abs(x)/22. + .48*noise);
        if (remaining < 0.) discard;
        ALBEDO += (mineral+vec3(.7))*(1.-smoothstep(0.,.09,remaining));
    }
}
