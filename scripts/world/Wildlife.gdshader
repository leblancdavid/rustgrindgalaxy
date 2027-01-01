shader_type spatial;

uniform sampler2DArray coats : filter_linear_mipmap_anisotropic, repeat_enable;
uniform int coat_layer;

// AnimalSurface in RegionalWildlife.cs
const int BRUSH = 1;
const int FEATHERS = 2;
const int SCALES = 3;
const int SHELL = 4;
const int SKIN = 6;
const int MEMBRANE = 7;

varying vec3 local;
varying vec3 plane;

void vertex() {
    // The animal faces +X. Comb the fur back and down toward the tail.
    float span = coat_layer == FEATHERS || coat_layer == SCALES ? 7.5 : (coat_layer == SHELL ? 14. : 10.);
    local = -VERTEX*(1.+UV2.x)/span;
    plane = NORMAL;
}

void fragment() {
    vec4 detail = vec4(.5, .5, .5, .22);
    vec3 slope = vec3(0.);
    if (coat_layer == BRUSH) {
        // The sweep unwraps along the centerline, even where the tip curls.
        detail = texture(coats,vec3(UV,float(BRUSH)));
        slope = TANGENT*(2.*detail.r-1.)+BINORMAL*(2.*detail.g-1.);
    } else if (coat_layer >= 0) {
        // Blend projections on round cheeks and backs. Each joint carries
        // its own coordinates through a turn, a flap or a stretch.
        vec3 w = plane*plane;
        w *= w;
        w /= max(dot(w,vec3(1.)),.0001);
        float layer = float(coat_layer);
        vec4 end = texture(coats,vec3(local.zy,layer));
        vec4 top = texture(coats,vec3(local.xz,layer));
        vec4 side = texture(coats,vec3(local.xy,layer));
        detail = end*w.x+top*w.y+side*w.z;
        vec3 gradient = vec3(0., .5-end.g, .5-end.r)*w.x
                      + vec3(.5-top.r, 0., .5-top.g)*w.y
                      + vec3(.5-side.r, .5-side.g, 0.)*w.z;
        mat3 basis = mat3(VIEW_MATRIX)*MODEL_NORMAL_MATRIX;
        slope = basis*(2.*gradient)/max(length(basis*plane),.001);
    }
    // Carbon marks the pupils on the flying animals' combined body meshes.
    bool eye = coat_layer < 0 || round(COLOR.a*255.) == 5.;
    bool soft = !eye && coat_layer <= FEATHERS;
    // Fine fur on the muzzle gives way to bare skin at the nose. Keep the
    // beak, feet, inner ears and horns smooth within the same rigid mesh.
    float smooth_part = eye ? 1. : UV2.y;
    float contrast = coat_layer == SCALES ? .89 : (soft ? .96 : 1.21);
    float grain = (1.-smooth_part)*(detail.b-.5);
    vec3 color = pow(clamp(COLOR.rgb,vec3(0.),vec3(1.)),vec3(2.2));
    ALBEDO = color*(1.+contrast*grain);
    ROUGHNESS = eye ? .16 : mix(detail.a,.44,smooth_part);
    SPECULAR = eye ? .54 : (soft ? .16 : .32);
    float lift = smoothstep(-.62,.68,NORMAL.y);
    NORMAL = normalize(NORMAL+(soft ? .39 : .54)*(1.-smooth_part)*(slope-NORMAL*dot(NORMAL,slope)));
    float rim = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),2.);
    vec3 sheen = soft ? vec3(.13,.12,.11) : vec3(.055,.08,.11);
    if (coat_layer == SKIN || coat_layer == MEMBRANE) sheen += vec3(.025,.08,.11);
    if (!eye) {
        ALBEDO *= mix(vec3(.71,.75,.86),vec3(1.06,1.04,.99),lift);
        if (soft) sheen *= .48+lift*(.94+.48*grain);
        else sheen += vec3(.025,.076,.069)*lift;
        // A raised lock catches light above its shadowed root. The shorter
        // highlights on wet scales move across the skin as the animal banks.
        float relief = (1.-smooth_part)*smoothstep(.0,.31,abs(grain));
        ALBEDO *= 1.+relief*sign(grain)*(soft ? .18 : .13);
        if (soft) {
            sheen += vec3(.18,.15,.13)*relief*lift;
        } else {
            vec3 ray = reflect(-VIEW,NORMAL);
            float sky = 1.-smoothstep(.05,.38,abs(ray.y-.27*ray.x-.63));
            sheen += vec3(.18,.29,.34)*sky*(1.-detail.a);
        }
    }
    EMISSION = ALBEDO*(.18+.27*rim)+sheen*rim;
}
