shader_type canvas_item;
uniform float charge = 1.;
void fragment() {
	vec2 cell = floor(UV / TEXTURE_PIXEL_SIZE / 2.);
	float noise = fract(sin(dot(cell, vec2(12.9898,78.233))) * 43758.5453);
	float remaining = charge - (abs(UV.x-.5) + .5*noise);
	if (remaining < 0.) discard;
	if (charge < 1. && remaining < .1) COLOR.rgb = vec3(.65,1.,1.);
}
