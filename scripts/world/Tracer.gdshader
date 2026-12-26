shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_disabled;

void fragment() {
    float t = UV.x;
    float width = abs(UV.y-.5+.19*sin(t*6.28)*(1.-t));
    float plume = 1.-smoothstep(0.,.02+.43*t,width);
    float thread = 1.-smoothstep(.01,.02+.11*t,width);
    ALBEDO = vec3(1.65,.028,.025)*plume + vec3(1.35,.39,.1)*thread;
    ALPHA = t*plume;
}
