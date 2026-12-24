// Only damaged actors bind a worn variant of their original material.
uniform float damage = 0.;

float pit(vec2 cell) {
    vec3 p = fract(cell.xyx*vec3(.1031,.103,.0973));
    p += dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z);
}

void battle_wear(vec2 p, inout vec3 coat, inout float rough, inout vec3 heat) {
    if (damage > .0) {
        float grit = pit(floor(p*2.2));
        vec2 uv = vec2(p.x*.65,p.y+.46*p.x);
        vec2 cell = floor((uv+4.)/9.);
        vec2 d = uv-9.*cell+vec2(pit(cell+2.)-.5,pit(cell+7.)-.5)*4.;
        float cut = abs(d.y+.22*abs(d.x)+.3*sin(3.*d.x)+.52*(grit-.5));
        float r = length(vec2(.48*d.x,cut*1.6));
        float size = sqrt(damage)*(1.3+pit(cell+19.)*2.6);
        float soot = 1.-smoothstep(.24*size,size+.85,r+grit*.57);
        float scratch = (1.-smoothstep(.04,.36,cut))*soot;
        coat = mix(coat,vec3(.016,.011,.014),soot*.96);
        coat = mix(coat,vec3(.46,.42,.37),scratch*grit);
        rough = mix(rough,.92,soot);
        heat += vec3(2.1,.24,.012)*smoothstep(.47,.9,damage)*scratch*grit;
    }
}
