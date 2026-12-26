shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
#include "res://scripts/world/RingDust.gdshaderinc"
uniform vec3 sun_dir;
uniform vec3 dust : source_color;
varying vec3 point;

void vertex() {
    // The plane is 3.6 planet radii across, with its normal on local Y.
    point = mat3(MODEL_MATRIX)*VERTEX/length(MODEL_MATRIX[0].xyz);
}

void fragment() {
    float r = length(point);
    float blur = max(.003,fwidth(r)*.55);
    float opacity = ring_dust(r,blur);
    // Test the ray from this grain toward the sun against the unit globe.
    float along = max(0.,dot(-point,sun_dir));
    float lit = smoothstep(.94,1.06,length(point+along*sun_dir));
    float fine = (1.-smoothstep(.008,.036,blur))*sin(374.*r);
    float grain = .78+.13*sin(79.*r)+.09*sin(161.*r)+.085*fine;
    vec3 ice = mix(dust,vec3(.95,.86,.7),.22+.16*cos(24.*r));
    ALBEDO = mix(dust*.14+vec3(.017,.019,.038),ice*grain,lit);
    ALPHA = opacity*(.85+.15*grain);
}
