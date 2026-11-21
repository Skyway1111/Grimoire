#include "res://splats/project.gdshaderinc"

// A splat is a Gaussian of its material ramp. COLOR = (ramp row + 256 kind, light, lantern + bounce, the light's slope
// across it), CUSTOM.xy = its surface normal. Sky light is baked; the moon, lanterns, spell lights and the eye's angle
// walk it along its ramp and add the glints its finish allows. The ramp is read in steps, so light falls across a form
// in flat bands of the material's own few colors.
// Effect particles are unlit: COLOR.g is heat along the ramp, COLOR.b controls the footprint.
// FX glows and cools from core to rim, SMOKE only cools, FLAT is one stop, MOTE is dust that
// shows only where moonlight reaches it.
//
// Two shaders include this. gaussian.gdshader draws each splat's opaque body: the surface the eye meets first (the
// front view), what the moon and the water see. paint.gdshader (PAINT) then lays every splat on that surface as a
// weight, and the resolve pass divides: color is a smooth blend of the Gaussians that overlap there, not one of them.
uniform sampler2D palette : source_color, filter_nearest;
uniform sampler2D finishes : filter_nearest; // per row: (specular, gloss, anisotropy, fresnel), (sheen, translucency, metal, facet)
uniform vec4 u_light_pos[16]; // xyz = world pos, w = 1 / radius
uniform vec4 u_light_col[16]; // rgb = linear color, a = intensity
uniform float u_light_core[16]; // radius of the source itself: what stands inside it is bathed, not lit from one side
uniform int u_light_count = 0;
uniform vec4 u_island = vec4(11.0, 6.5, 0.09, 0.15); // xz center, 1 / radii: darkness gathers outside
uniform float u_ambient = 0.36; // gain on the baked sky light
uniform float u_moon = 0.50;    // ramp a surface facing the moon gains
uniform sampler3D mineral : repeat_enable, filter_linear;
uniform sampler2D surface_map : hint_default_black, repeat_disable, filter_nearest;
uniform vec3 u_lamp = vec3(1.0, 0.52, 0.18);
uniform vec3 u_bounce = vec3(0.25, 0.85, 1.0);
uniform vec3 u_moon_dir = vec3(-0.6, 0.64, -0.48);
uniform mat4 u_shadow; // world to the moon's map: xy + 0.5 is the texture coordinate, z the depth along its rays
uniform sampler2D u_shadow_land : filter_nearest, repeat_disable;   // depth of the land, cast once
uniform sampler2D u_shadow_movers : filter_nearest, repeat_disable; // packed depth of whatever moves, this frame
uniform sampler2D u_front : filter_nearest, repeat_disable;         // the front view of this frame
uniform float u_water = -0.47; // the mirror view shows only what stands above this height
uniform int u_look = 1;

instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform vec4 rim = vec4(0.0); // light caught on the silhouette: rgb, strength
instance uniform vec4 gait = vec4(0.0); // stride on xz, lift on y; w marks a flier (it only beats)
instance uniform bool land = false; // stamped ground: CUSTOM.z is its baked moonlight

const int SOLID = 0, FOLIAGE = 1, LOOSE = 2, GLOW = 3, FX = 4, SMOKE = 5, FLAT = 6, MOTE = 7;
const vec3 MOONLIGHT = vec3(0.62, 0.78, 1.0);
// Kernel radius squared: where a splat's opaque body ends (bodies a sample spacing apart still close the surface),
// and where its weight has died away.
const float BODY = 1.9, EDGE = 3.2;

varying vec2 kernel;
// A fragment's color is its ramp stepped at `tone`, times `wash`, plus `shine`. Emissive splats are all shine.
varying flat ivec2 ramp_id; // row, stops
varying float tone;
varying vec3 wash;
varying vec3 shine;
varying vec3 surface_pos;
varying vec3 face;       // surface normal, bent across the splat
varying flat vec2 glowing; // an emissive surface: its pulse, and whether the tint gives it its hue
varying flat float tooth;
varying vec3 glaze_wash; // a coat on the paving is the stepped ramp times this, plus glaze_shine
varying vec3 glaze_shine;
varying flat float glaze_amount;
varying vec2 leaf_uv;
varying flat vec3 soft;  // footprint (1 = whole), falloff toward the rim, how far behind the front surface it still joins it
varying flat uint code;  // SOFT for no contour; anything else: the fragment's normal goes to the front view
varying float height;    // world height, for the mirror view's cut at the water

// Ramp row at position t (0..1), in steps: flat inside a stop, a narrow blend where two meet.
vec3 stepped(ivec2 id, float t, float blend) {
	float u = clamp(t * float(id.y) - 0.5, 0.0, float(id.y - 1));
	int i = min(int(u), id.y - 2);
	return mix(texelFetch(palette, ivec2(i, id.x), 0).rgb, texelFetch(palette, ivec2(i + 1, id.x), 0).rgb, smoothstep(0.5 - blend, 0.5 + blend, u - float(i)));
}

// Ramp row at position t (0..1), blended between neighbouring stops.
vec3 ramp(int row, float t) {
	int len = int(texelFetch(palette, ivec2(0, row), 0).a * 255.0 / 16.0 + 0.5);
	float u = clamp(t * float(len) - 0.5, 0.0, float(len - 1));
	int i = min(int(u), len - 2);
	return mix(texelFetch(palette, ivec2(i, row), 0).rgb, texelFetch(palette, ivec2(i + 1, row), 0).rgb, smoothstep(0.0, 1.0, u - float(i)));
}

float peak(vec3 c) { return max(c.r, max(c.g, c.b)); }

// A light source's color: saturated hue pushed past white, so AgX burns its heart and bloom carries the hue outward.
vec3 emit(vec3 c, float gain) {
	float v = peak(c);
	return pow(c / max(v, 1e-4), vec3(1.5)) * v * gain;
}

// Highlight where the half vector h meets the normal; anisotropy draws it out across the grain.
float gleam(vec3 n, vec3 grain, vec3 h, float gloss, float aniso) {
	float gh = dot(grain, h);
	return pow(mix(max(dot(n, h), 0.0), sqrt(max(1.0 - gh * gh, 0.0)), aniso), gloss) * (gloss + 6.0) * 0.03;
}

// How much of the moon reaches a point that moves: the land's cast shadow, softened over four taps, and the movers'.
float moonlit(vec3 world, vec3 n, float seed) {
	vec3 at = (u_shadow * vec4(world + n * 0.05, 1.0)).xyz;
	vec2 uv = at.xy + 0.5;
	float seen = 0.0, turn = seed * 6.2832;
	for (int i = 0; i < 4; i++) {
		float a = turn + float(i) * 1.5708;
		seen += step(at.z - 0.06, textureLod(u_shadow_land, uv + vec2(cos(a), sin(a)) * (0.0012 * (0.4 + 0.6 * fract(seed * 7.0 + float(i) * 0.37))), 0.0).r);
	}
	return seen * 0.25;
}

float clear_of_movers(vec3 world, vec3 n) {
	vec3 at = (u_shadow * vec4(world + n * 0.05, 1.0)).xyz;
	return step(at.z - 0.08, unpack_depth(textureLod(u_shadow_movers, at.xy + 0.5, 0.0).rg));
}

void vertex() {
	kernel = VERTEX.xy * 3.6;
	bool shadow_view = (CAMERA_VISIBLE_LAYERS & SHADOW_VIEW) != 0u, mirror_view = (CAMERA_VISIBLE_LAYERS & MIRROR_VIEW) != 0u;
#ifdef PAINT
	bool lit = (CAMERA_VISIBLE_LAYERS & PAINT_VIEW) != 0u, absent = !lit;
#else
	bool lit = mirror_view, absent = !(shadow_view || mirror_view || (CAMERA_VISIBLE_LAYERS & FRONT_VIEW) != 0u);
#endif
	int packed = int(COLOR.r + 0.5), row = packed & 255, kind = packed >> 8;
	vec3 world = MODEL_MATRIX[3].xyz;
	vec3 eye = PROJECTION_MATRIX[3][3] == 0.0 ? normalize(INV_VIEW_MATRIX[3].xyz - world) : INV_VIEW_MATRIX[2].xyz;
	// The splat's own matrix is lower triangular, so what is left of MODEL_MATRIX's last columns is the model's rotation.
	mat3 model = mat3(MODEL_MATRIX);
	vec3 e2 = normalize(model[2]), e1 = normalize(model[1] - e2 * dot(model[1], e2));
	vec3 n = mat3(cross(e1, e2), e1, e2) * octahedral(INSTANCE_CUSTOM.xy);
	float facing = dot(n, eye);
	// A strand or a leaf has no inside: it shows whichever side the eye is on.
	if (kind == LOOSE && facing < 0.0) { n = -n; facing = -facing; }

	float pixels;
	vec3 vpos = project_splat(MODELVIEW_MATRIX, PROJECTION_MATRIX, VIEWPORT_SIZE, kernel, 0.62, pixels);
	vec4 clip = PROJECTION_MATRIX * vec4(MODELVIEW_MATRIX[3].xyz, 1.0);
	surface_pos = (INV_VIEW_MATRIX * vec4(vpos, 1.0)).xyz;
	height = surface_pos.y;
	ramp_id = ivec2(row, int(texelFetch(palette, ivec2(0, row), 0).a * 255.0 / 16.0 + 0.5));
	tone = 0.0;
	wash = vec3(0.0);
	shine = vec3(0.0);
	face = n;
	glowing = vec2(0.0);
	tooth = 0.0;
	glaze_wash = vec3(0.0);
	glaze_shine = vec3(0.0);
	glaze_amount = 0.0;
	leaf_uv = vec2(0.0);
	float radius = max(sqrt(0.5 * (dot(model[0], model[0]) + dot(model[1], model[1]) + dot(model[2], model[2]))), 1e-5);
	soft = vec3(1.0, 0.0, 1.1 * radius + 0.006);
	code = kind >= GLOW ? SOFT : 0u;
	// Sculptures are closed, so a splat facing away is hidden behind one that faces us. The moon's view keeps exactly
	// those, which is what lets a lit face never shadow itself.
	bool hidden = shadow_view ? kind >= FX || (kind == SOLID && facing > 0.15) : kind == SOLID && facing < -0.3;
	if (absent || pixels < 0.12 || hidden || (mirror_view && world.y < u_water - 0.3)
			|| any(greaterThan(abs(clip.xy / max(abs(clip.w), 1e-5)), vec2(1.16)))) {
		VERTEX = vec3(0.0, 0.0, 100.0);
	} else {
		float seed = fract(float(INSTANCE_ID) * 0.61803399);
		bool articulated = INSTANCE_CUSTOM.w > 1.0;
		// Across the splat the baked light runs along its slope, and the normal turns with the surface's curve.
		vec3 across_dab = (surface_pos - world) / radius;
		if (!articulated && (kind == SOLID || kind == GLOW) && INSTANCE_CUSTOM.w != 0.0) {
			n = normalize(n + (across_dab - n * dot(across_dab, n)) * INSTANCE_CUSTOM.w);
			facing = dot(n, eye);
			face = n;
		}
		if (dot(gait.xyz, gait.xyz) > 1e-6)
			vpos += mat3(VIEW_MATRIX) * vec3(gait.x * INSTANCE_CUSTOM.z,
				gait.w > 0.5 ? gait.y * (INSTANCE_CUSTOM.w - 2.0) : max(0.0, gait.y * (INSTANCE_CUSTOM.w - 2.0)), gait.z * INSTANCE_CUSTOM.z);
		if (kind == FOLIAGE) {
			// Length and width follow the leaf's own covariance as it turns.
			vec3 stem = dot(model[0],model[0]) > dot(model[1],model[1]) ? model[0] : model[1];
			if (dot(model[2],model[2]) > dot(stem,stem)) stem = model[2];
			vec3 axis = model * (transpose(model) * stem);
			axis -= n * dot(axis,n);
			axis /= max(length(axis), 1e-15);
			vec3 side = cross(n,axis), offset = surface_pos - world;
			leaf_uv = vec2(dot(offset,axis), dot(offset,side)) / max(vec2(length(transpose(model)*axis), length(transpose(model)*side)), vec2(1e-5));
			float gust = sin(world.x * 1.55 + world.z * 0.95 + TIME * 1.35) + 0.38 * sin(world.y * 3.8 - TIME * 2.1 + world.x);
			vpos += mat3(VIEW_MATRIX) * vec3(0.032, 0.013, 0.022) * gust;
		}
		VERTEX = vpos;
		if (kind >= FX) {
			soft.xy = vec2(clamp(COLOR.b * 2.0, 1e-3, 1.0), kind == FLAT ? 0.0 : 0.11);
			// Dust shows only where the moon reaches it.
			if (kind == MOTE && moonlit(world, vec3(0.0), seed) < 0.2) VERTEX = vec3(0.0, 0.0, 100.0);
		}
		if (lit) {
			float grain = (seed - 0.5) * 0.012;
			int sloped = int(COLOR.a + 0.5);
			float run = 0.0;
			if (kind < FX && sloped != 0) {
				float fa = 1.0 / (1.0 + max(n.y, -0.9999)), fb = -n.x * n.z * fa;
				run = dot((vec2(float(sloped & 31), float(sloped >> 5)) - 16.0) / 192.0, vec2(dot(across_dab, vec3(1.0 - n.x * n.x * fa, -n.x, fb)), dot(across_dab, vec3(fb, -n.z, 1.0 - n.z * n.z * fa))));
			}
			vec4 fa = texelFetch(finishes, ivec2(0, row), 0), fb = texelFetch(finishes, ivec2(1, row), 0);
			float gloss = exp2(2.0 + 7.0 * fa.y);
			// A faceted finish tilts each dab its own way, so facets flash one by one as the eye moves.
			vec3 ns = fb.a > 0.0 ? normalize(n + fb.a * 0.09 * (fract(seed * vec3(1.0, 57.0, 113.0)) - 0.5)) : n;
			vec3 across = normalize(cross(n, abs(n.y) < 0.95 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0)));
			vec3 glint = vec3(0.0);
			float fresnel = pow(1.0 - clamp(facing, 0.0, 1.0), 2.5);

			if (kind >= FX) {
				vec3 c = ramp(row, COLOR.g + grain * 0.5);
				float v = peak(c);
				// Heat takes its hue from the ramp's saturated middle: the pale top stops would bloom milky.
				vec3 hue = ramp(row, min(COLOR.g, 0.6));
				shine = kind == FX || kind == MOTE ? emit(mix(c, hue * (v / max(peak(hue), 1e-4)), 0.75), 0.85 + 2.4 * v * v * v) : c;
				if (kind == MOTE) shine *= moonlit(world, vec3(0.0), seed) * 0.5;
			} else if (kind == GLOW) {
				// A glowing body burns hottest where it faces the eye and cools toward its rim, in the steps of its ramp.
				// A tint (crests, runes) gives a grey glow ramp its hue; a ramp with a hue of its own keeps it.
				float level = float(int(COLOR.g + 0.5) & 127) / 127.0 + run;
				tone = level + grain + 0.2 * (facing * facing - 0.45);
				vec3 top = texelFetch(palette, ivec2(ramp_id.y - 1, row), 0).rgb;
				bool grey = min(tint.r, min(tint.g, tint.b)) > 0.97 * peak(tint.rgb) || min(top.r, min(top.g, top.b)) < 0.9 * peak(top);
				wash = tint.rgb;
				glowing = vec2(1.0 + 0.07 * sin(TIME * 3.4 + world.y * 5.2 + world.x * 1.7), grey ? 0.0 : 1.0);
				// Glass and gems: a facet that mirrors the moon flashes, the rim drinks the sky.
				vec3 hue = grey ? ramp(row, level) : tint.rgb;
				shine = (hue / max(peak(hue), 1e-4) + 0.5) * fa.x * (gleam(ns, across, normalize(u_moon_dir + eye), gloss, 0.0) * 0.6 + fa.a * fresnel * 0.35);
			} else {
				int lg = int(COLOR.g + 0.5);
				float open = float(lg >> 7) / 15.0, reach = 0.45 + 0.55 * open;
				vec2 edge = (world.xz - u_island.xy) * u_island.zw;
				float dark = smoothstep(1.05, 1.7, length(edge)) * 0.4 + (1.0 - smoothstep(-1.1, 0.0, world.y)) * 0.45;
				float wrap = 0.12 + 0.6 * fb.y;

				// Sky and moon. What the moon reaches also catches it along the silhouette that turns toward it.
				float nl = dot(n, u_moon_dir), moon = clamp((nl + wrap) / (1.0 + wrap), 0.0, 1.0) * reach * u_moon;
				bool paved = land && INSTANCE_CUSTOM.z >= 2.0;
				float seen = nl > -0.5 ? (land ? INSTANCE_CUSTOM.z - (paved ? 2.0 : 0.0) : moonlit(world, n, seed)) * clear_of_movers(world, n) : 0.0;
				moon *= seen;
				// Standing water has no color of its own to light up: it stays dark and only mirrors.
				float matte = 1.0 - 0.85 * smoothstep(0.7, 0.9, fa.a);
				float t = ((float(lg & 127) / 127.0 + run) * u_ambient + moon * matte) * (1.0 - dark);
				t += 0.12 * pow(1.0 - clamp(facing, 0.0, 1.0), 3.0) * clamp(nl + 0.5, 0.0, 1.0) * seen * reach * matte * (1.0 - dark);
				glint += MOONLIGHT * gleam(ns, across, normalize(u_moon_dir + eye), gloss, fa.z) * step(0.0, nl) * moon * 1.6;

				// Baked lantern and water bounce, then whatever is casting right now.
				int lb = int(COLOR.b + 0.5);
				float lamp = float(lb & 31) / 15.5 * (0.9 + 0.1 * sin(TIME * 9.0 + world.x * 4.0 + world.z * 3.0)), bounce = float(lb >> 5) / 31.0;
				vec3 hue = u_lamp * lamp + u_bounce * bounce;
				float gain = lamp * 1.25 + bounce * 0.5;
				for (int i = 0; i < u_light_count; i++) {
					vec3 d = u_light_pos[i].xyz - world;
					float far = length(d), r = far * u_light_pos[i].w;
					if (r < 1.0) {
						vec3 l = d / max(far, 1e-4);
						// Inside the source there is no side the light comes from.
						float inside = 1.0 - smoothstep(0.6, 1.3, far / max(u_light_core[i], 1e-3));
						float nd = mix(dot(n, l), 1.0, inside), fall = (1.0 - r) * (1.0 - r) * u_light_col[i].a * reach * (1.0 - 0.6 * inside);
						float k = fall * clamp((nd + wrap + 0.15) / (1.15 + wrap), 0.0, 1.0);
						gain += k;
						hue += u_light_col[i].rgb * k;
						glint += u_light_col[i].rgb * (fall * step(0.0, nd) * (1.0 - inside) * gleam(ns, across, normalize(l + eye), gloss, fa.z));
					}
				}
				// Many lights crowd toward a ceiling instead of bleaching the ramp.
				t += (1.0 - exp(-gain * 0.9)) * 0.62 * matte;
				hue /= max(peak(hue), 1e-4);

				// The nap of moss and cloth brightens toward the silhouette; wet and polished things mirror the horizon there.
				t += fb.x * fresnel * (0.05 + 0.5 * t);
				vec3 sky = mix(vec3(0.045, 0.11, 0.15), vec3(0.012, 0.02, 0.05), clamp(reflect(-eye, n).y, 0.0, 1.0));
				glint += sky * (fa.a * (0.04 + 0.96 * fresnel) * open * 3.0 / max(fa.x, 0.05));

				tone = clamp(t, 0.0, 0.999) + grain;
				// Metal mirrors in its own color and climbs its ramp where it catches light.
				vec3 mirror = mix(vec3(1.0), ramp(row, 0.86) * 1.6, fb.z);
				wash = mix(tint.rgb, vec3(1.0), fb.z) * mix(vec3(1.0), hue * 1.45, clamp(gain * 0.8, 0.0, 0.7));
				shine = glint * fa.x * mirror * (1.0 - dark);
				tooth = land && kind == SOLID ? (1.0 - fb.z) * (1.0 - fb.x) : 0.0;
				if (paved && n.y > 0.25) {
					ivec2 tile = clamp(ivec2(floor(world.xz)), ivec2(0), textureSize(surface_map, 0)-1);
					int state = int(texelFetch(surface_map, tile, 0).r * 255.0 + 0.5);
					int coat = state >> 5;
					glaze_amount = float(state & 31) / 31.0 * smoothstep(0.25, 0.85, n.y);
					if (coat == 1) { glaze_wash = vec3(0.22,0.44,0.52); glaze_shine = (sky + glint * 0.32) * (0.25 + fresnel); }
					if (coat == 2) { glaze_wash = vec3(0.62); glaze_shine = vec3(0.095,0.28,0.38) * (0.12 + t*t) + min(glint * 0.24, vec3(0.55)); }
					if (coat == 3) glaze_wash = vec3(0.31,0.13,0.12);
					if (coat == 4) { glaze_wash = vec3(0.34,0.49,0.22); glaze_shine = sky * (0.2 + fresnel); }
				}
			}
			shine += rim.rgb * (rim.a * pow(1.0 - clamp(facing, 0.0, 1.0), 3.0));
		}
	}
}

void fragment() {
	// The footprint in kernel units; a particle's cover shrinks it.
	float d2 = dot(kernel, kernel) / soft.x;
	if (d2 > EDGE) discard;
	if (abs(leaf_uv.y) + 0.78 * abs(leaf_uv.x) > 1.68) discard;
#ifdef PAINT
	// The splat joins the front surface where it lies on it. Where no surface stands behind, its fading edge is all there is.
	float front = unpack_depth(texelFetch(u_front, ivec2(FRAGCOORD.xy), 0).rg);
	float weight = exp(-0.9 * d2) * (1.0 - smoothstep(EDGE - 1.0, EDGE, d2));
	if (front > 0.0) weight *= 1.0 - smoothstep(0.4, 1.0, abs(-VERTEX.z - front) / soft.z);
	if (weight < 0.004) discard;
#else
	if (d2 > BODY) discard;
	if ((CAMERA_VISIBLE_LAYERS & MIRROR_VIEW) == 0u) {
		// The moon's view and the front view keep where the body is, and the front view which way it faces.
		ALBEDO = vec3(pack_depth(-VERTEX.z), float(code == SOFT ? SOFT : normal_code(normalize(face))));
	} else {
		if (height < u_water) discard;
#endif
		float t = tone;
		float bed = 0.0;
		if (tooth > 0.0) {
			// Stone's grain moves it along its ramp: veins and patches come out as the ramp's own colors.
			bed = texture(mineral, surface_pos * vec3(0.78, 2.8, 0.96)).r;
			float grit = texture(mineral, surface_pos * 6.3).r - 0.5;
			float vein = 1.0 - smoothstep(0.012, 0.055 + fwidth(bed), abs(bed - 0.54));
			float fine = 1.0 - smoothstep(0.004, 0.024, length(fwidth(surface_pos)));
			t += tooth * (0.10 * (bed - 0.5) + fine * (0.05 * grit - 0.05 * vein));
		}
		// A leaf is lighter along one side of its midrib.
		t += 0.05 * clamp(leaf_uv.y, -1.0, 1.0) - 0.07 * smoothstep(0.03, 0.45, abs(leaf_uv.y));
		float blend = clamp(fwidth(t) * float(ramp_id.y), 0.03, 0.5);
		if (u_look == 2 || u_look == 4) blend = 0.5;
		if (u_look == 3) {
			ivec2 cell = ivec2(FRAGCOORD.xy) & ivec2(3);
			t += (float(int[16](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5)[cell.y * 4 + cell.x]) / 16.0 - 0.47) * 0.9 / float(ramp_id.y);
			blend = 0.01;
		}
		if (u_look == 5 && glowing.x == 0.0) {
			t = t < 0.2 ? 0.07 : t < 0.47 ? 0.4 : 0.76;
			blend = 0.01;
		}
		vec3 body = wash == vec3(0.0) ? vec3(0.0) : stepped(ramp_id, t, blend);
		vec3 pigment = body * wash + shine;
		if (glowing.x > 0.0) {
			float v = peak(body);
			pigment = emit(mix(body, wash * v, glowing.y), (0.35 + 2.6 * v * v) * glowing.x) + shine;
		}
		if (glaze_amount > 0.0) {
			vec2 edge = abs(fract(surface_pos.xz)-0.5);
			float deposit = 0.95 * glaze_amount + 0.85 * (bed - 0.5) - 0.45 * smoothstep(0.37, 0.5, max(edge.x, edge.y));
			pigment = mix(pigment, body * glaze_wash + glaze_shine, smoothstep(0.18, 0.88, deposit));
		}
		pigment *= 1.0 - soft.y * d2;
		if (code != SOFT) {
			float v = peak(pigment);
			if (v > 0.70) pigment *= (0.70 + 0.17 * (1.0 - exp(-(v - 0.70) / 0.17))) / v;
		}
#ifdef PAINT
	// Additive blending squares ALPHA into the weight's sum and multiplies the color by it.
	ALBEDO = max(pigment, vec3(0.0)) * sqrt(weight);
	ALPHA = sqrt(weight);
#else
		ALBEDO = pigment;
	}
#endif
}
