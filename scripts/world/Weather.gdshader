shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, fog_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"
#include "res://scripts/world/Sunlight.gdshaderinc"

uniform vec3 sky;   // cloud, mist, sunlight
uniform vec3 storm; // rain, snow, sand
uniform vec2 travel;
uniform float clock;
uniform bool foreground = false;
uniform vec3 rider;
uniform vec3 horizon : source_color;
uniform vec2 depth_light; // reef, cave
uniform float drift;

float flecks(vec2 p, vec2 cell, vec2 half_size) {
    vec2 id = floor(p/cell);
    vec2 center = .25 + .5*vec2(hash(id), hash(id+23.));
    float size = hash(id+56.);
    vec2 d = (fract(p/cell)-center)*cell / (half_size*(.49+.64*size));
    return (1.-smoothstep(.28,1.,length(d))) * (.26+.74*size);
}

// Sparse suspended bubbles, each with a crescent facing the water surface.
float bubbles(vec2 p) {
    vec2 cell = vec2(56.,69.);
    vec2 id = floor(p/cell);
    float seed = hash(id);
    vec2 offset = .15+.7*vec2(hash(id+4.),hash(id+60.));
    vec2 q = (fract(p/cell)-offset)*cell/(1.2+seed*2.3);
    float edge = 1.-smoothstep(.08,.36,abs(length(q)-.78));
    float gleam = 1.-smoothstep(.12,.38,length(q+vec2(.35,.49)));
    return (gleam+edge*(.29-.18*q.y))*.39*seed;
}

vec4 distant_weather(vec2 screen, vec2 origin) {
    vec2 p = screen + travel;
    vec2 cloud = (screen + travel*.36)/vec2(165.,46.);
    float wisps = .65*noise_at(cloud) + .35*noise_at(cloud*2.7+clock*.12);
    float cover = sky.x*(.065+.19*wisps)*smoothstep(-75.,155.,-screen.y);
    float fog = sky.y*(.065+.28*wisps);
    float sand = storm.z*(.08+.34*noise_at(p/vec2(190.,24.)));
    // Shared slant with the destination sun. Break broad light into narrow
    // shafts in clear weather, letting the fog pick up their outer edges.
    float ray = (screen.x+screen.y*sunlight.x+travel.x*.19)/73.;
    float rays = smoothstep(.42,.91,noise_at(vec2(ray,drift*.07)));
    float streaks = noise_at(vec2(ray*6.4,drift*.09));
    float shafts = (.16*sky.z+.068*sky.y)*rays*(.44+.88*streaks)
                   *smoothstep(-132.,164.,-screen.y)*(1.-depth_light.y);
    if (sunlight.z > .001) {
        vec2 world = origin+vec2(screen.x,-screen.y);
        shafts += sunlight.z*light_gap(world)*.145*smoothstep(-92.,147.,-screen.y);
    }
    float flakes = 0.;
    if (storm.x > .001) {
        vec2 rain = vec2(p.x-screen.y*.14,p.y-clock*420.);
        flakes += .53*storm.x*(flecks(rain,vec2(23.,46.),vec2(.82,10.))+
            .52*flecks(rain*1.51+vec2(0.,clock*116.),vec2(21.,44.),vec2(.9,9.)));
    }
    if (storm.y > .001) {
        vec2 snow = p-vec2(6.*sin(clock*1.7+p.y*.015),clock*53.);
        flakes += storm.y*(flecks(snow,vec2(32.),vec2(2.2))+
            .7*flecks(snow*1.7+vec2(0.,clock*31.),vec2(33.),vec2(1.6)));
    }
    if (storm.z > .001) {
        vec2 gust = p-vec2(clock*66.,clock*8.);
        gust.y += sin(gust.x*.036+clock)*2.6+1.8*wisps;
        flakes += storm.z*(.23+.66*wisps)*flecks(gust,vec2(51.,17.),vec2(11.,1.1));
    }
    vec3 dust = vec3(.86,.43,.13);
    vec3 mist = mix(vec3(.32,.42,.54),horizon,.19);
    mist = mix(mist,vec3(.059,.046,.135),depth_light.y);
    mist = mix(mist,vec3(.013,.12,.19),depth_light.x);
    vec3 color = vec3(.095,.13,.19)*cover + mix(mist,dust,storm.z)*fog
        + dust*sand + mix(vec3(1.,.89,.7),horizon,.32)*shafts + mix(vec3(.69,.84,1.),dust,storm.z)*flakes;
    float skyline = smoothstep(-155.,15.,screen.y+28.*wisps);
    float air = (.08+.15*wisps)*skyline;
    vec3 glow = mix(vec3(.08,.14,.28),horizon*.46, .25+.52*wisps);
    color += air*glow;
    float alpha = cover+fog+sand+shafts+flakes+air;
    if (depth_light.x > .001) {
        // Refracted light fans out from the surface behind the playable plane.
        float u = (screen.x+travel.x*.43+screen.y*.36)*.024;
        float wave = u+.32*sin(u*1.76+drift*.59)+.16*sin(u*3.7-drift*.44);
        float band = pow(.5+.5*cos(wave*2.),4.)+.35*pow(.5+.5*sin(wave*7.),6.);
        float caustic = depth_light.x*band*smoothstep(-160.,255.,-screen.y)*(.17+.26*wisps);
        color += vec3(.11,.69,.84)*caustic;
        float surface = smoothstep(78.,230.,-screen.y);
        float water = (.18+.43*surface)*depth_light.x;
        float ripples = noise_at(vec2(u*2.,screen.y*.21)+wave*.7+drift*.36);
        color += vec3(.011,.099,.164)*water
            + vec3(.032,.29,.34)*surface*depth_light.x*(.36+.46*streaks+.46*ripples);
        vec2 current = screen+travel*.82+vec2(3.*sin(u+drift),drift*19.);
        float air_glints = depth_light.x*bubbles(current);
        color += vec3(.46,.96,1.)*air_glints;
        alpha += caustic+water+air_glints;
    }
    if (depth_light.y > .001) {
        float ceiling = smoothstep(0.,135.,-screen.y);
        float shade = depth_light.y*(.12+.29*smoothstep(-120.,145.,screen.y));
        vec2 cave = (screen+travel*.34)/vec2(102.,52.);
        float pool = smoothstep(.32,.92,noise_at(cave)+.24*wisps);
        float sparks = flecks(screen+travel*.57-vec2(0.,drift*8.),vec2(26.,21.),vec2(1.2,1.5));
        vec3 glow_color = mix(vec3(.018,.12,.24),vec3(.21,.043,.38),wisps);
        color += shade*vec3(.013,.009,.042)+depth_light.y*glow_color*pool
            *(.16+.36*ceiling+sparks*1.6);
        alpha += shade;
    }
    return vec4(color/max(alpha,.001),min(alpha,.92));
}

vec4 near_weather(vec2 screen, float height) {
    vec2 p = screen + travel + vec2(273.,119.);
    float fleck = 0.;
    if (storm.x > .001) {
        vec2 rain = vec2(p.x-screen.y*.15,p.y-clock*660.);
        fleck += storm.x*flecks(rain,vec2(54.,96.),vec2(1.45,18.));
    }
    if (storm.y > .001) {
        vec2 snow = p-vec2(13.*sin(clock*1.5+p.y*.012),clock*91.);
        fleck += storm.y*flecks(snow,vec2(74.,68.),vec2(4.6,4.2));
    }
    if (storm.z > .001) {
        vec2 gust = p-vec2(clock*122.,clock*14.);
        gust.y += 2.6*sin(gust.x*.032+clock);
        fleck += storm.z*.73*flecks(gust,vec2(116.,36.),vec2(23.,1.9));
    }
    // Keep broad wisps low in the frame, with clear air between gusts.
    float wisps = noise_at(p/vec2(170.,32.)+vec2(0.,clock*.1));
    float veil = (.17*sky.y+.16*storm.z)*smoothstep(.26,.89,wisps)*(1.-smoothstep(-115.,50.,height));
    vec3 dust = vec3(.95,.52,.17);
    vec3 color = mix(vec3(.74,.88,1.),dust,storm.z)*fleck*.58
               + mix(vec3(.48,.56,.64),dust,storm.z)*veil;
    float alpha = fleck*.58+veil;
    return vec4(color/max(alpha,.001),min(alpha,.56));
}

void fragment() {
    vec2 screen = (UV-.5)*vec2(1800.,540.);
    vec4 weather;
    if (foreground) {
        weather = near_weather(screen, VERTEX.y);
        vec2 offset = VERTEX.xy-(VIEW_MATRIX*vec4(rider,1.)).xy;
        weather.a *= mix(.16,1.,smoothstep(18.,68.,length(offset)));
    } else {
        weather = distant_weather(screen,MODEL_MATRIX[3].xy);
    }
    ALBEDO = weather.rgb;
    ALPHA = weather.a;
}
