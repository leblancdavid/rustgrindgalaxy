shader_type spatial;
render_mode unshaded, shadows_disabled;

// Each fill rises from the bottom fitting. Keep the bubbles round and the
// surface highlight the same thickness as the liquid column changes height.
uniform float clock;
uniform bool dim;
instance uniform float tank;
varying vec2 p;
varying flat float height;

void vertex() {
    height = length(MODEL_MATRIX[1].xyz);
    p = vec2(VERTEX.x*10.,(VERTEX.y+.5)*height);
}

void fragment() {
    float edge = abs(p.x)*.2;
    float depth = height-p.y;
    float surface = depth-.64+.48*edge*edge;
    float aa = max(.06,fwidth(p.y)*.48);
    vec3 fluid = mix(vec3(.006,.18,.18),vec3(.038,.93,.36),exp(-depth*.16));
    fluid *= 1.17-.85*pow(edge,3.);
    float glint = 1.-smoothstep(.26,.37+aa,abs(surface));
    for (int i=0; i<5; i++) {
        float k = float(i)+tank*3.14;
        float y = mod(clock*(3.+1.25*sin(k*5.))+k*9.8,22.);
        float x = 2.2*sin(7.*k)+.44*sin(y*.67+k);
        float r = length(p-vec2(x,y));
        glint += (1.-smoothstep(.21,.43+aa,r))*smoothstep(.8,2.,surface)*smoothstep(0.,1.,y);
    }
    float reflection = 1.-smoothstep(.17,.41+aa,abs(p.x-3.1));
    ALBEDO = (fluid+vec3(.54,1.,.69)*glint+vec3(.28,.44,.5)*reflection)*(dim ? .64 : 1.);
}
