shader_type spatial;
render_mode unshaded, cull_disabled, skip_vertex_transform, shadows_disabled, fog_disabled;
#include "res://splats/project.gdshaderinc"

// A splat is one dab of its material ramp. COLOR = (ramp row + 256 kind, light, lantern, bounce), CUSTOM.xy = its
// surface normal. Sky light is baked; the moon, lanterns, spell lights and the eye's angle walk the dab along its ramp
// and add the glints its finish allows, so light wraps the sculpted form and changes as the camera orbits.
// Effect particles are unlit: COLOR.g is heat along the ramp, COLOR.b coverage (0.5 = solid, less thins it, more
// hardens the rim). FX glows and cools from core to rim, SMOKE only cools, FLAT is one stop, MOTE is dust that
// shows only where moonlight reaches it.
uniform sampler2D palette : source_color, filter_nearest;
uniform sampler2D finishes : filter_nearest; // per row: (specular, gloss, anisotropy, fresnel), (sheen, translucency, metal, facet)
uniform vec4 u_light_pos[16]; // xyz = world pos, w = 1 / radius
uniform vec4 u_light_col[16]; // rgb = linear color, a = intensity
uniform int u_light_count = 0;
uniform vec4 u_island = vec4(11.0, 6.5, 0.09, 0.15); // xz center, 1 / radii: darkness gathers outside
uniform float u_ambient = 0.54; // gain on the baked sky light
uniform float u_moon = 0.52;    // ramp a surface facing the moon gains
uniform float u_grain = 0.5;    // ramp stops of per-splat variation
uniform vec3 u_lamp = vec3(1.0, 0.52, 0.18);
uniform vec3 u_bounce = vec3(0.25, 0.85, 1.0);
uniform vec3 u_moon_dir = vec3(-0.6, 0.64, -0.48);
uniform mat4 u_shadow; // world to the moon's map: xy + 0.5 is the texture coordinate, z the depth along its rays
uniform sampler2D u_shadow_land : filter_nearest, repeat_disable;   // depth of the land, cast once
uniform sampler2D u_shadow_movers : filter_nearest, repeat_disable; // depth of whatever moves, this frame: (floor, fract) of 4 x depth
uniform float u_water = -0.47; // the mirror view shows only what stands above this height

instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform vec4 rim = vec4(0.0); // light caught on the silhouette: rgb, strength
instance uniform vec4 gait = vec4(0.0); // stride on xz, lift on y; w marks a flier (it only beats)
instance uniform bool land = false; // stamped ground: CUSTOM.z is its baked moonlight

const int SOLID = 0, FOLIAGE = 1, LOOSE = 2, GLOW = 3, FX = 4, SMOKE = 5, FLAT = 6, MOTE = 7;
const uint SHADOW_VIEW = 262144u, MIRROR_VIEW = 524288u;
const vec3 MOONLIGHT = vec3(0.62, 0.78, 1.0);
const float EDGE = 3.0; // kernel radius squared where a dab ends

varying vec2 kernel;
varying flat vec3 dab;   // the splat's color
varying flat vec2 soft;  // coverage (0 = solid dab), falloff toward the rim
varying flat uint code;  // what the resolve pass reads back: surface normal, or SOFT for no contour
varying float height;    // world height, for the mirror view's cut at the water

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
float shine(vec3 n, vec3 grain, vec3 h, float gloss, float aniso) {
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
	vec2 packed = textureLod(u_shadow_movers, at.xy + 0.5, 0.0).rg;
	return step(at.z - 0.08, (floor(packed.r * 256.0 + 0.5) + packed.g) * 0.25);
}

void vertex() {
	kernel = VERTEX.xy * 3.6;
	bool shadow_view = (CAMERA_VISIBLE_LAYERS & SHADOW_VIEW) != 0u, mirror_view = (CAMERA_VISIBLE_LAYERS & MIRROR_VIEW) != 0u;
	int packed = int(COLOR.r + 0.5), row = packed & 255, kind = packed >> 8;
	vec3 world = MODEL_MATRIX[3].xyz;
	vec3 eye = PROJECTION_MATRIX[3][3] == 0.0 ? normalize(INV_VIEW_MATRIX[3].xyz - world) : INV_VIEW_MATRIX[2].xyz;
	// The splat's own matrix is lower triangular, so what is left of MODEL_MATRIX's last columns is the model's rotation.
	mat3 model = mat3(MODEL_MATRIX);
	vec3 e2 = normalize(model[2]), e1 = normalize(model[1] - e2 * dot(model[1], e2));
	vec3 n = mat3(cross(e1, e2), e1, e2) * octahedral(INSTANCE_CUSTOM.xy);
	float facing = dot(n, eye);

	vec3 silhouette;
	float pixels;
	vec3 vpos = project_splat(MODELVIEW_MATRIX, PROJECTION_MATRIX, VIEWPORT_SIZE, kernel, 0.75, silhouette, pixels);
	vec4 clip = PROJECTION_MATRIX * vec4(MODELVIEW_MATRIX[3].xyz, 1.0);
	height = (INV_VIEW_MATRIX * vec4(vpos, 1.0)).y;
	// Sculptures are closed, so a dab facing away is hidden behind one that faces us. The moon's view keeps exactly
	// those, which is what lets a lit face never shadow itself.
	bool hidden = shadow_view ? kind >= FX || (kind == SOLID && facing > 0.15) : kind == SOLID && facing < -0.3;
	if (pixels < 0.12 || hidden || (mirror_view && world.y < u_water - 0.3)
			|| any(greaterThan(abs(clip.xy / max(abs(clip.w), 1e-5)), vec2(1.16)))) {
		VERTEX = vec3(0.0, 0.0, 100.0);
		dab = vec3(0.0);
		soft = vec2(0.0);
		code = 0u;
	} else if (shadow_view) {
		VERTEX = vpos;
		dab = vec3(0.0);
		soft = vec2(0.0);
		code = 0u;
	} else {
		float seed = fract(float(INSTANCE_ID) * 0.61803399);
		float grain = (seed - 0.5) * u_grain / 6.0;
		if (dot(gait.xyz, gait.xyz) > 1e-6)
			vpos += mat3(VIEW_MATRIX) * vec3(gait.x * INSTANCE_CUSTOM.z,
				gait.w > 0.5 ? gait.y * INSTANCE_CUSTOM.w : max(0.0, gait.y * INSTANCE_CUSTOM.w), gait.z * INSTANCE_CUSTOM.z);
		if (kind == FOLIAGE) {
			float gust = sin(world.x * 1.55 + world.z * 0.95 + TIME * 1.35) + 0.38 * sin(world.y * 3.8 - TIME * 2.1 + world.x);
			vpos += mat3(VIEW_MATRIX) * vec3(0.032, 0.013, 0.022) * gust;
		}
		VERTEX = vpos;
		soft = vec2(0.0, 0.05);
		code = normal_code(n);

		vec4 fa = texelFetch(finishes, ivec2(0, row), 0), fb = texelFetch(finishes, ivec2(1, row), 0);
		float gloss = exp2(2.0 + 7.0 * fa.y);
		// A faceted finish tilts each dab its own way, so facets flash one by one as the eye moves.
		vec3 ns = fb.a > 0.0 ? normalize(n + fb.a * 0.5 * (fract(seed * vec3(1.0, 57.0, 113.0)) - 0.5)) : n;
		vec3 across = normalize(cross(n, abs(n.y) < 0.95 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0)));
		vec3 glint = vec3(0.0);
		float fresnel = pow(1.0 - clamp(facing, 0.0, 1.0), 2.5);

		if (kind >= FX) {
			vec3 c = ramp(row, COLOR.g + grain * 0.5);
			float v = peak(c);
			// Heat takes its hue from the ramp's saturated middle: the pale top stops would bloom milky.
			vec3 hue = ramp(row, min(COLOR.g, 0.6));
			dab = kind == FX || kind == MOTE ? emit(mix(c, hue * (v / max(peak(hue), 1e-4)), 0.75), 0.85 + 2.4 * v * v * v) : c;
			if (kind == MOTE) {
				float seen = moonlit(world, vec3(0.0), seed);
				dab *= seen * 0.5;
				if (seen < 0.2) VERTEX = vec3(0.0, 0.0, 100.0);
			}
			soft = vec2(COLOR.b * 2.0, kind == FLAT ? 0.0 : 0.11);
			code = SOFT;
		} else if (kind == GLOW) {
			// A tint (crests, runes) gives a grey glow ramp its hue.
			float pulse = 1.0 + 0.07 * sin(TIME * 3.4 + world.y * 5.2 + world.x * 1.7);
			vec3 c = ramp(row, float(int(COLOR.g + 0.5) & 127) / 127.0 + grain);
			float v = peak(c);
			bool grey = min(tint.r, min(tint.g, tint.b)) > 0.97 * peak(tint.rgb);
			vec3 hue = grey ? c : tint.rgb * v;
			dab = emit(hue, (0.35 + 2.6 * v * v) * pulse);
			// Glass and gems: a facet that mirrors the moon flashes, the rim drinks the sky.
			glint = (hue / max(peak(hue), 1e-4) + 0.5) * fa.x * (shine(ns, across, normalize(u_moon_dir + eye), gloss, 0.0) * 0.6 + fa.a * fresnel * 0.35);
			dab += glint;
		} else {
			int lg = int(COLOR.g + 0.5);
			float open = float(lg >> 7) / 15.0, reach = 0.45 + 0.55 * open;
			vec2 edge = (world.xz - u_island.xy) * u_island.zw;
			float dark = smoothstep(1.05, 1.7, length(edge)) * 0.4 + (1.0 - smoothstep(-1.1, 0.0, world.y)) * 0.45;
			float wrap = 0.12 + 0.6 * fb.y;

			// Sky and moon.
			float nl = dot(n, u_moon_dir), moon = clamp((nl + wrap) / (1.0 + wrap), 0.0, 1.0) * reach * u_moon;
			if (moon > 0.0) moon *= (land ? INSTANCE_CUSTOM.z : moonlit(world, n, seed)) * clear_of_movers(world, n);
			// Standing water has no color of its own to light up: it stays dark and only mirrors.
			float matte = 1.0 - 0.85 * smoothstep(0.7, 0.9, fa.a);
			float t = (float(lg & 127) / 127.0 * u_ambient + moon * matte) * (1.0 - dark);
			glint += MOONLIGHT * shine(ns, across, normalize(u_moon_dir + eye), gloss, fa.z) * step(0.0, nl) * moon * 1.6;

			// Baked lantern and water bounce, then whatever is casting right now.
			float lamp = COLOR.b * (0.9 + 0.1 * sin(TIME * 9.0 + world.x * 4.0 + world.z * 3.0));
			vec3 hue = u_lamp * lamp + u_bounce * COLOR.a;
			float gain = lamp * 1.25 + COLOR.a * 0.5;
			for (int i = 0; i < u_light_count; i++) {
				vec3 d = u_light_pos[i].xyz - world;
				float far = length(d), r = far * u_light_pos[i].w;
				if (r < 1.0) {
					vec3 l = d / max(far, 1e-4);
					float nd = dot(n, l), fall = (1.0 - r) * (1.0 - r) * u_light_col[i].a * reach;
					float k = fall * clamp((nd + wrap + 0.15) / (1.15 + wrap), 0.0, 1.0);
					gain += k;
					hue += u_light_col[i].rgb * k;
					glint += u_light_col[i].rgb * (fall * step(0.0, nd) * shine(ns, across, normalize(l + eye), gloss, fa.z));
				}
			}
			// Many lights crowd toward a ceiling instead of bleaching the ramp.
			t += (1.0 - exp(-gain * 0.9)) * 0.62 * matte;
			hue /= max(peak(hue), 1e-4);

			// The nap of moss and cloth brightens toward the silhouette; wet and polished things mirror the horizon there.
			t += fb.x * fresnel * (0.05 + 0.5 * t);
			vec3 sky = mix(vec3(0.045, 0.11, 0.15), vec3(0.012, 0.02, 0.05), clamp(reflect(-eye, n).y, 0.0, 1.0));
			glint += sky * (fa.a * (0.04 + 0.96 * fresnel) * open * 3.0 / max(fa.x, 0.05));

			vec3 body = ramp(row, clamp(t, 0.0, 0.999) + grain);
			// Metal mirrors in its own color and climbs its ramp where it catches light.
			vec3 mirror = mix(vec3(1.0), ramp(row, 0.86) * 1.6, fb.z);
			dab = body * tint.rgb * mix(vec3(1.0), hue * 1.45, clamp(gain * 0.8, 0.0, 0.7)) + glint * fa.x * mirror * (1.0 - dark);
		}
		dab += rim.rgb * (rim.a * pow(1.0 - clamp(facing, 0.0, 1.0), 3.0));
	}
}

void fragment() {
	float d2 = dot(kernel, kernel);
	if (d2 > EDGE) discard;
	// A thinned particle dissolves grain by grain from its rim inward.
	if (soft.x > 0.0 && ign(FRAGCOORD.xy) >= soft.x * clamp(2.0 - d2 * 0.66, 0.0, 1.0)) discard;
	if ((CAMERA_VISIBLE_LAYERS & SHADOW_VIEW) != 0u) {
		float depth = -VERTEX.z * 4.0;
		ALBEDO = vec3(floor(depth) / 256.0, fract(depth), 0.0);
	} else {
		if ((CAMERA_VISIBLE_LAYERS & MIRROR_VIEW) != 0u && height < u_water) discard;
		ALBEDO = stow(dab * (1.0 - soft.y * d2), code);
	}
}
