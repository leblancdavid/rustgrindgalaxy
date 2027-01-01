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
const float SANDSTONE = 8.;
const float MASONRY = 9.;
const float ICE = 10.;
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
const float BULKHEAD = 28.;
const float RADIATOR = 29.;
const float SOLAR = 30.;
const float FRIEZE = 31.;
const float FAULT = 32.;
const float FROND = 33.;
const float PRISM = 34.;
const float POLYP = 35.;
const float CLADDING = 36.;
const float HEAT_SHIELD = 37.;
const float DECK_PLATE = 38.;
const float INSULATION = 39.;

// Painted doors, ribs and stone carvings fit whole repeats to a part.
// Stretch a single stamp over a small fitting, repeat along tall columns.
vec2 fitted_panel(vec2 uv, vec2 span) {
    float pitch = clamp(min(span.x,span.y)*1.3,24.,82.);
    return (uv*vec2(1.,-1.)+.5)*max(vec2(1.),round(span/pitch));
}

// The same winged parcel is painted on the suit and the mining ship.
vec3 courier_seal(vec3 paint, vec2 q) {
    float parcel = abs(q.x)*2.65+abs(q.y)-.94;
    float wing = max(abs(abs(q.x)-.68)-.32+.17*(.53-q.y),abs(q.y-.3)-.21);
    float feather = max(abs(abs(q.x)-.56)-.19+.17*(-.11-q.y),abs(q.y+.24)-.12);
    float d = min(parcel,min(wing,feather));
    float pixel = clamp(.55*fwidth(d),.002,.5);
    return mix(paint,vec3(.91,.81,.58),1.-smoothstep(-pixel,pixel,d));
}

// Three recessed slots with a satin lip. Works on curved and planar armor.
vec3 intake(vec3 paint, vec2 q) {
    float pixel = max(.002,.55*fwidth(q.x));
    vec2 slot = vec2(q.x-clamp(round(q.x/.56),-1.,1.)*.56,q.y);
    slot.y -= clamp(slot.y,-.64,.64);
    float d = length(slot*vec2(1.,.55));
    float cut = 1.-smoothstep(.134-pixel,.134+pixel,d);
    float lip = 1.-smoothstep(.19-pixel,.19+pixel,d);
    return mix(paint*(1.+.34*lip),vec3(.009,.014,.023),cut);
}

void finish_color(vec3 tint, float roughness_map, float amount, inout vec3 paint, inout float roughness) {
    float value = dot(tint,vec3(.25,.58,.17));
    vec3 variation = vec3((value-.49)*1.42)+(tint-value)*.87;
    paint *= max(vec3(.19),1.+amount*variation);
    roughness = mix(roughness,roughness_map,.74*amount);
}

vec3 surface_finish(vec2 uv, float layer, float amount, vec3 position,
                    inout vec3 paint, inout vec3 normal, inout float roughness) {
    vec3 sample_at = vec3(uv,layer);
    vec3 tint = texture(pigments,sample_at).rgb;
    vec3 data = texture(relief_map,sample_at).rgb;
    finish_color(tint,data.b,amount,paint,roughness);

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
