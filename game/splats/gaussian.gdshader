shader_type spatial;
render_mode unshaded, cull_disabled, skip_vertex_transform, shadows_disabled, fog_disabled;
#include "res://splats/project.gdshaderinc"

// A splat is a sample of a sculpture's surface, drawn as a disc of its material ramp. COLOR = (ramp row + 256 kind,
// light, lantern + bounce, the light's slope across it), CUSTOM.xy = its surface normal. Each pixel shows the splat
// whose center lies nearest it on the surface the eye meets first: a splat sinks away from the eye toward its rim.
// Surfaces are painted in a continuous wet-edge watercolor wash along their ramp with hue-shifted nocturnal color
// science: indigo-violet shadows, lush emerald flora, rain-slick stone catchlights, and warm amber/magic light pools.
uniform sampler2D palette : source_color, filter_nearest;
uniform sampler2D finishes : filter_nearest; // per row: (specular, gloss, anisotropy, fresnel), (sheen, translucency, metal, facet)
uniform vec4 u_light_pos[16]; // xyz = world pos, w = 1 / radius
uniform vec4 u_light_col[16]; // rgb = linear color, a = intensity
uniform float u_light_core[16];
uniform int u_light_count = 0;
uniform vec4 u_island = vec4(11.0, 6.5, 0.09, 0.15);
uniform float u_ambient = 0.39;
uniform float u_moon = 0.55;
uniform sampler3D mineral : repeat_enable, filter_linear;
uniform sampler2D surface_map : hint_default_black, repeat_disable, filter_nearest;
uniform vec3 u_lamp = vec3(1.0, 0.52, 0.14);
uniform vec3 u_bounce = vec3(0.24, 0.90, 0.96);
uniform vec3 u_moon_dir = vec3(-0.6, 0.64, -0.48);
uniform mat4 u_shadow;
uniform sampler2D u_shadow_land : filter_nearest, repeat_disable;
uniform sampler2D u_shadow_movers : filter_nearest, repeat_disable;
uniform float u_water = -0.47;

instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform vec4 rim = vec4(0.0);
instance uniform vec4 gait = vec4(0.0);
instance uniform bool land = false;

const int SOLID = 0, FOLIAGE = 1, LOOSE = 2, GLOW = 3, FX = 4, SMOKE = 5, FLAT = 6, MOTE = 7;
const uint SHADOW_VIEW = 262144u, MIRROR_VIEW = 524288u;
const vec3 MOONLIGHT = vec3(0.84, 0.90, 1.0);
const float EDGE = 3.0;
const float SINK = 0.4;

varying vec2 kernel;
varying flat ivec2 ramp_id;
varying float tone;
varying vec3 wash;
varying vec3 shine;
varying vec3 surface_pos;
varying vec3 face;
varying flat vec2 glowing;
varying flat float tooth;
varying vec3 glaze_wash;
varying vec3 glaze_shine;
varying flat float glaze_amount;
varying vec2 leaf_uv;
varying flat vec3 soft;
varying flat uint code;
varying float height;
varying flat uint flags; // bit 0: paved, 1: foliage/velvet

float bayer4(ivec2 p) {
	return float(int[16](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5)[(p.y & 3) * 4 + (p.x & 3)]) / 16.0;
}

vec3 hue_grade(vec3 c, float t, vec3 s_tint, vec3 m_tint, vec3 h_tint, float sat) {
	vec3 tint_k = t < 0.5 ? mix(s_tint, m_tint, t * 2.0) : mix(m_tint, h_tint, (t - 0.5) * 2.0);
	vec3 g = c * tint_k;
	float l = dot(g, vec3(0.2126, 0.7152, 0.0722));
	return max(mix(vec3(l), g, sat), vec3(0.0));
}

vec3 stop(ivec2 id, float t) {
	return texelFetch(palette, ivec2(clamp(int(t * float(id.y)), 0, id.y - 1), id.x), 0).rgb;
}

vec3 ramp(int row, float t) {
	int len = int(texelFetch(palette, ivec2(0, row), 0).a * 255.0 / 16.0 + 0.5);
	float u = clamp(t * float(len) - 0.5, 0.0, float(len - 1));
	int i = min(int(u), len - 2);
	return mix(texelFetch(palette, ivec2(i, row), 0).rgb, texelFetch(palette, ivec2(i + 1, row), 0).rgb, smoothstep(0.0, 1.0, u - float(i)));
}

float peak(vec3 c) { return max(c.r, max(c.g, c.b)); }

vec3 emit(vec3 c, float gain) {
	float v = peak(c);
	return pow(c / max(v, 1e-4), vec3(1.5)) * v * gain;
}

float gleam(vec3 n, vec3 grain, vec3 h, float gloss, float aniso) {
	float gh = dot(grain, h);
	return pow(mix(max(dot(n, h), 0.0), sqrt(max(1.0 - gh * gh, 0.0)), aniso), gloss) * (gloss + 6.0) * 0.03;
}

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
	mat3 model = mat3(MODEL_MATRIX);
	vec3 e2 = normalize(model[2]), e1 = normalize(model[1] - e2 * dot(model[1], e2));
	vec3 n = mat3(cross(e1, e2), e1, e2) * octahedral(INSTANCE_CUSTOM.xy);
	float facing = dot(n, eye);
	if (kind == LOOSE && facing < 0.0) { n = -n; facing = -facing; }

	float pixels, narrow;
	vec3 vpos = project_splat(MODELVIEW_MATRIX, PROJECTION_MATRIX, VIEWPORT_SIZE, kernel, 0.62, pixels, narrow);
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
	soft = vec3(1.0, 0.0, SINK * narrow);
	code = kind >= GLOW ? SOFT : 0u;
	flags = 0u;

	bool hidden = shadow_view ? kind >= FX || (kind == SOLID && facing > 0.15) : kind == SOLID && facing < -0.3;
	if (pixels < 0.12 || hidden || (mirror_view && world.y < u_water - 0.3)
			|| any(greaterThan(abs(clip.xy / max(abs(clip.w), 1e-5)), vec2(1.16)))) {
		VERTEX = vec3(0.0, 0.0, 100.0);
	} else if (shadow_view) {
		VERTEX = vpos;
	} else {
		float seed = fract(float(INSTANCE_ID) * 0.61803399);
		bool articulated = INSTANCE_CUSTOM.w > 1.0;
		vec3 across_dab = (surface_pos - world) / radius;
		int sloped = int(COLOR.a + 0.5);
		float run = 0.0;
		if (kind < FX && sloped != 0) {
			float ta = 1.0 / (1.0 + max(n.y, -0.9999)), tb = -n.x * n.z * ta;
			run = dot((vec2(float(sloped & 31), float(sloped >> 5)) - 16.0) / 192.0, vec2(dot(across_dab, vec3(1.0 - n.x * n.x * ta, -n.x, tb)), dot(across_dab, vec3(tb, -n.z, 1.0 - n.z * n.z * ta))));
		}
		if (!articulated && (kind == SOLID || kind == GLOW) && INSTANCE_CUSTOM.w != 0.0) {
			n = normalize(n + (across_dab - n * dot(across_dab, n)) * INSTANCE_CUSTOM.w);
			facing = dot(n, eye);
			face = n;
		}
		if (dot(gait.xyz, gait.xyz) > 1e-6)
			vpos += mat3(VIEW_MATRIX) * vec3(gait.x * INSTANCE_CUSTOM.z,
				gait.w > 0.5 ? gait.y * (INSTANCE_CUSTOM.w - 2.0) : max(0.0, gait.y * (INSTANCE_CUSTOM.w - 2.0)), gait.z * INSTANCE_CUSTOM.z);
		if (kind == FOLIAGE) {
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
			if (kind == MOTE && moonlit(world, vec3(0.0), seed) < 0.2) VERTEX = vec3(0.0, 0.0, 100.0);
		}
		vec4 fa = texelFetch(finishes, ivec2(0, row), 0), fb = texelFetch(finishes, ivec2(1, row), 0);
		float gloss = exp2(2.0 + 7.0 * fa.y);
		vec3 ns = fb.a > 0.0 ? normalize(n + fb.a * 0.09 * (fract(seed * vec3(1.0, 57.0, 113.0)) - 0.5)) : n;
		vec3 across = normalize(cross(n, abs(n.y) < 0.95 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0)));
		vec3 glint = vec3(0.0);
		float fresnel = pow(1.0 - clamp(facing, 0.0, 1.0), 2.5);

		if (kind >= FX) {
			vec3 c = ramp(row, COLOR.g);
			float v = peak(c);
			vec3 hue = ramp(row, min(COLOR.g, 0.6));
			shine = kind == FX || kind == MOTE ? emit(mix(c, hue * (v / max(peak(hue), 1e-4)), 0.78), 0.85 + 2.4 * v * v * v) : c;
			if (kind == MOTE) shine *= moonlit(world, vec3(0.0), seed) * 0.55;
		} else if (kind == GLOW) {
			float level = float(int(COLOR.g + 0.5) & 127) / 127.0 + run;
			tone = level + 0.2 * (facing * facing - 0.45);
			vec3 top = texelFetch(palette, ivec2(ramp_id.y - 1, row), 0).rgb;
			bool grey = min(tint.r, min(tint.g, tint.b)) > 0.97 * peak(tint.rgb) || min(top.r, min(top.g, top.b)) < 0.9 * peak(top);
			wash = tint.rgb;
			glowing = vec2(1.0 + 0.07 * sin(TIME * 3.4 + world.y * 5.2 + world.x * 1.7), grey ? 0.0 : 1.0);
			vec3 hue = grey ? ramp(row, level) : tint.rgb;
			shine = (hue / max(peak(hue), 1e-4) + 0.5) * fa.x * (gleam(ns, across, normalize(u_moon_dir + eye), gloss, 0.0) * 0.6 + fa.a * fresnel * 0.35);
		} else {
			int lg = int(COLOR.g + 0.5);
			float open = float(lg >> 7) / 15.0, reach = 0.45 + 0.55 * open;
			vec2 edge = (world.xz - u_island.xy) * u_island.zw;
			float dark = smoothstep(1.05, 1.7, length(edge)) * 0.4 + (1.0 - smoothstep(-1.1, 0.0, world.y)) * 0.45;
			float wrap = 0.12 + 0.6 * fb.y;

			float nl = dot(n, u_moon_dir), moon = clamp((nl + wrap) / (1.0 + wrap), 0.0, 1.0) * reach * u_moon;
			bool paved = land && INSTANCE_CUSTOM.z >= 2.0;
			flags = (paved ? 1u : 0u) | ((kind == FOLIAGE || fb.x > 0.25) ? 2u : 0u);
			float seen = nl > -0.5 ? (land ? INSTANCE_CUSTOM.z - (paved ? 2.0 : 0.0) : moonlit(world, n, seed)) * clear_of_movers(world, n) : 0.0;
			moon *= seen;
			float matte = 1.0 - 0.85 * smoothstep(0.7, 0.9, fa.a);
			float t = ((float(lg & 127) / 127.0 + run) * u_ambient + moon * matte) * (1.0 - dark);
			t += 0.12 * pow(1.0 - clamp(facing, 0.0, 1.0), 3.0) * clamp(nl + 0.5, 0.0, 1.0) * seen * reach * matte * (1.0 - dark);

			float spec_boost = paved ? 1.55 : 1.25;
			glint += MOONLIGHT * gleam(ns, across, normalize(u_moon_dir + eye), gloss, fa.z) * step(0.0, nl) * moon * 1.6 * spec_boost;

			// Baked golden lantern glow and marsh bounce, plus active spell lights.
			int lb = int(COLOR.b + 0.5);
			float lamp = float(lb & 31) / 15.5 * (0.9 + 0.1 * sin(TIME * 9.0 + world.x * 4.0 + world.z * 3.0)), bounce = float(lb >> 5) / 31.0;
			vec3 hue = u_lamp * (lamp * 1.64) + u_bounce * (bounce * 1.36);
			float gain = lamp * 2.05 + bounce * 0.68;
			for (int i = 0; i < u_light_count; i++) {
				vec3 d = u_light_pos[i].xyz - world;
				float far = length(d), r = far * u_light_pos[i].w;
				if (r < 1.0) {
					vec3 l = d / max(far, 1e-4);
					float inside = 1.0 - smoothstep(0.6, 1.3, far / max(u_light_core[i], 1e-3));
					float nd = mix(dot(n, l), 1.0, inside), fall = (1.0 - r) * (1.0 - r) * u_light_col[i].a * reach * (1.0 - 0.6 * inside);
					float k = fall * clamp((nd + wrap + 0.15) / (1.15 + wrap), 0.0, 1.0) * 1.48;
					gain += k;
					hue += u_light_col[i].rgb * k;
					glint += u_light_col[i].rgb * (fall * step(0.0, nd) * (1.0 - inside) * gleam(ns, across, normalize(l + eye), gloss, fa.z) * spec_boost);
				}
			}
			t += (1.0 - exp(-gain * 0.9)) * 0.68 * matte;
			hue /= max(peak(hue), 1e-4);

			// Rain-slick cobblestone Fresnel sheen catching lanterns, spells, and cool indigo sky.
			float wet_spec = (paved ? 0.18 : 0.08) * pow(1.0 - clamp(facing, 0.0, 1.0), 3.0) * open;
			glint += mix(vec3(0.06, 0.14, 0.30), hue, clamp(gain * 1.15, 0.0, 0.88)) * wet_spec * 1.5;

			// Calm the flagstones slightly so heroes and glowing spell pools own the brightest values.
			t = t * (paved ? 0.82 : 1.02) + (!land ? 0.07 : 0.0);
			t += fb.x * fresnel * (0.05 + 0.5 * t);
			vec3 sky = mix(vec3(0.045, 0.11, 0.15), vec3(0.012, 0.02, 0.05), clamp(reflect(-eye, n).y, 0.0, 1.0));
			glint += sky * (fa.a * (0.04 + 0.96 * fresnel) * open * 3.0 / max(fa.x, 0.05));

			tone = clamp(t, 0.0, 0.999);
			vec3 mirror = mix(vec3(1.0), ramp(row, 0.86) * 1.6, fb.z);
			wash = mix(tint.rgb, vec3(1.0), fb.z) * mix(vec3(1.0), hue * 1.66, clamp(gain * 1.10, 0.0, 0.84));
			shine = glint * (paved ? max(fa.x, 0.58) : fa.x) * mirror * (1.0 - dark);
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
				if (coat == 5) { glaze_wash = vec3(0.1,0.075,0.065); glaze_shine = (sky * 0.9 + min(glint * 0.14, vec3(0.25))) * (0.2 + fresnel); }
			}
		}
		shine += rim.rgb * (rim.a * pow(1.0 - clamp(facing, 0.0, 1.0), 3.0));
	}
}

void fragment() {
	float d2 = dot(kernel, kernel) / soft.x;
	if (d2 > EDGE) discard;
	if (abs(leaf_uv.y) + 0.78 * abs(leaf_uv.x) > 1.68) discard;
	vec4 sunk = PROJECTION_MATRIX * vec4(VERTEX.xy, VERTEX.z - soft.z * d2, 1.0);
	DEPTH = sunk.z / sunk.w;
	if ((CAMERA_VISIBLE_LAYERS & SHADOW_VIEW) != 0u) {
		float depth = -VERTEX.z * 4.0;
		ALBEDO = vec3(floor(depth) / 256.0, fract(depth), 0.0);
	} else {
		if ((CAMERA_VISIBLE_LAYERS & MIRROR_VIEW) != 0u && height < u_water) discard;
		float t = tone;
		float bed = 0.0;
		if (tooth > 0.0) {
			bed = texture(mineral, surface_pos * vec3(0.78, 2.8, 0.96)).r;
			t += tooth * 0.045 * (bed - 0.5);
		}
		t += 0.05 * clamp(leaf_uv.y, -1.0, 1.0) - 0.07 * smoothstep(0.03, 0.45, abs(leaf_uv.y));
		float b4 = bayer4(ivec2(FRAGCOORD.xy)) + 0.03;
		vec3 body = vec3(0.0);

		if (glowing.x > 0.0) {
			t += (b4 - 0.5) * 0.5 / float(ramp_id.y);
			body = wash == vec3(0.0) ? vec3(0.0) : stop(ramp_id, t);
		} else {
			// Continuous watercolor wash with wet-edge pigment pooling along shade/mid borders
			// and gilded-moonmist hue shifting (indigo shadows, emerald flora, warm ivory highlights).
			float raw_t = clamp(t, 0.0, 0.999);
			body = wash == vec3(0.0) ? vec3(0.0) : ramp(ramp_id.x, clamp(raw_t * 1.05, 0.02, 0.98));
			float pool = exp(-pow((raw_t - 0.22) * 22.0, 2.0)) * 0.20 + exp(-pow((raw_t - 0.48) * 20.0, 2.0)) * 0.13;
			body *= (1.0 - pool);
			bool is_foliage = (flags & 2u) != 0u;
			vec3 s_t = vec3(0.56, 0.60, 1.22);
			vec3 m_t = is_foliage ? vec3(0.76, 1.32, 0.90) : vec3(0.92, 0.96, 1.08);
			vec3 h_t = is_foliage ? vec3(1.06, 1.32, 0.84) : vec3(1.24, 1.14, 1.02);
			body = hue_grade(body, raw_t, s_t, m_t, h_t, 1.26);
			if ((flags & 1u) != 0u) body *= 0.74;
		}

		vec3 pigment = body * wash + shine;
		if (glowing.x > 0.0) {
			float v = peak(body);
			pigment = emit(mix(body, wash * v, glowing.y), (0.35 + 2.6 * v * v) * glowing.x * 1.12) + shine;
		}
		if (glaze_amount > 0.0) {
			vec2 edge = abs(fract(surface_pos.xz) - 0.5);
			float deposit = 0.95 * glaze_amount + 0.85 * (bed - 0.5) - 0.45 * smoothstep(0.37, 0.5, max(edge.x, edge.y));
			if (deposit > 0.35 + 0.3 * b4) pigment = body * glaze_wash + glaze_shine;
		}
		pigment *= 1.0 - soft.y * d2;
		uint stowed = SOFT;
		if (code != SOFT) {
			float v = peak(pigment);
			if (v > 0.78) pigment *= (0.78 + 0.17 * (1.0 - exp(-(v - 0.78) / 0.17))) / v;
			stowed = normal_code(normalize(face));
		}
		ALBEDO = stow(pigment, stowed);
	}
}
