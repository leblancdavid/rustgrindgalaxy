shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;

instance uniform vec4 tint : source_color = vec4(1.,.27,.19,1.);

void fragment() {
    // The dark ceramic lip stays legible against a fireball. Keep the fins
    // outside it and a single hot aperture centered on the collision box.
    vec2 p = (UV-.5)*17.;
    float r = length(p*vec2(.97,1.1))+.12*max(0.,-p.x);
    float aa = clamp(.57*fwidth(r),.09,.65);
    float shell = 1.-smoothstep(4.63-aa,4.63+aa,r);
    float lens = 1.-smoothstep(3.1-aa,3.1+aa,r);
    float bevel = 1.-smoothstep(.14,.29+aa,abs(r-3.97));
    float crest = smoothstep(-1.1,2.7,p.x-.54*p.y);
    float slit = length(vec2(p.x*.73,p.y*1.14));
    float core = 1.-smoothstep(.64,1.85+aa,slit);
    float aura = .19*(1.-smoothstep(4.7,7.95,r));
    vec3 casing = vec3(.016,.007,.019)+tint.rgb*bevel*(.06+.61*crest);
    vec3 heat = tint.rgb*(1.31+.61*crest)+vec3(1.8,1.36,.76)*core;
    ALBEDO = mix(tint.rgb,mix(casing,heat,lens),shell);
    ALPHA = max(shell,aura);
}
