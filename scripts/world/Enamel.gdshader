shader_type spatial;
#include "res://scripts/world/BattleWear.gdshaderinc"

uniform vec3 pigment : source_color = vec3(1.);
uniform float lamp = 0.;
uniform bool scenery = false;
uniform bool unit_part = true;
uniform vec2 breeze = vec2(0.);
varying vec3 local;
varying vec3 extent;
varying vec3 face;

void vertex() {
	local = VERTEX;
	extent = vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));
	if (!unit_part) {
		local = vec3(0.);
		extent = vec3(1.);
	}
	face = NORMAL;
	if (scenery && breeze.y > 0. && INSTANCE_CUSTOM.w != 0.) {
		// Work relative to the plant's foot so parallax never moves the wave.
		vec4 plant = INSTANCE_CUSTOM;
		mat3 model = mat3(MODEL_MATRIX);
		float h = clamp((plant.x + (model*VERTEX).y)/plant.y,0.,1.15);
		float phase = plant.z;
		float gust = breeze.y*(.48+.37*sin(phase-breeze.x*2.1)+.15*sin(phase*3.-breeze.x*3.7));
		float current = .68*sin(phase-breeze.x*1.3+h*1.9);
		float shift = abs(plant.w)*plant.y*h*h*(plant.w < 0. ? current : gust);
		// Instance bases are orthogonal with nonuniform scale.
		VERTEX += (vec3(shift,0.,0.)*model)/(extent*extent);
	}
}

float fleck(vec2 p) {
	vec3 q = fract(vec3(p.xyx)*vec3(.1031,.1030,.0973));
	q += dot(q,q.yzx+33.33);
	return fract((q.x+q.y)*q.z);
}

void fragment() {
	// Project in part space so chips stay attached through spins and moving platforms.
	vec3 axis = abs(face);
	vec2 uv = axis.z >= max(axis.x,axis.y) ? local.xy : (axis.x > axis.y ? local.zy : local.xz);
	vec2 span = axis.z >= max(axis.x,axis.y) ? extent.xy : (axis.x > axis.y ? extent.zy : extent.xz);
	vec2 p = uv*span;
	float grain = fleck(floor(p*.68));
	float up = clamp(local.y+.5,0.,1.);
	float rim = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
	vec3 base = pigment;
	if (scenery) {
		base = pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
		float band = fleck(vec2(floor((p.y+.18*p.x)/6.),0.));
		ALBEDO = base*mix(vec3(.54,.65,.82),vec3(1.27,1.19,1.08),up)*(.85+.21*band+.09*grain);
		EMISSION = base*(.09+.23*rim)*up;
		ROUGHNESS = .88;
	} else {
		vec2 border = (.5-abs(uv))*span;
		float edge = 1.-smoothstep(.15,1.12,min(border.x,border.y));
		float bevel = step(.02,min(axis.z,max(axis.x,axis.y)));
		float wear = max(edge,bevel)*smoothstep(3.,10.,min(span.x,span.y));
		float chip = wear*smoothstep(.69,.98,grain);
		vec3 coat = base*mix(vec3(.59,.69,.84),vec3(1.26,1.17,1.06),up)*(.91+.18*grain);
		// Recessed panel breaks and paired fasteners on large fabricated faces.
		if (span.x > 36. && span.y > 11.) {
			float joint = abs(fract(p.x/48.+.5)*48.-24.);
			coat *= .53+.47*smoothstep(.35,1.35,joint);
			float stud = length(vec2(joint-4.,border.y-3.));
			coat = mix(coat,vec3(.22,.28,.34),1.-smoothstep(.6,1.35,stud));
		}
		ALBEDO = mix(coat,vec3(.42,.49,.55),chip*.68);
		METALLIC = .16+.51*chip;
		ROUGHNESS = .52+.18*grain-.24*wear;
		EMISSION = base*lamp + (base+.065)*(.34*wear*up+.39*rim);
		battle_wear(p+span*.73,ALBEDO,ROUGHNESS,EMISSION);
	}
}
