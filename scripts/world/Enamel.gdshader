shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"
#include "res://scripts/world/BattleWear.gdshaderinc"

uniform vec3 pigment : source_color = vec3(1.);
uniform float lamp = 0.;
uniform bool scenery = false;
uniform bool unit_part = true;
uniform vec2 breeze = vec2(0.);
// World XY, signed strength, radius. Shared by all flexible trackside batches.
uniform vec4 board_wake = vec4(0.);
uniform vec4 mob_wake = vec4(0.);
varying vec3 local;
varying vec3 extent;
varying vec3 face;
varying vec3 finish_position;

float slipstream(vec2 root, vec4 wake) {
	vec2 delta = root-wake.xy;
	delta.x += sign(wake.z)*wake.w*.28;
	delta.y *= 1.6;
	return wake.z*(1.-smoothstep(0.,max(1.,wake.w),length(delta)));
}

void vertex() {
	impact_uv = impact_coords(VERTEX);
	local = VERTEX;
	extent = vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));
	finish_position = VERTEX*extent;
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
		if (abs(MODEL_MATRIX[3].z) < 38. && abs(plant.w) > .1) {
			vec2 root = MODEL_MATRIX[3].xy-vec2(0.,plant.x);
			float push = slipstream(root,board_wake)+slipstream(root,mob_wake);
			shift += clamp(push,-1.3,1.3)*min(plant.y*.55,17.)*h;
		}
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
	vec2 projected = axis.z >= max(axis.x,axis.y) ? finish_position.xy :
		(axis.x > axis.y ? finish_position.zy : finish_position.xz);
	projected.y *= -1.;
	float layer = scenery ? round(COLOR.a*255.) : finish_layer;
	float pitch = layer == PANEL ? 108. : layer >= BASALT ? 55. : 33.;
	if (layer == ARMOR) pitch = 17.;
	if (layer == CANVAS) pitch = 12.;
	if (layer == SCALES) pitch = 24.;
	if (layer == INLAY) pitch = scenery ? 39. : 16.;
	if (layer == BRAID) pitch = 15.;
	if (layer >= CHITIN) pitch = scenery ? 49. : 21.;
	if (layer == TIMBER) projected = (extent.y > extent.x ? projected.yx : projected)*vec2(.84,2.35);
	float depth = smoothstep(60.,scenery ? 535. : 185.,-MODEL_MATRIX[3].z);
	vec3 base = pigment;
	if (scenery) {
		base = pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
		float band = fleck(vec2(floor((p.y+.18*p.x)/6.),0.));
		// Cool and soften the distant silhouettes; keep the trackside trim crisp.
		base = mix(base,vec3(dot(base,vec3(.25,.63,.12))),.28*depth);
		vec3 value = mix(vec3(.44,.56,.75),vec3(1.27,1.19,1.08),up);
		ALBEDO = base*value*(.86+.19*band+.06*grain)*(1.-.27*depth);
		EMISSION = base*(.07+.19*rim)*up + vec3(.009,.015,.032)*depth;
		ROUGHNESS = .88;
		// Keep grain legible at the middle ridge. Local offsets break up identical
		// samples on adjacent parts without sliding as the parallax layers move.
		bool crown = layer == CANOPY;
		vec2 texel = projected/pitch;
		if (layer == PANEL) texel = projected/74.+vec2(.25,.17);
		else if (layer == BARK) texel = (extent.x > extent.y ? projected.yx : projected)/vec2(38.,82.);
		else if (crown) texel = projected/62.+fract(extent.xy*vec2(.193,.371));
		else if (layer == LICHEN) texel = projected/77.+fract(extent.xy*.177);
		else if (layer >= BASALT && layer <= CRYSTAL) texel += fract(extent.xy*vec2(.371,.197));
		float strength = layer >= COPPER ? mix(1.15,.78,depth) : mix(.86,.42,depth);
		vec3 tint = surface_finish(texel,layer,strength,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
		if (layer == PANEL || layer == COPPER) {
			float oxide = texture(pigments,vec3(projected/vec2(46.,79.),COPPER)).g;
			float scuff = smoothstep(.46,.6,oxide+.08*grain);
			ALBEDO = mix(ALBEDO,ALBEDO*vec3(1.59,.83,.54),scuff*.63);
			METALLIC = .29-.21*scuff;
			ROUGHNESS += .15*scuff;
		} else if (layer == BASALT || layer == MASONRY) {
			// Light mineral specks and a darker cleft in the large facing stones.
			float flecks = texture(pigments,vec3(projected/23.,MASONRY)).g;
			ALBEDO *= .72+.57*flecks+.25*smoothstep(.52,.64,tint.g);
		} else if (layer == LICHEN) {
			float sprout = smoothstep(.31,.57,tint.g);
			ALBEDO = mix(ALBEDO,base*vec3(1.09,1.43,.64)*(.54+up),sprout*.56);
			EMISSION += vec3(.12,.082,.017)*smoothstep(.56,.81,tint.r)*up;
		} else if (layer == TIMBER || layer == BRAID) {
			ALBEDO *= .69+.74*tint.g;
			EMISSION += base*(.13+.27*rim)*tint.r;
		} else if (layer == BARK) {
			float fiber = smoothstep(.18,.4,tint.r);
			ALBEDO *= vec3(1.36,1.09,.94)*(.63+.74*fiber);
		} else if (layer == REEF) {
			// Pick out the mouths of the sponges in blue light. Let the
			// smaller pores recede on the dark rock and distant branches.
			float pores = smoothstep(.23,.56,tint.r-.27*tint.b);
			ALBEDO *= .7+.64*tint.g;
			EMISSION += base*vec3(.26,.105,.083)*up;
			EMISSION += vec3(.09,.035,.019)*pores*(.18+.82*up)*(1.-.7*depth);
		} else if (layer == MEMBRANE) {
			float vein = smoothstep(.14,.39,tint.r);
			ALBEDO *= .48+.68*vein;
			EMISSION += base*vein*(.12+.4*up);
		} else if (layer == SPORE || layer == NACRE) {
			float mark = smoothstep(.57,.82,tint.g);
			ALBEDO = mix(ALBEDO,base*1.33+vec3(.2,.15,.09),mark*.6);
			EMISSION += (base+.14)*(.17+.41*up)*mark;
		}
		// Transmitted light along a leaf's veins and inside exposed quartz.
		if (crown) {
			float buds = smoothstep(.47,.8,tint.g)*(.26+.74*up);
			ALBEDO *= mix(vec3(.77,.87,.98),vec3(1.76,1.43,.73),buds);
			EMISSION += base*(vec3(.62,.94,.52)*tint.g*up*.43+.19*buds);
		} else if (layer == LEAF) {
			EMISSION += base*vec3(.83,1.,.56)*tint.g*up*.39;
			// Resolve the midrib and secondary veins only on broad, upright blades.
			float width = max(.008,fwidth(local.x));
			float spine = 1.-smoothstep(.01,.04+width,abs(local.x));
			float ribs = abs(fract(6.*local.y-2.7*abs(local.x))-.5);
			float vein = 1.-smoothstep(.015,.07+width,ribs);
			float detail = smoothstep(1.2,1.8,extent.y/extent.x)*(1.-smoothstep(.045,.25,width));
			ALBEDO *= 1.+detail*(.72*spine+.38*vein);
			EMISSION += base*detail*(.23*spine+.09*vein);
		} else if (layer == CRYSTAL) {
			EMISSION += vec3(.19,.08,.47)*(.14+.86*rim)*tint.b*up;
			ROUGHNESS *= .65;
		} else if (layer == INLAY) {
			float gold = smoothstep(.18,.48,tint.r-tint.b);
			ALBEDO = mix(ALBEDO,vec3(.71,.36,.09),gold*.74);
			METALLIC = gold*.66;
			EMISSION += vec3(.19,.085,.027)*gold*(1.-.74*depth);
		}
	} else {
		vec2 border = (.5-abs(uv))*span;
		float edge = 1.-smoothstep(.15,1.12,min(border.x,border.y));
		float bevel = step(.02,min(axis.z,max(axis.x,axis.y)));
		float wear = max(edge,bevel)*smoothstep(3.,10.,min(span.x,span.y));
		float chip = wear*smoothstep(.69,.98,grain);
		if (layer != COPPER && lamp == 0.) base = rider_paint(base);
		vec3 coat = base*mix(vec3(.59,.69,.84),vec3(1.26,1.17,1.06),up)*(.91+.18*grain);
		// Recessed panel breaks and paired fasteners on large fabricated faces.
		if (layer < BASALT && span.x > 36. && span.y > 11.) {
			float joint = abs(fract(p.x/48.+.5)*48.-24.);
			coat *= .53+.47*smoothstep(.35,1.35,joint);
			float stud = length(vec2(joint-4.,border.y-3.));
			coat = mix(coat,vec3(.22,.28,.34),1.-smoothstep(.6,1.35,stud));
		}
		ALBEDO = mix(coat,vec3(.42,.49,.55),chip*.68);
		METALLIC = (layer < BASALT && layer != CARBON) || layer == ARMOR ? .16+.51*chip : 0.;
		ROUGHNESS = .52+.18*grain-.24*wear;
		EMISSION = base*lamp + (base+.065)*(.34*wear*up+.39*rim);
		float sky_edge = smoothstep(.14,.87,NORMAL.y-.32*NORMAL.x);
		EMISSION += vec3(.075,.16,.24)*sky_edge*(.28+.72*wear);
		EMISSION *= 1.-.81*depth;
		float strength = layer >= SCALES ? 1.12 : (layer == PANEL || layer >= BASALT ? .81 : .48);
		vec3 tint = surface_finish(projected/pitch,layer,strength*(1.-.44*depth),VERTEX,ALBEDO,NORMAL,ROUGHNESS);
		if (layer == CHITIN) {
			float ridge = smoothstep(.54,.81,tint.g);
			ALBEDO *= .89+.37*ridge;
			EMISSION += vec3(.024,.11,.16)*(rim+.41*ridge);
			ROUGHNESS = .34-.11*ridge;
		} else if (layer == MEMBRANE) {
			float vein = smoothstep(.14,.39,tint.r);
			ALBEDO *= .48+.68*vein;
			EMISSION += base*vein*(.11+.25*rim);
		} else if (layer == SPORE || layer == NACRE) {
			float mark = smoothstep(.58,.85,tint.g);
			ALBEDO = mix(ALBEDO,base*.85+vec3(.42,.38,.29),.78*mark);
			EMISSION += (base+.19)*mark*.4;
			if (layer == NACRE) EMISSION += vec3(.05,.26,.33)*rim;
		} else if (layer == SCALES) {
			float lip = smoothstep(.54,.79,tint.g);
			EMISSION += vec3(.047,.18,.24)*lip*(.34+rim);
			ROUGHNESS = mix(ROUGHNESS,.26,lip);
		} else if (layer == INLAY) {
			float gold = smoothstep(.18,.48,tint.r-tint.b);
			ALBEDO = mix(ALBEDO,vec3(.85,.46,.11),gold*.87);
			METALLIC = gold*.7;
		} else if (layer == ARMOR) {
			// Exposed metal on the stamped return catches a narrow sky reflection.
			float bare = smoothstep(.025,.084,tint.b-tint.r);
			METALLIC += .42*bare;
			ALBEDO = mix(ALBEDO,vec3(.32,.38,.45),bare*.67);
			EMISSION += vec3(.14,.23,.35)*sky_edge*(.38+wear)+base*.09;
		} else if (layer == CANVAS) {
			ROUGHNESS = max(.74,ROUGHNESS);
			EMISSION *= .36;
		}
		battle_wear(p+span*.73,ALBEDO,ROUGHNESS,METALLIC,EMISSION);
	}
}
