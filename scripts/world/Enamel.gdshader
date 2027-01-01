shader_type spatial;
#include "res://scripts/world/SurfaceMaps.gdshaderinc"
#include "res://scripts/world/BattleWear.gdshaderinc"

uniform vec3 pigment : source_color = vec3(1.);
uniform float lamp = 0.;
uniform bool scenery = false;
uniform bool unit_part = true;
// Center and spacing in the part's normalized X coordinate. Zero on plain parts.
instance uniform vec2 courier_bands = vec2(0.);
// Paired flanks, ends and upper surface of a unit shell (PanelPrint).
instance uniform vec3 panel_print = vec3(0.);
instance uniform bool end_intake = false;
instance uniform bool hazard_stripes = false;
// Linear lens color and SignalMark: forward, launch, locked, up, check or caution.
instance uniform vec4 signal_mark = vec4(0.);
// Lower left and span in mission units. Only rideable scenery carries arrows.
instance uniform vec4 ride_face = vec4(0.);
uniform vec3 wall_contact = vec3(0.);
uniform vec2 breeze = vec2(0.);
// World XY, signed strength, radius. Shared by all flexible trackside batches.
uniform vec4 board_wake = vec4(0.);
uniform vec4 rebound = vec4(0.);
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

float stroke_distance(vec2 p, vec2 end) {
	return length(p-end*clamp(dot(p,end)/dot(end,end),0.,1.));
}

// Blend in part space across a curved shell. A single dominant projection
// flips the direction of both the grain and its normal map at the shoulder.
vec3 shell_finish(vec3 p, vec2 shift, float layer, float amount, mat3 axes,
		inout vec3 paint, inout vec3 normal, inout float roughness) {
	vec3 w = face*face;
	w *= w;
	w /= max(.0001,w.x+w.y+w.z);
	vec3 end = vec3(vec2(p.z,-p.y)+shift,layer);
	vec3 top = vec3(vec2(p.x,-p.z)+shift,layer);
	vec3 side = vec3(vec2(p.x,-p.y)+shift,layer);
	vec3 tint = texture(pigments,end).rgb*w.x+texture(pigments,top).rgb*w.y+texture(pigments,side).rgb*w.z;
	vec3 a = texture(relief_map,end).rgb;
	vec3 b = texture(relief_map,top).rgb;
	vec3 c = texture(relief_map,side).rgb;
	finish_color(tint,dot(vec3(a.b,b.b,c.b),w),amount,paint,roughness);
	vec3 slope = vec3(0.,.5-a.g,a.r-.5)*w.x + vec3(b.r-.5,0.,.5-b.g)*w.y + vec3(c.r-.5,.5-c.g,0.)*w.z;
	vec3 tilt = axes*slope;
	normal = normalize(normal+1.28*amount*(tilt-normal*dot(tilt,normal)));
	return tint;
}

// A drifting pattern shared across adjacent meshes. The scenery clock
// stops with the game and is zero under Reduced Motion.
void ride_arrows(vec3 world, float grain, inout vec3 paint, inout vec3 glow) {
	vec2 p = world.xy-ride_face.xy;
	p.y -= world.z*.231; // compensate the riding camera's pitch
	vec2 edge = min(p,ride_face.zw-p);
	float fade = smoothstep(0.,19.,edge.x)*smoothstep(0.,28.,edge.y);
	float pitch = ride_face.z/3.;
	float stagger = mod(floor(p.x/pitch),2.)*29.;
	vec2 tip = vec2(abs(mod(p.x,pitch)-.5*pitch),mod(p.y-breeze.x*14.+stagger,58.)-31.);
	float d = stroke_distance(tip,vec2(10.,-6.8));
	float dist = length(p+ride_face.xy-wall_contact.xy);
	float touch = wall_contact.z*(1.-smoothstep(23.,112.,dist));
	float ink = fade*(1.-smoothstep(1.2,2.7+touch,d))*(.9+.1*grain);
	// Cut the outline into both paint and light, including glass and crystal.
	float bar = abs(edge.x-5.);
	float outline = fade*(1.-smoothstep(3.,5.3,d));
	outline = max(outline,(1.-smoothstep(1.8,3.9,bar))*smoothstep(0.,9.,edge.y));
	paint *= 1.-.91*outline;
	glow *= 1.-.9*outline;
	glow = mix(glow,mix(vec3(.68,.35,1.6),vec3(.57,1.3,1.6),touch),ink);
	// Twin traces frame the catchable span. Light the face around a live board.
	float track = 1.-smoothstep(1.,2.,bar);
	float dash = smoothstep(-.65,-.35,cos(p.y*.28));
	glow += vec3(.48,.21,.92)*(.76*track*dash*smoothstep(0.,12.,edge.y)+.27*fade*touch);
}

// Fit whole slashes to a moving deck. Short collars carry a group of three.
float caution_ink(vec3 p, float width) {
	float repeats = width < 64. ? 4.4 : round(width/16.);
	float end = width < 64. ? 1. : (repeats-1.)*.5;
	float x = p.x*repeats-.51*p.y;
	float center = clamp(round(x+end)-end,-end,end);
	float d = max(abs(x-center)-.245,abs(p.y)-.32);
	float aa = clamp(.54*fwidth(d),.01,.34);
	return (1.-smoothstep(-aa,aa,d))*smoothstep(.43,.49,abs(p.z));
}

// Draw the symbol on both sides of the casing. Arrows point along the
// route, while the checkpoint check reads the same from either side.
float signal_ink(vec3 p, float symbol) {
	if (symbol == 6.) return caution_ink(p,extent.x);
	vec2 q = p.xy;
	float d;
	if (symbol == 5.) {
		q = q*vec2(sign(p.z)*13.,10.)+vec2(1.3,2.6);
		d = min(stroke_distance(q,vec2(-3.,2.9)),stroke_distance(q,vec2(5.5,5.7)));
	} else if (symbol == 4.) {
		q = q.yx*vec2(10.,13.);
		d = stroke_distance(vec2(q.x-2.,abs(q.y)),vec2(-4.,4.5));
	} else if (symbol == 3.) {
		d = stroke_distance(abs(q)*vec2(24.,10.),vec2(4.3,3.16));
	} else {
		q.x -= .26*clamp(round(q.x/.26),-1.,1.);
		q *= vec2(48.,10.);
		if (symbol == 2.) q = q.yx;
		d = stroke_distance(vec2(q.x-1.8,abs(q.y)),vec2(-3.6,3.25));
	}
	float aa = clamp(.55*fwidth(d),.02,1.);
	return (1.-smoothstep(.96-aa,.96+aa,d))*smoothstep(.35,.43,abs(p.z));
}

void vertex() {
	extent = vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));
	if (UV2.x > 1.5) {
		// Limit the return on long castings and the end caps of pipes.
		// Keep the full authored length and the original cross-section.
		vec3 limit = UV2.y > .5 ? vec3(1.,min(1.,1.45*min(extent.x,extent.z)/max(extent.y,.001)),1.)
			: min(vec3(1.),1.45*min(extent.x,extent.y)/max(extent,vec3(.001)));
		VERTEX = sign(VERTEX)*(.5-(.5-abs(VERTEX))*limit);
		NORMAL = normalize(NORMAL/max(limit,vec3(.001)));
	}
	impact_uv = impact_coords(VERTEX);
	local = VERTEX;
	finish_position = VERTEX*extent;
	if (!unit_part) {
		local = vec3(0.);
		extent = vec3(1.);
	}
	face = NORMAL;
	if (scenery && breeze.y > 0. && INSTANCE_CUSTOM.y < 0.) {
		// CableLoad: every fitting below the trolley shares its pivot, phase
		// and arc. The offset is already scaled to match the parallax layer.
		mat3 model = mat3(MODEL_MATRIX);
		vec2 arm = INSTANCE_CUSTOM.xy+(model*VERTEX).xy;
		float a = INSTANCE_CUSTOM.w*(.68+.32*breeze.y)*sin(breeze.x*1.83+INSTANCE_CUSTOM.z);
		mat2 swing = mat2(vec2(cos(a),sin(a)),vec2(-sin(a),cos(a)));
		VERTEX += (vec3(swing*arm-arm,0.)*model)/(extent*extent);
		vec3 n = model*(NORMAL/(extent*extent));
		NORMAL = vec3(swing*n.xy,n.z)*model;
	} else if (scenery && breeze.y > 0. && INSTANCE_CUSTOM.w != 0. && INSTANCE_CUSTOM.y > 0.) {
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
			vec2 offset = root-rebound.xy;
			offset.y *= 1.6;
			push += rebound.z*(1.-smoothstep(0.,max(1.,rebound.w),length(offset)))*h;
			shift += clamp(push,-1.3,1.3)*min(plant.y*.62,20.)*h;
		}
		// Instance bases are orthogonal with nonuniform scale.
		VERTEX += (vec3(shift,0.,0.)*model)/(extent*extent);
	}
}

void fragment() {
	// Keep the finish attached through spins and moving platforms.
	vec3 axis = abs(face);
	vec2 uv = axis.z >= max(axis.x,axis.y) ? local.xy : (axis.x > axis.y ? local.zy : local.xz);
	vec2 span = axis.z >= max(axis.x,axis.y) ? extent.xy : (axis.x > axis.y ? extent.zy : extent.xz);
	vec2 p = uv*span;
	float up = clamp(local.y+.5,0.,1.);
	float rim = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
	vec2 projected = axis.z >= max(axis.x,axis.y) ? finish_position.xy :
		(axis.x > axis.y ? finish_position.zy : finish_position.xz);
	projected.y *= -1.;
	float layer = scenery ? round(COLOR.a*255.) : finish_layer;
	bool striped = layer >= 128.;
	if (striped) layer -= 128.;
	bool lit = layer >= 64.;
	if (lit) layer -= 64.;
	float pitch = layer == PANEL ? 108. : layer >= BASALT ? 55. : 33.;
	// Keep the stamped return outside the center of small armor plates.
	if (layer == ARMOR) {
		pitch = 25.;
		projected += vec2(.31,.15)*pitch;
	}
	if (layer == CANVAS) pitch = 12.;
	if (layer == SCALES) pitch = 24.;
	if (layer == INLAY) pitch = scenery ? 39. : 16.;
	if (layer == BRAID) pitch = 15.;
	if (layer >= CHITIN) pitch = scenery ? 49. : 21.;
	if (layer == CLADDING) pitch = 34.;
	if (layer == INSULATION) pitch = 20.;
	if (layer == DECK_PLATE) pitch = 29.;
	if (layer == TIMBER) projected = (extent.y > extent.x ? projected.yx : projected)*vec2(.84,2.35);
	float depth = smoothstep(60.,scenery ? 535. : 185.,-MODEL_MATRIX[3].z);
	vec3 base = pigment;
	if (scenery) {
		base = pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
		if (striped) base = mix(vec3(.012,.019,.031),base,caution_ink(local,extent.x));
		// Cool and soften the distant silhouettes; keep the trackside trim crisp.
		base = mix(base,vec3(dot(base,vec3(.25,.63,.12))),.28*depth);
		vec3 value = mix(vec3(.44,.56,.75),vec3(1.27,1.19,1.08),up);
		ALBEDO = base*value*(1.-.27*depth);
		EMISSION = base*(.07+.19*rim)*up + vec3(.009,.015,.032)*depth;
		ROUGHNESS = .88;
		// Keep grain legible at the middle ridge. Local offsets break up identical
		// samples on adjacent parts without sliding as the parallax layers move.
		bool crown = layer == CANOPY;
		bool stone = layer >= BASALT && layer <= ICE;
		bool fitting = layer >= BULKHEAD && layer <= FRIEZE;
		// A slanted projection across the crown carries the paint over
		// the shoulder without a diagonal seam at the change of normal.
		vec2 slope = vec2(finish_position.x,-finish_position.y)+finish_position.z*vec2(.29,.65);
		vec2 texel = projected/pitch;
		if (fitting) texel = fitted_panel(uv,span);
		else if (layer == HEAT_SHIELD) texel = uv*vec2(1.,-1.)+.5;
		else if (layer == CLADDING) texel += fract(extent.xy*vec2(.27,.38));
		else if (layer == PANEL) texel = projected/58.+vec2(.25,.17);
		else if (layer == BARK) {
			// Use one grain direction over the flutes of the trunk.
			vec2 grain = extent.x > extent.y ? vec2(-finish_position.y,finish_position.x)
				: vec2(finish_position.x,-finish_position.y);
			texel = (grain+finish_position.z*vec2(.47,.09))/vec2(38.,82.);
		}
		else if (crown) texel = slope/47.+fract(extent.xy*vec2(.193,.371));
		else if (layer == MOSS) texel = slope/19.+fract(extent.xy*.177);
		else if (layer == LICHEN) texel = slope/64.+fract(extent.xy*.177);
		else if (layer == FROND) texel = local.xy*vec2(1.,-1.)+.5;
		else if (layer == PRISM) texel = vec2(local.x+.46*local.z,-local.y)+.5;
		else if (layer == POLYP) texel = slope/34.+fract(extent.xy*.2);
		else if (stone || layer == REEF || layer == SPORE) texel = slope/pitch+fract(extent.xy*vec2(.371,.197));
		else if (layer == LEAF || layer == CRYSTAL) texel += fract(extent.xy*vec2(.371,.197));
		float strength = layer >= COPPER ? mix(1.15,.78,depth) : mix(.86,.42,depth);
		vec3 tint = surface_finish(texel,layer,strength,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
		if (fitting) {
			float gold = smoothstep(.13,.41,tint.r-tint.b);
			float steel = smoothstep(.45,.79,tint.b);
			ALBEDO = mix(ALBEDO,vec3(.52,.27,.071),gold*.72);
			ALBEDO *= .64+.87*tint.g;
			METALLIC = layer == FRIEZE ? .5*gold : .32;
			EMISSION += (.044*steel*vec3(.47,.69,.98)+vec3(.13,.063,.019)*gold)*(1.-.78*depth);
			if (layer == SOLAR) {
				ALBEDO += vec3(.024,.063,.18)*steel;
				EMISSION += vec3(.027,.061,.13)*steel*(.5+up);
			}
		} else if (layer == CLADDING || layer == HEAT_SHIELD || layer == INSULATION) {
			float seam = 1.-smoothstep(.14,.43,tint.g);
			ALBEDO *= 1.-.52*seam;
			METALLIC = layer == HEAT_SHIELD ? .61 : .32;
			ROUGHNESS = mix(ROUGHNESS,tint.g*.26+.26,.32);
			EMISSION += vec3(.055,.093,.14)*rim*tint.b*(1.-depth);
		} else if (layer == PANEL || layer == COPPER) {
			float oxide = texture(pigments,vec3(projected/vec2(46.,79.),COPPER)).g;
			float scuff = smoothstep(.43,.62,oxide);
			ALBEDO = mix(ALBEDO,ALBEDO*vec3(1.59,.83,.54),scuff*.63);
			METALLIC = .29-.21*scuff;
			ROUGHNESS += .15*scuff;
		} else if (stone) {
			vec3 bed = texture(pigments,vec3(slope/vec2(94.,71.)+fract(extent.xy*.079),FAULT)).rgb;
			float vein = smoothstep(.56,.81,bed.r);
			ALBEDO *= .65+.78*bed.g+.25*vein;
			float ledge = smoothstep(.24,.86,face.y+.27*(bed.g-.5));
			ALBEDO *= mix(vec3(.83,.86,.95),vec3(1.19,1.15,1.06),ledge);
			EMISSION += vec3(.026,.031,.044)*ledge*vein*(1.-depth);
			if (layer == SANDSTONE) {
				ALBEDO *= mix(vec3(.74,.55,.51),vec3(1.27,1.09,.87),tint.r);
				EMISSION += vec3(.12,.056,.025)*vein*up;
			} else if (layer == ICE) {
				float frost = smoothstep(.08,.87,face.y+.44*bed.r);
				ALBEDO = mix(ALBEDO,base*vec3(1.2,1.3,1.5),.53*frost);
				EMISSION += vec3(.13,.23,.32)*(.45*frost+.6*vein)*up;
			}
		} else if (layer == MOSS) {
			EMISSION += base*vec3(.68,1.,.74)*tint.g*(.23+.6*up);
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
			ALBEDO *= mix(vec3(.69,.77,.86),vec3(1.18,1.08,.98),up);
		} else if (layer == REEF || layer == POLYP) {
			// Pick out the mouths of the sponges in blue light. Let the
			// smaller pores recede on the dark rock and distant branches.
			float pores = layer == POLYP ? smoothstep(.56,.93,tint.r) : smoothstep(.23,.56,tint.r-.27*tint.b);
			ALBEDO *= .7+.64*tint.g;
			EMISSION += base*vec3(.26,.105,.083)*up;
			EMISSION += vec3(.09,.035,.019)*pores*(.18+.82*up)*(1.-.7*depth);
			if (layer == POLYP) EMISSION += vec3(.064,.19,.21)*pores*up;
		} else if (layer == MEMBRANE) {
			float vein = smoothstep(.14,.39,tint.r);
			ALBEDO *= .48+.68*vein;
			EMISSION += base*vein*(.12+.4*up);
		} else if (layer == SPORE || layer == NACRE) {
			float mark = smoothstep(.57,.82,tint.g);
			ALBEDO = mix(ALBEDO,base*1.33+vec3(.2,.15,.09),mark*.6);
			EMISSION += (base+.14)*(.17+.41*up)*mark;
			float roll = smoothstep(.2,.55,up);
			ALBEDO *= mix(vec3(.62,.51,.86),vec3(1.15,1.04,1.),roll);
			EMISSION += vec3(.03,.067,.102)*rim*(.51+roll)*(1.-depth);
		}
		// Transmitted light along a leaf's veins and inside exposed quartz.
		if (crown) {
			float buds = smoothstep(.47,.8,tint.g)*(.26+.74*up);
			ALBEDO *= mix(vec3(.77,.87,.98),vec3(1.76,1.43,.73),buds);
			EMISSION += base*(vec3(.62,.94,.52)*tint.g*up*.43+.19*buds);
			float sun = smoothstep(.34,.82,up+.21*face.y+.27*(tint.g-.5));
			ALBEDO *= mix(vec3(.54,.72,.88),vec3(1.24,1.11,.89),sun);
			EMISSION += (base+.028)*sun*rim*vec3(.73,.71,.39)*(1.-.67*depth);
		} else if (layer == FROND) {
			float vein = smoothstep(.58,.91,tint.g);
			float tip = smoothstep(.34,.96,up);
			float thin = smoothstep(.14,.48,abs(local.x))+.54*rim;
			ALBEDO *= mix(vec3(.56,.79,.81),vec3(1.29,1.17,.69),tip)+vec3(.79,.62,.32)*vein;
			EMISSION += base*vec3(.95,1.,.6)*(.14+.32*vein+.22*thin)*(.31+.69*up);
			ROUGHNESS = mix(ROUGHNESS,.39,.48*tip);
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
		} else if (layer == PRISM) {
			// Growth bands refract light down the flanks. The cut crown
			// and fine arrises stay lighter than the body of the shard.
			float facet = smoothstep(.56,.93,tint.g);
			float cut = smoothstep(.16,.68,face.y);
			vec3 light = mix(base,vec3(.41,.37,1.),.18);
			// A pale inclusion reflected in neighboring faces, under the tip.
			float band = up+.36*local.x-.19*local.z+.12*(tint.g-.5);
			float frost = 1.-smoothstep(.01,.064+min(.08,fwidth(band)),abs(band-.64));
			ALBEDO = ALBEDO*(.71+.49*up)+base*vec3(.43,.25,.57);
			EMISSION += light*(.07+.38*facet+.34*cut+.19*rim)*(.34+.66*up)*(1.-.62*depth);
			EMISSION += (light+.16)*(.13*frost+.24*cut*rim)*(1.-.75*depth);
			ROUGHNESS = .23+.16*tint.r;
		} else if (layer == CRYSTAL) {
			EMISSION += vec3(.19,.08,.47)*(.14+.86*rim)*tint.b*up;
			ROUGHNESS *= .65;
		} else if (layer == INLAY) {
			float gold = smoothstep(.18,.48,tint.r-tint.b);
			ALBEDO = mix(ALBEDO,vec3(.71,.36,.09),gold*.74);
			METALLIC = gold*.66;
			EMISSION += vec3(.19,.085,.027)*gold*(1.-.74*depth);
		}
		// Small windows, furnace slots and translucent petals in the opaque
		// scenery batches. Let the material relief show through the glow.
		if (lit) EMISSION += base*(.56+.43*tint.g+.23*rim)*(1.-.64*depth);
		// UV2 carries a mesh tag. Interpolation can move it slightly either
		// side of 1, leaving pinholes in the snow and lava on broad ledges.
		if (abs(UV2.x-1.) < .01) {
			float down = UV.y;
			if (layer == ICE) {
				float snow = 1.-smoothstep(.029,.08,down+.047*(tint.g-.5));
				ALBEDO = mix(ALBEDO*vec3(.74,1.,1.12),vec3(.56,.73,.88)*(.66+.65*tint.g),snow);
				EMISSION += vec3(.03,.12,.19)*snow;
			} else if (layer == FAULT) {
				// A hot fissure fans out as it descends the cone. Let the
				// fine cracks interrupt its banks and the thin offshoots.
				float across = UV.x*7.;
				float run = across+.13*sin(down*18.+across*6.2832)+.062*sin(53.*down+across*12.5664);
				float width = .106/(1.+5.*down);
				float d = abs(fract(run+.12*(tint.g-.5))-.5);
				float glow = exp(-13.*d)*(1.-smoothstep(.06,.79,down));
				float pool = 1.-smoothstep(.004,.035,down+.019*(tint.g-.5));
				float lava = max(pool,(1.-smoothstep(.33*width,width+.021,d))*(1.-smoothstep(.2,.77,down)));
				ALBEDO *= .65+.55*tint.g;
				float heat = mix(.48,1.,smoothstep(82.,186.,extent.y));
				EMISSION += heat*(vec3(1.,.073,.006)*(.58*glow+.26*pool)+vec3(1.9,.42,.026)*lava);
			} else {
				ALBEDO *= .75+.36*smoothstep(.11,.15,fract(down*6.+.39*tint.g));
			}
		}
		if (ride_face.w > 0.)
			ride_arrows((INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz,tint.g,ALBEDO,EMISSION);
	} else {
		vec2 border = (.5-abs(uv))*span;
		vec3 margin = (.5-abs(local))*extent;
		// The second nearest plane measures the edge even across a bevel.
		float edge = 1.-smoothstep(.15,1.12,max(min(margin.x,margin.y),min(max(margin.x,margin.y),margin.z)));
		// Roll off the highlight smoothly across a curved shell. A binary
		// cutoff leaves dark seams where one normal component crosses zero.
		float bevel = smoothstep(.08,.52,max(min(axis.x,axis.y),min(max(axis.x,axis.y),axis.z)));
		float wear = max(edge,bevel)*smoothstep(3.,10.,min(extent.x,extent.y));
		if (layer != COPPER && lamp == 0.) base = rider_paint(base);
		if (end_intake && abs(local.x) > .35) base = intake(base,vec2((local.y+.08)*5.8,local.z*3.8));
		if (hazard_stripes && axis.y >= .5) {
			// The working faces of the press are dark steel.
			base = vec3(.021,.032,.05);
		} else if (hazard_stripes) {
			float stripe = (axis.z > .5 ? local.x*3. : local.z*5.)-local.y*.46;
			float width = max(.005,.5*fwidth(stripe));
			base = mix(vec3(.004,.008,.016),base,smoothstep(.19-width,.19+width,abs(fract(stripe+.5)-.5)));
		}
		if (courier_bands.y > 0.) {
			// Wrap the same paint around the crown, cuffs and their beveled edges.
			float x = (local.x-courier_bands.x)/courier_bands.y;
			float width = max(.004,.55*fwidth(x));
			float d = min(abs(x+.5)-.34,abs(x-.5)-.17);
			base *= .67+.33*smoothstep(-width,width,d-.09);
			base = mix(base,vec3(.90,.79,.56),1.-smoothstep(-width,width,d));
		}
		// Each projection stays continuous across a curved face, even when
		// the dominant axis used for the fine grain changes at a bevel.
		if (panel_print.x > 0.)
			base = mix(base,panel_paint(base,local.xy,panel_print.x),smoothstep(.16,.56,axis.z));
		if (panel_print.y > 0.) {
			// The stencil must read left to right from either end of the housing.
			vec2 end = vec2(-sign(local.x)*local.z,local.y);
			vec3 plate = base;
			if (layer == CARBON && panel_print.y == 20.) { // PanelPrint.Socket
				// A steel insert separates the slots from the black sensor housing.
				vec2 q = abs(end);
				float inset = max(max(q.x,q.y),.71*(q.x+q.y));
				plate = mix(base,vec3(.23,.29,.36),1.-smoothstep(.32,.38,inset));
			}
			base = mix(base,panel_paint(plate,end,panel_print.y),smoothstep(.16,.56,axis.x));
		}
		if (panel_print.z > 0.)
			base = mix(base,panel_paint(base,local.xz,panel_print.z),smoothstep(.12,.52,face.y));
		vec3 coat = base*mix(vec3(.59,.69,.84),vec3(1.26,1.17,1.06),up);
		// Recessed panel breaks and paired fasteners on large fabricated faces.
		if (layer < BASALT && span.x > 36. && span.y > 11.) {
			float joint = abs(fract(p.x/48.+.5)*48.-24.);
			coat *= .53+.47*smoothstep(.35,1.35,joint);
			float stud = length(vec2(joint-4.,border.y-3.));
			coat = mix(coat,vec3(.22,.28,.34),1.-smoothstep(.6,1.35,stud));
		}
		ALBEDO = coat;
		METALLIC = (layer < BASALT && layer != CARBON) || layer == ARMOR ? .17+.11*wear : 0.;
		ROUGHNESS = .57-.17*wear;
		EMISSION = base*lamp + (base+.065)*(.24*wear*up+.32*rim);
		float sky_edge = smoothstep(.14,.87,NORMAL.y-.32*NORMAL.x);
		EMISSION += vec3(.075,.16,.24)*sky_edge*(.28+.72*wear);
		if (signal_mark.w != 0.)
			EMISSION += signal_mark.rgb*2.85*signal_ink(local,signal_mark.w)*smoothstep(.1,.45,axis.z);
		EMISSION *= 1.-.81*depth;
		float strength = layer == ARMOR ? .94 : layer >= SCALES ? 1.12 : (layer == PANEL || layer >= BASALT ? .81 : .48);
		vec2 sample_uv = layer >= BULKHEAD && layer <= FRIEZE ? fitted_panel(uv,span) : projected/pitch;
		if (layer == HEAT_SHIELD) sample_uv = uv.yx+.5;
		if (layer == PRISM) sample_uv = vec2(local.x+.46*local.z,-local.y)+.5;
		strength *= 1.-.44*depth;
		vec3 tint;
		if (unit_part && (layer == ARMOR || layer == CHITIN || layer == MEMBRANE || layer == SPORE || layer == NACRE || layer == SCALES)) {
			mat3 axes = mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX);
			axes[0] /= extent.x;
			axes[1] /= extent.y;
			axes[2] /= extent.z;
			tint = shell_finish(finish_position/pitch,layer == ARMOR ? vec2(.31,.15) : vec2(0.),layer,strength,axes,
				ALBEDO,NORMAL,ROUGHNESS);
		} else {
			tint = surface_finish(sample_uv,layer,strength,VERTEX,ALBEDO,NORMAL,ROUGHNESS);
		}
		if (layer >= BULKHEAD && layer <= SOLAR) {
			ALBEDO = mix(ALBEDO,vec3(.79,.43,.15),smoothstep(.13,.46,tint.r-tint.b)*.88);
			METALLIC = .31;
		}
		if (layer == DECK_PLATE || layer == CLADDING || layer == INSULATION) {
			ALBEDO *= .71+.65*tint.g;
			METALLIC = .21+.37*smoothstep(.29,.74,tint.b);
		}
		if (layer == HEAT_SHIELD) METALLIC = .58;
		if (layer == PRISM) {
			EMISSION += base*(.08+.42*smoothstep(.56,.93,tint.g)+.22*rim)*up;
			ROUGHNESS = .23+.16*tint.r;
		} else if (layer == CHITIN) {
			float ridge = smoothstep(.54,.81,tint.g);
			ALBEDO *= .89+.37*ridge;
			EMISSION += mix(vec3(.041,.052,.14),vec3(.025,.19,.18),up)*(rim+.41*ridge);
			ALBEDO *= mix(vec3(.57,.51,.77),vec3(1.1,1.02,.99),smoothstep(.09,.58,up));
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
		} else if (layer == CRYSTAL) {
			// The cut plane catches light as it turns. No separate highlight strips.
			float shine = pow(max(0.,dot(NORMAL,normalize(vec3(-.39,.63,.67)))),8.);
			ROUGHNESS = .19;
			EMISSION += base*(.14+.47*up)+vec3(.56,.79,1.)*(.26*rim+.54*shine);
		} else if (layer == ARMOR) {
			// Exposed metal on the stamped return catches a narrow sky reflection.
			float bare = smoothstep(.025,.084,tint.b-tint.r);
			METALLIC += .42*bare;
			ROUGHNESS = mix(ROUGHNESS,.26+.34*bare,.54);
			ALBEDO = mix(ALBEDO,vec3(.32,.38,.45),bare*.4);
			EMISSION += vec3(.14,.23,.35)*sky_edge*(.28+.55*wear)+base*.09;
			// A narrow satin reflection runs through the paint, leaving the
			// dark lower planes, decals and exposed steel distinct.
			vec3 ray = reflect(-VIEW,NORMAL);
			float band = 1.-smoothstep(.013,.16,abs(ray.y+.23*ray.x-.53));
			EMISSION += vec3(.081,.105,.135)*band*(.34+.66*up)*(1.-bare);
			ALBEDO *= mix(vec3(.65,.71,.84),vec3(1.04,1.02,1.),smoothstep(.09,.64,up));
		} else if (layer == CANVAS) {
			ROUGHNESS = max(.74,ROUGHNESS);
			EMISSION *= .36;
		}
		if (layer == CARBON) ROUGHNESS = max(.71,ROUGHNESS);
		if (lamp == 0. && unit_part) EMISSION += coat_reflection(NORMAL,VIEW,1.-ROUGHNESS);
		battle_wear(p+span*.73,ALBEDO,ROUGHNESS,METALLIC,EMISSION);
	}
}
