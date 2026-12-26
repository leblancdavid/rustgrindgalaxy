// The pigment sheets store paint variation in perceptual space. Preserve
// the palette of the model; the relief sheet is linear XY normal + roughness.
uniform sampler2DArray pigments : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray relief_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float finish_layer;

// Indices in FinishMap, shared by terrain and instanced props.
const float PANEL = 2.;
const float CARBON = 5.;
const float COPPER = 6.;
const float BASALT = 7.;
const float MASONRY = 9.;
const float MOSS = 11.;
const float REEF = 12.;
const float LEAF = 13.;
const float BARK = 14.;
const float CRYSTAL = 15.;
const float SCALES = 16.;
const float CANVAS = 17.;
const float ARMOR = 18.;
const float INLAY = 19.;
const float CANOPY = 20.;
const float LICHEN = 21.;
const float TIMBER = 22.;
const float BRAID = 23.;
const float CHITIN = 24.;
const float MEMBRANE = 25.;
const float SPORE = 26.;
const float NACRE = 27.;

vec3 surface_finish(vec2 uv, float layer, float amount, vec3 position,
                    inout vec3 paint, inout vec3 normal, inout float roughness) {
    vec3 sample_at = vec3(uv,layer);
    vec3 tint = texture(pigments,sample_at).rgb;
    vec3 data = texture(relief_map,sample_at).rgb;
    float value = dot(tint,vec3(.25,.58,.17));
    vec3 variation = vec3((value-.49)*1.42)+(tint-value)*.87;
    paint *= max(vec3(.19),1.+amount*variation);
    roughness = mix(roughness,data.b,.74*amount);

    // Projection derivatives supply the local tangent frame on extruded
    // cliffs and instanced hulls, including mirrored and sloping faces.
    vec3 dx = dFdx(position), dy = dFdy(position);
    vec2 du = dFdx(uv), dv = dFdy(uv);
    vec3 a = cross(dy,normal), b = cross(normal,dx);
    vec3 t = a*du.x+b*dv.x, s = a*du.y+b*dv.y;
    float inv = sign(dot(dx,a))*inversesqrt(max(1.e-12,max(dot(t,t),dot(s,s))));
    vec2 tilt = (2.*data.rg-1.)*(.72*amount);
    normal = normalize(normal+(tilt.x*t+tilt.y*s)*inv);
    return tint;
}
