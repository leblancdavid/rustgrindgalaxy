shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, shadows_disabled;
#include "res://scripts/world/ValueNoise.gdshaderinc"

uniform vec3 zenith : source_color;
uniform vec3 dusk : source_color;
uniform vec3 weather; // overcast, mist, sunlight
varying vec2 panorama;
uniform float seed_offset;
uniform float open_sky;
uniform float polar;
uniform float lumen;
uniform float sun_x;
uniform float sun_y = -.3;
uniform float night = 0.;
uniform bool orbital = false;
uniform bool ship_deck = false;
uniform sampler2D nebula_map : source_color, filter_linear, repeat_enable;

float billows(vec2 p) {
    float n = noise_at(p)*.57;
    p = mat2(vec2(1.8,1.1),vec2(-1.1,1.8))*p;
    n += .27*noise_at(p+31.);
    n += .12*noise_at(p*2.18);
    return n+.04*noise_at(p*4.72);
}

// Isolated, antialiased stars stay fixed to the panorama. They replace
// hundreds of small boxes that used to move with the nearby mountains.
vec3 star_field(vec2 p) {
    vec2 cell = floor(p);
    float n = hash(cell);
    vec2 delta = fract(p)-.2-.6*vec2(hash(cell+23.),hash(cell+97.));
    float d = length(delta);
    float w = max(.013,fwidth(p.x));
    float core = 1.-smoothstep(.009,.02+.95*w,d);
    float halo = 1.-smoothstep(0.,.12,d);
    // Reserve a narrow diffraction cross for the few brightest stars.
    // Let it vanish below pixel size when the view pulls back.
    vec2 rays = abs(delta)*vec2(1.,.75);
    float flare = (1.-smoothstep(.0,.013+w,min(rays.x,rays.y)))*halo;
    flare *= smoothstep(.969,.999,n)*(1.-smoothstep(.03,.09,w));
    vec3 tint = mix(vec3(.42,.68,1.),vec3(1.,.79,.53),hash(cell+11.));
    return tint*smoothstep(.69,.99,n)*(.95*core+.14*halo*halo+.64*flare);
}

void vertex() {
    panorama = VERTEX.xy*vec2(1.,-1.)/400.;
}

void fragment() {
    vec2 p = panorama+vec2(seed_offset,.5);
    // Only the ship's fixed window has a screen-sized star field.
    if (ship_deck) p = vec2((SCREEN_UV.x-.5)*VIEWPORT_SIZE.x/VIEWPORT_SIZE.y,SCREEN_UV.y);
    float light = smoothstep(.02,.65,p.y);
    vec3 stars = texture(nebula_map,vec2(p.x*.34+.35,p.y*.86+.19)).rgb;
    vec3 horizon = mix(zenith,dusk,(.19+.09*weather.z)*(1.-.68*night));
    float starlight = ship_deck ? 1. : .14+1.55*night;
    vec3 color = mix(zenith*.32,horizon*1.32,light);
    // A tilted band of dust, with a second, finer filament at its lit edge.
    vec2 band = vec2(p.x,p.y+.24*sin(1.8*p.x)+.04);
    float dust = billows(band*vec2(3.,9.));
    float stripe = 1.-smoothstep(.02,.31,abs(band.y-.15+.19*(dust-.5)));
    float lace = noise_at(band*vec2(19.,71.)+vec2(3.,6.)*dust);
    float filament = 1.-smoothstep(.012,.09,abs(dust+.085*lace-.56));
    color += (zenith+.1*dusk)*stripe*smoothstep(.29,.77,dust)*.88;
    color += dusk*.08*stripe*smoothstep(.57,.64,dust);
    color += stars*(.52+.09*weather.z)*(1.-.61*weather.x)*starlight;
    color += (dusk*.14+vec3(.035,.018,.072))*stripe*filament*(.34+.66*lace)*(1.-.74*weather.x);
    float bank = smoothstep(.38,.72,dust+.11*(lace-.5));
    color *= 1.-.31*stripe*(1.-bank);
    color += vec3(.031,.063,.096)*stripe*bank*filament*starlight*(1.-weather.x);
    color += star_field(p*21.)*(.83-.54*weather.x)*(1.-.7*light)*starlight;
    if (polar > .001) {
        float fold = .13*sin(4.3*p.x)+.034*sin(16.*p.x)+dust*.08;
        float curtain = p.y - .21 - fold;
        float strands = noise_at(vec2(p.x*118.+p.y*14.,1.));
        vec3 ice = mix(vec3(.25,.12,.83),vec3(.055,.92,.62),smoothstep(-.13,0.,curtain));
        float arc = smoothstep(-.22,0.,curtain)*(1.-smoothstep(.0,.034,curtain));
        float echo = curtain+.09+.06*cos(7.*p.x+.64*strands);
        arc += .37*smoothstep(-.16,0.,echo)*(1.-smoothstep(0.,.019,echo));
        color += ice*polar*(1.-.68*weather.x)*(.16+.27*strands)*arc;
    }
    if (lumen > .001) {
        float r = length(panorama-vec2(sun_x/400.,sun_y));
        float disc = 1.-smoothstep(.077,.081,r);
        vec3 daylight = mix(zenith*1.22,dusk,smoothstep(.015,.58,p.y));
        daylight += vec3(1.,.79,.42)*(.78*exp(-8.*r)+1.42*disc);
        color = mix(color,daylight,lumen*(1.-night));
    }
    if (orbital) {
        float nebula = billows(vec2(p.x*2.7,(p.y+p.x*.29)*6.));
        float cloud_light = smoothstep(.24,.82,nebula+.19*stripe);
        color = zenith*(.39+2.*cloud_light)+dusk*cloud_light*cloud_light*(.19+.56*dust);
        // A dark lane breaks up the gas. The star field stays sharp in
        // the negative space behind machinery and passing rocks.
        float lane = smoothstep(.24,.72,nebula+.22*(lace-.5));
        color = color*(.16+.39*lane) + stars*(.36+.46*lane) + star_field(p*23.)*.68;
        color += (vec3(.067,.085,.16)+.19*dusk)*filament*cloud_light*lace;
    }
    ALBEDO = mix(zenith*(.47+.78*light+.25*dust),color,open_sky);
}
