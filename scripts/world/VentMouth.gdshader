shader_type spatial;
render_mode unshaded, cull_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform bool molten;
uniform float clock;
uniform float phase;
uniform float burst;
varying float swell;
varying float radius;
varying float foam;

void vertex() {
    vec2 p = UV*2.-1.;
    float t = clock*(molten ? .91 : 1.47)+phase;
    float churn = noise_at(6.*p+vec2(sin(t),-t*2.6));
    radius = length(p)+.09*(churn-.5);
    // Flow breaks over the lip in ripples, with a larger wave on contact.
    float wave = sin(22.*radius-8.*t+churn*3.)*.5+.5;
    float pulse = sin(PI*burst)*(1.-smoothstep(.04,.36,abs(radius-.92*(1.-burst))));
    float cone = 1.-smoothstep(.06,.62,radius);
    float lip = 1.-smoothstep(.02,.3,abs(radius-.56-.07*wave));
    swell = cone*(.38+.83*churn)+lip*churn*.48+pulse*.53;
    foam = wave*lip+churn*.31+pulse;
    VERTEX.y += (molten ? 29. : 22.)*swell+wave*1.9-6.*smoothstep(.79,1.,radius);
}

void fragment() {
    if (radius>.97) discard;
    float t = clock*(molten ? .91 : 1.47)+phase;
    vec2 cell = (UV-.5)*(21.+3.*sin(radius*13.-t*4.));
    float grit = noise_at(cell+vec2(t,-t));
    float heat = clamp(.69*swell+.16*foam+grit*.19,0.,1.);
    if (molten) {
        float crust = smoothstep(.32,.64,grit+.39*heat);
        ALBEDO = mix(vec3(.073,.009,.012),mix(vec3(1.19,.028,.004),vec3(1.95,.68,.09),heat*heat),crust);
    } else {
        float froth = smoothstep(.73,1.13,.78*grit+.43*foam+.19*swell);
        ALBEDO = mix(mix(vec3(.006,.12,.25),vec3(.02,.67,1.),heat),vec3(.76,1.13,1.32),froth);
    }
}
