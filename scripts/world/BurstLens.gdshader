shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled;

// Negative while idle. The attack timer drives the entire cue, including slows and pauses.
instance uniform float charge = -1.;
instance uniform bool dim = false;
instance uniform bool sensor = false;

float edge(float d) {
    float aa = max(.035, fwidth(d)*.55);
    return 1.-smoothstep(-aa,aa,d);
}

void fragment() {
    vec2 p = (UV-.5)*vec2(24.,-12.);
    vec2 a = abs(p);
    float t = max(charge,0.);
    float ready = smoothstep(.62,.98,t);

    // Faceted red glass in a dark socket. A thin glint catches on the lower lip.
    float rim = max(max(a.x-2.42,a.y-1.39),a.x+a.y-3.28);
    float glass = sensor ? 0. : edge(rim+.37);
    vec3 ink = vec3(.012,.009,.023);
    vec3 red = mix(vec3(.52,.012,.029),vec3(1.65,.081,.018),step(0.,charge));
    vec3 color = mix(ink,red*(.82-.36*p.y),glass);
    color += vec3(.52,.21,.12)*edge(abs(p.y+.69)-.12)*glass;
    float alpha = sensor ? 0. : edge(rim);

    // Three raked vents feed the muzzle, lighting from the small inner tip out.
    // Their positions stay fixed so the count also reads with motion reduced.
    if (charge>=0.) {
        float y = sensor ? p.y+.08*p.x : p.y-.28*max(p.x-2.,0.);
        float x = sensor ? p.x+.34*y-.74 : p.x-.39*y;
        float cell = clamp(round((9.6-x)/2.46),0.,2.);
        float vent = max(abs(x-(9.6-2.46*cell))-.76,abs(y)-1.12-.37*cell);
        float lit = smoothstep(.29*cell-.07,.29*cell+.09,t);
        vec3 heat = mix(vec3(1.1,.027,.015),vec3(1.94,.48,.065),cell*.5);
        heat *= .95+.14*y;
        heat += vec3(.54,.31,.11)*edge(abs(y-.72-.37*cell)-.13);
        float casing = edge(vent-.38);
        color = mix(color,mix(ink,heat,edge(vent)*lit),casing);
        alpha = max(alpha,casing);

        // A single pointed highlight at full charge, without a repeating flash.
        float star = min(a.x/(p.x<0. ? 8.6 : 3.9)+a.y/.59,a.x/.62+a.y/3.6);
        float shine = edge(star-1.)*ready*(dim ? .32 : 1.);
        color += vec3(1.8,.79,.23)*(shine+glass*t*.52);
        alpha = max(alpha,shine);
        if (dim) color = min(color,vec3(1.,.49,.18));
    }
    ALBEDO = color;
    ALPHA = alpha;
}
