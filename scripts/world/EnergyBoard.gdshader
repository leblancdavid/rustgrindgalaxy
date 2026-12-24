shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled;
uniform float clock;
uniform float power;
uniform float opacity;
uniform float charge = 1.;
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
    vec3 field = mix(vec3(.005,.035,.22),vec3(.01,.37,.62),current);
    float edge = smoothstep(.16,.84,rim)+tip*.72;
    // Twin conductors continue around the underside during a flip.
    float trace = 1.-smoothstep(.12,.58,abs(abs(local.z)-4.8+.9*tip));
    float cuts = smoothstep(.45,.68,fract((abs(x)+local.z*.36)/4.));
    float surge = pow(max(0.,cos(.21*x-clock*6.)),8.);
    float spine = (1.-smoothstep(.46,1.25,abs(local.z)))*surge;
    ALBEDO = (field + vec3(.1,.78,1.25)*(edge+arc*.46+trace*(.36+cuts*.5))
        + vec3(.82,1.12,1.18)*(line*(.64+surge)+spine+edge*.48))*(.58+power*.68);
    // Let the scenery show through the field while keeping the currents distinct.
    ALPHA = clamp(opacity*(.52+edge+line*.55+arc*.32+trace*.5),0.,1.);
    if (charge < 1.) {
        vec3 cell = floor(local * .55);
        float noise = fract(sin(dot(cell,vec3(12.9898,78.233,37.719)))*43758.5453);
        float remaining = charge - (.52*abs(x)/22. + .48*noise);
        if (remaining < 0.) discard;
        ALBEDO += vec3(.7,1.5,1.8)*(1.-smoothstep(0.,.09,remaining));
    }
}
