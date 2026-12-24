shader_type canvas_item;
uniform float charge;

void fragment() {
	// The bottom twelve rows of player_east contain the baked-in exhaust.
	if (UV.y >= .75) COLOR.a *= charge;
}
