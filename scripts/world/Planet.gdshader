shader_type spatial;
render_mode unshaded, fog_disabled;
#include "res://scripts/world/RingDust.gdshaderinc"
#include "res://scripts/world/ValueNoise.gdshaderinc"
uniform vec3 sunlit : source_color;
uniform vec3 night : source_color;
uniform vec3 sun_dir;
uniform vec3 ring_normal = vec3(0.);
uniform vec3 coast : source_color = vec3(0.);
uniform vec3 summit : source_color = vec3(0.);
uniform vec4 craters[16];
uniform vec2 terrain_offset;
varying vec3 sphere;

void vertex() {
    sphere = NORMAL;
}

vec3 moon(vec3 point) {
    vec2 uv = point.xy/(1.28+point.z)+terrain_offset;
    float cliffs = noise_at(uv*6.)*.56+noise_at(uv*16.)*.28+noise_at(uv*51.)*.16;
    float grit = noise_at(uv*112.);
    float floor_tint = .38+.31*smoothstep(.39,.58,cliffs)+.14*grit;
    vec3 n = point;
    for (int i=0;i<16;i++) {
        vec3 delta = point-craters[i].xyz;
        float radius = length(delta)/craters[i].w+.065*(grit-.5);
        if (radius > 1.5) continue;
        float bowl = smoothstep(.22,.86,radius)*(1.-smoothstep(.86,1.02,radius));
        float lip = smoothstep(.94,1.05,radius)*(1.-smoothstep(1.05,1.47,radius));
        n += (.44*lip-.78*bowl)*delta/craters[i].w;
        floor_tint *= .67+.33*smoothstep(.6,.94,radius)+.24*lip;
        // Broken scree at the rim and a small, lit central rebound peak.
        float peak = 1.-smoothstep(.045,.28,radius+.08*(grit-.5));
        floor_tint += (.17*peak+.13*lip*grit)*smoothstep(.05,.16,craters[i].w);
        n += peak*delta*(3./craters[i].w);
    }
    float light = max(0.,dot(normalize(n),sun_dir));
    return mix(night*.48,sunlit,floor_tint*(.09+.84*light));
}

float shadow_of_rings(vec3 point) {
    float ring_shadow = 0.;
    float elevation = dot(ring_normal,sun_dir);
    if (abs(elevation) > .001) {
        float t = -dot(point,ring_normal)/elevation;
        float r = length(point+t*sun_dir);
        if (t > 0.) ring_shadow = ring_dust(r,.026+.014*t);
    }
    return ring_shadow;
}

// The landing chart renders a fixed hemisphere. High ground follows the main
// mineral, with the neighboring seam exposed in a narrow coastal shelf.
vec3 survey(vec3 point, float day) {
    vec2 p = point.xy/(1.+.62*point.z)+terrain_offset;
    vec2 curl = vec2(noise_at(p*4.),noise_at(p*5.+31.))-.5;
    vec2 q = p+.13*curl;
    float detail = noise_at(q*114.);
    float height = .48*noise_at(q*4.)+.25*noise_at(q*11.)+.14*noise_at(q*26.)
                 + .08*noise_at(q*56.)+.05*detail;
    float land = smoothstep(.46,.48,height);
    float shelf = smoothstep(.40,.46,height)*(1.-smoothstep(.47,.51,height));
    vec3 sea = mix(vec3(.008,.023,.079),coast*.21,smoothstep(.20,.48,height));
    vec3 rock = mix(sunlit*.32,sunlit*1.15,smoothstep(.47,.70,height))*(.7+.48*detail);
    if (dot(summit,summit)>0.) rock = mix(rock,summit,.77*smoothstep(.63,.75,height));
    vec3 ground = mix(sea,rock,land)+.29*coast*shelf;
    vec2 wind = p*vec2(5.,18.)+curl*1.65;
    float clouds = .59*noise_at(wind)+.27*noise_at(wind*2.9)+.14*noise_at(wind*6.8);
    float veil = .68*smoothstep(.55,.82,clouds)+.5*smoothstep(.79,.99,abs(point.y)+.1*clouds);
    float lights = smoothstep(.8,.98,detail)*shelf*(1.-day);
    // Let the cloud banks cast a narrow shadow on the coast. Project the
    // same wind field toward the light, including across a mineral boundary.
    float cloud_shadow = smoothstep(.51,.79,noise_at(wind+sun_dir.xy*vec2(.09,.21)));
    ground *= 1.-.27*cloud_shadow*day;
    float surf = 1.-smoothstep(.002,.013+min(.018,fwidth(height)),abs(height-.459));
    ground += mix(coast,vec3(.46,.81,.89),.56)*surf*(.19+.33*detail);
    vec3 lit = mix(ground,vec3(.93,.95,1.),veil)*(.13+day*(1.-.63*shadow_of_rings(point)));
    return lit+night*.42*(1.-day)+vec3(1.,.58,.17)*lights;
}

vec3 giant(vec3 point, float day) {
    vec3 n = point;
    n.y = dot(point,ring_normal);
    // Vary the storm latitude and wind field by destination. Curving cloud
    // filaments wrap around the storm and compress toward the limb.
    vec2 flow = n.xy/(1.+.42*point.z)+terrain_offset;
    float eddy = noise_at(flow*vec2(6.,15.))-.5;
    float wisps = noise_at(flow*vec2(14.,58.)+eddy*2.);
    vec2 storm = (n.xy-vec2(-.31,.23+.13*sin(terrain_offset.x)))*vec2(1.,2.2);
    float vortex = length(storm);
    // Shear the belts around a single storm. Use a Cartesian spiral so the
    // sunlit edge has no angular seam, even on the large ship window.
    float turn = 17.*vortex;
    float spiral = dot(storm,vec2(cos(turn),sin(turn)));
    float cyclone = 1.-smoothstep(.13,.39,vortex);
    float latitude = n.y + .025*sin(8.*n.x+4.*n.y)
                     + .014*sin(23.*n.x+11.*n.y) + .14*exp(-19.*vortex*vortex)
                     + .039*eddy+.009*(wisps-.5)+.29*spiral*cyclone;
    float bands = .54 + .15*sin(latitude*18.) + .08*sin(latitude*53.)
                  + .12*smoothstep(.55,.85,sin(latitude*31.));
    bands += .065*sin(98.*latitude+sin(n.x*17.)) + .19*exp(-7.*vortex)*cos(54.*vortex);
    float light = day*(1.-.71*shadow_of_rings(point));
    float thread = noise_at(vec2(flow.x*33.+eddy,latitude*115.+1.75*wisps));
    float foam = smoothstep(.57,.92,wisps+.18*(thread-.5))*smoothstep(.42,.72,bands);
    bands += .105*(thread-.5)+.08*foam;
    vec3 clouds = mix(sunlit*vec3(.74,.51,.58),sunlit,clamp(bands,0.,1.));
    clouds = mix(clouds,vec3(1.,.9,.77),.24*foam+.09*smoothstep(.67,.8,bands));
    float eye = vortex+.017*eddy+.011*(thread-.5);
    clouds *= .7+.3*smoothstep(.01,.083,eye);
    clouds = mix(clouds,vec3(1.,.86,.65),.24*(1.-smoothstep(.01,.053,abs(eye-.094))));
    return mix(night*(.39+.52*bands),clouds,clamp(bands*light*1.12,0.,1.));
}

void fragment() {
    vec3 point = normalize(sphere);
    float day = smoothstep(-.16,.96,dot(point,sun_dir));
    float limb = pow(1.-clamp(normalize(NORMAL).z,0.,1.),3.);
    vec3 surface;
    if (dot(coast,coast)>0.) surface = survey(point,day);
    else if (dot(ring_normal,ring_normal)>.5) surface = giant(point,day);
    else surface = moon(point);
    float dusk = 1.-smoothstep(.015,.29,abs(dot(point,sun_dir)-.08));
    ALBEDO = surface + (sunlit+vec3(.03,.043,.11))*.043*dusk
             + limb*(sunlit+.11)*(.07+.68*day)
             + vec3(.14,.24,.32)*limb*limb*(.34+day);
}
