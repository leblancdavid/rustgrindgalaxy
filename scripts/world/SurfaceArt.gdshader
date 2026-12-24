shader_type spatial;
uniform sampler2D detail : filter_nearest, repeat_enable;
uniform sampler2D alternate : filter_nearest, repeat_enable;
uniform bool metal;
uniform bool deck;
uniform bool frozen;
varying vec3 pos;
varying vec3 plane;

void vertex() {
    pos = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    plane = abs(MODEL_NORMAL_MATRIX*NORMAL);
}

void fragment() {
    vec2 uv = plane.z >= max(plane.x,plane.y) ? vec2(pos.x,-pos.y) :
              (plane.y > plane.x ? pos.xz : vec2(pos.z,-pos.y));
    uv /= vec2(textureSize(detail,0)) * (metal ? 1. : 1.35);
    float swap_tile = step(.5,fract(dot(floor(uv),vec2(.38197,.75488))));
    float value = mix(texture(detail,fract(uv)).r,texture(alternate,fract(uv)).r,swap_tile);
    if (frozen) {
        vec2 drift = mat2(vec2(.47,.26),vec2(-.26,.47))*uv;
        value = mix(value,texture(alternate,drift).r,.48);
    }
    float grit = clamp(value*2.,.28,1.62);
    vec3 paint = pow(COLOR.rgb,vec3(2.2));
    vec3 tint = mix(vec3(.70,.78,.96),vec3(1.19,1.10,.96),value);
    ALBEDO = paint * tint * mix(1.,grit,deck ? .48 : .64);
    ROUGHNESS = metal ? .78-value*.39 : (frozen ? .32 : .9);
    METALLIC = metal ? .18 : 0.;
    if (!metal) {
        // Broken strata wrap from the cliff onto the shoulder of natural trails.
        float seam = pos.y + 3.*sin(pos.x*.05) + value*3. + pos.z*.16;
        float bed = smoothstep(.72,.98,cos(seam*.31));
        ALBEDO *= 1. - .23*bed*(1.-plane.y);
        if (frozen) EMISSION = vec3(.08,.16,.24)*bed*value;
    } else if (deck) {
        if (plane.z > .95 && pos.z > 32.9) EMISSION = paint*.56;
        // Inlaid paired slashes on the near shoulder, clear of the grind line.
        if (plane.y > .62 && pos.z > 21. && pos.z < 29.) {
            float x = mod(pos.x-pos.z*.55,48.);
            float mark = 1.-smoothstep(1.,2.,min(abs(x-6.),abs(x-12.)));
            ALBEDO = mix(ALBEDO,vec3(.74,.79,.78),mark*.52);
        }
    }
}
