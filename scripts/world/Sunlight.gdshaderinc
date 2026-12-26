// Project along the destination sun. The veil uses the same XY plane
// as the road, so strips of light reach the same place as the camera moves.
uniform vec4 sunlight; // slope, wind displacement, strength, reef weight

float light_gap(vec2 point) {
    float u = (point.x-point.y*sunlight.x-sunlight.y)/93.;
    float canopy = noise_at(vec2(u,4.));
    float fingers = noise_at(vec2(u*4.7,11.));
    return smoothstep(.31,.76,canopy*.72+fingers*.28)*(.51+.49*fingers);
}
