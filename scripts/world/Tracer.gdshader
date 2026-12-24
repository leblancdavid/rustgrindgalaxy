shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_disabled;

void fragment() {
    float t = UV.x;
    float width = abs(UV.y-.5);
    float plume = 1.-smoothstep(0.,.08+.38*t,width);
    float thread = 1.-smoothstep(.01,.04+.09*t,width);
    ALBEDO = vec3(1.3,.028,.025)*plume + vec3(.68,.22,.08)*thread;
    ALPHA = t*plume;
}
