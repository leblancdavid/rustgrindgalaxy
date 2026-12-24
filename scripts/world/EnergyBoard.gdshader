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
    float wave = sin(x*.44+clock*7.+local.z*.28);
    float line = 1.-smoothstep(.12,.73,abs(y-.64*wave));
    float arc = 1.-smoothstep(.08,.54,abs(y+sin(x*.72-clock*9.)*1.65));
    float rim = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),1.7);
    float current = .5+.5*cos(.62*x-clock*11.+local.z*.7);
    vec3 field = mix(vec3(.012,.08,.87),vec3(.01,.75,1.2),current);
    float edge = clamp(rim*2.4+line+tip,0.,1.);
    ALBEDO = (field+edge*vec3(.16,.88,1.35)+line*vec3(.85,.7,.4)+arc*.36)*(.52+power*.66);
    // Let the scenery show through the field while keeping the currents distinct.
    ALPHA = clamp(opacity*(.42+edge*.78+line*.32+arc*.5),0.,1.);
    if (charge < 1.) {
        vec3 cell = floor(local * .55);
        float noise = fract(sin(dot(cell,vec3(12.9898,78.233,37.719)))*43758.5453);
        float remaining = charge - (.52*abs(x)/22. + .48*noise);
        if (remaining < 0.) discard;
        ALBEDO += vec3(.7,1.5,1.8)*(1.-smoothstep(0.,.09,remaining));
    }
}
