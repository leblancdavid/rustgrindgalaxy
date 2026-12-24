shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, fog_disabled;

uniform vec3 sky;   // cloud, mist, sunlight
uniform vec3 storm; // rain, snow, sand
uniform vec2 travel;
uniform float clock;
uniform bool foreground = false;
uniform vec3 rider;
uniform vec3 horizon : source_color;
uniform vec2 depth_light; // reef, cave
uniform float drift;

float hash(vec2 p) {
    vec3 a = fract(vec3(p.xyx) * vec3(.1031, .1030, .0973));
    a += dot(a, a.yzx + 33.33);
    return fract((a.x + a.y) * a.z);
}

float haze(vec2 p) {
    vec2 i = floor(p);
    vec2 f = smoothstep(vec2(0.), vec2(1.), fract(p));
    return mix(mix(hash(i), hash(i+vec2(1,0)), f.x),
               mix(hash(i+vec2(0,1)), hash(i+vec2(1)), f.x), f.y);
}

float flecks(vec2 p, vec2 cell, vec2 half_size) {
    vec2 id = floor(p/cell);
    vec2 center = .25 + .5*vec2(hash(id), hash(id+23.));
    vec2 d = (fract(p/cell)-center)*cell / half_size;
    return (1.-smoothstep(.4,1.,length(d))) * (.45+.55*hash(id+56.));
}

vec4 distant_weather(vec2 screen) {
    vec2 p = screen + travel;
    vec2 cloud = (screen + travel*.36)/vec2(165.,46.);
    float wisps = .65*haze(cloud) + .35*haze(cloud*2.7+clock*.12);
    float cover = sky.x*(.065+.19*wisps)*smoothstep(-75.,155.,-screen.y);
    float fog = sky.y*(.085+.34*wisps);
    float sand = storm.z*(.13+.38*haze(p/vec2(190.,24.)));
    float ray = (screen.x+screen.y*.55+travel.x*.19)/73.;
    float shafts = sky.z*.23*smoothstep(.48,.92,haze(vec2(ray,clock*.07)))
                   *smoothstep(-110.,170.,-screen.y);
    float flakes = 0.;
    if (storm.x > .001) {
        vec2 rain = vec2(p.x-screen.y*.14,p.y-clock*420.);
        flakes += .76*storm.x*(flecks(rain,vec2(23.,46.),vec2(.82,10.))+
            .52*flecks(rain*1.51+vec2(0.,clock*116.),vec2(21.,44.),vec2(.9,9.)));
    }
    if (storm.y > .001) {
        vec2 snow = p-vec2(6.*sin(clock*1.7+p.y*.015),clock*53.);
        flakes += storm.y*(flecks(snow,vec2(32.),vec2(2.2))+
            .7*flecks(snow*1.7+vec2(0.,clock*31.),vec2(33.),vec2(1.6)));
    }
    if (storm.z > .001) {
        flakes += storm.z*flecks(p-vec2(clock*66.,clock*8.),vec2(51.,17.),vec2(11.,1.1));
    }
    vec3 dust = vec3(.86,.43,.13);
    vec3 mist = mix(vec3(.32,.42,.54),horizon,.19);
    mist = mix(mist,vec3(.059,.046,.135),depth_light.y);
    mist = mix(mist,vec3(.013,.12,.19),depth_light.x);
    vec3 color = vec3(.095,.13,.19)*cover + mix(mist,dust,storm.z)*fog
        + dust*sand + vec3(1.,.85,.5)*shafts + mix(vec3(.69,.84,1.),dust,storm.z)*flakes;
    float skyline = smoothstep(-155.,15.,screen.y+28.*wisps);
    float air = (.08+.18*wisps)*skyline;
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
        alpha += caustic;
    }
    float shade = depth_light.y*(.17+.25*smoothstep(-120.,145.,screen.y));
    color += shade*vec3(.013,.009,.042);
    alpha += shade;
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
        fleck += storm.z*flecks(p-vec2(clock*122.,clock*14.),vec2(116.,36.),vec2(23.,1.9));
    }
    // Keep broad wisps low in the frame, with clear air between gusts.
    float wisps = haze(p/vec2(170.,32.)+vec2(0.,clock*.1));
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
        weather = distant_weather(screen);
    }
    ALBEDO = weather.rgb;
    ALPHA = weather.a;
}
