shader_type spatial;
uniform sampler2D detail : filter_nearest, repeat_enable;
uniform sampler2D alternate : filter_nearest, repeat_enable;
uniform bool metal;
uniform bool deck;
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
    float grit = clamp(value*2.,.28,1.62);
    vec3 paint = pow(COLOR.rgb,vec3(2.2));
    ALBEDO = paint * mix(1.,grit,deck ? .42 : .64);
    ROUGHNESS = metal ? .78-value*.39 : .9;
    METALLIC = metal ? .18 : 0.;
    if (deck && plane.z > .95 && pos.z > 32.9) EMISSION = paint*.32;
}
