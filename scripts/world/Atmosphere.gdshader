shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
uniform vec3 tint : source_color;
uniform vec3 sun_dir;

void vertex() {
    // Keep the halo circular under the tilted orthographic camera.
    POSITION = PROJECTION_MATRIX*(MODELVIEW_MATRIX[3]+vec4(VERTEX.xy*length(MODEL_MATRIX[0].xyz),0.,0.));
}

void fragment() {
    vec2 p = (UV-.5)*vec2(2.54,-2.54);
    float height = max(0.,length(p)-1.);
    vec3 light = mat3(VIEW_MATRIX)*sun_dir;
    float day = smoothstep(-.45,.65,dot(p,light.xy));
    ALBEDO = tint;
    ALPHA = (.08+.92*day)*(.32*exp(-height*57.)+.13*exp(-height*13.))
            *(1.-smoothstep(.17,.27,height));
}
