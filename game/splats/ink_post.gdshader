shader_type spatial;
render_mode unshaded, cull_disabled, depth_test_disabled, depth_draw_never, fog_disabled;
#include "res://splats/project.gdshaderinc"

// Resolve: painterly Kuwahara pixel brushwork, variable-weight calligraphic ink and wet bevels from
// stowed normals and depth, drifting water mist, moon shafts, spell light scatter, heat shimmer, and vignette.
uniform sampler2D screen_tex : hint_screen_texture, filter_nearest;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform vec3 ink = vec3(0.011, 0.012, 0.030);
uniform vec3 moon = vec3(0.68, 0.82, 1.0);
uniform int debug = 0; // 1 shows the stowed normals, 2 the air alone

uniform vec4 u_light_pos[16];
uniform vec4 u_light_col[16];
uniform int u_light_count = 0;
uniform vec4 u_heat[8];
uniform float u_heat_gain[8];
uniform int u_heat_count = 0;
uniform mat4 u_shadow;
uniform sampler2D u_shadow_land : filter_nearest, repeat_disable;
uniform vec3 u_moon_dir = vec3(-0.6, 0.64, -0.48);
uniform float u_water = -0.47;
uniform vec4 u_island = vec4(11.0, 6.5, 0.09, 0.15);
uniform float u_mist = 1.42;

const float MIST_DEEP = 0.34;
const int SHAFT_STEPS = 10;

void vertex() {
	POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(52.839, 161.39))) * 41817.419);
}

float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p), u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
}

void fragment() {
	ivec2 size = ivec2(VIEWPORT_SIZE);
	ivec2 p = ivec2(FRAGCOORD.xy);
	float scale = VIEWPORT_SIZE.y / 1080.0;
	mat4 unproject = INV_VIEW_MATRIX * INV_PROJECTION_MATRIX;
	vec3 cam_fwd = -INV_VIEW_MATRIX[2].xyz;
	#define WORLD(pixel, z) (unproject * vec4((vec2(pixel) + 0.5) / VIEWPORT_SIZE * 2.0 - 1.0, z, 1.0))
	#define DEPTH(pixel) texelFetch(depth_tex, clamp(pixel, ivec2(0), size - 1), 0).r

	vec4 near = WORLD(p, 1.0), far = WORLD(p, DEPTH(p));
	vec3 origin = near.xyz / near.w, ray = far.xyz / far.w - origin;
	float reach = length(ray);
	ray /= reach;

	// Heat between the eye and the scene bends the view.
	vec2 bend = vec2(0.0);
	for (int i = 0; i < u_heat_count; i++) {
		vec3 d_v = u_heat[i].xyz - origin;
		float along = dot(d_v, ray), radius = abs(u_heat[i].w), off = length(d_v - ray * along) / radius;
		if (off < 1.0 && reach > along - radius) {
			float k = (1.0 - off) * (1.0 - off) * u_heat_gain[i], phase = FRAGCOORD.y / scale * 0.21 + TIME * 7.0 + float(i) * 1.7;
			bend += u_heat[i].w > 0.0
				? k * vec2(sin(phase + 2.0 * sin(FRAGCOORD.x / scale * 0.13 - TIME * 2.3)), 0.5 * cos(phase * 1.3))
				: k * 1.8 * normalize(vec2(d_v.z, -d_v.x) * mat2(vec2(ray.z, -ray.x), vec2(-ray.x, -ray.z)) + 1e-4) * sin(off * 9.0 - TIME * 5.0);
		}
	}
	if (dot(bend, bend) > 0.0) {
		p = clamp(p + ivec2(round(bend * max(2.6 * scale, 1.4))), ivec2(0), size - 1);
		far = WORLD(p, DEPTH(p));
		ray = far.xyz / far.w - origin;
		reach = length(ray);
		ray /= reach;
	}

	vec3 col;
	uint code = unstow(texelFetch(screen_tex, p, 0).rgb, col);
	float d = dot(ray * reach, cam_fwd);
	bool surface = DEPTH(p) > 0.0;

	if (surface && code < SOFT) {
		vec3 n = code_normal(code);
		vec2 nv = (mat3(VIEW_MATRIX) * n).xy;

		// Fetch the 3x3 neighborhood once; share across depth-safe 4-quadrant Kuwahara and cardinal contour detection.
		vec3 nb_c[9];
		uint nb_code[9];
		float nb_d[9];
		for (int dy = -1; dy <= 1; dy++) {
			for (int dx = -1; dx <= 1; dx++) {
				int idx = (dy + 1) * 3 + (dx + 1);
				if (idx == 4) {
					nb_c[4] = col; nb_code[4] = code; nb_d[4] = d;
				} else {
					ivec2 q = clamp(p + ivec2(dx, dy), ivec2(0), size - 1);
					nb_code[idx] = unstow(texelFetch(screen_tex, q, 0).rgb, nb_c[idx]);
					vec4 qw = WORLD(q, DEPTH(q));
					nb_d[idx] = dot(qw.xyz / qw.w - origin, cam_fwd);
				}
			}
		}

		// Depth-safe 4-quadrant Kuwahara: turns raw splats into clean painterly brush clusters without crossing silhouettes.
		const int Q[16] = int[16](0, 1, 3, 4,  1, 2, 4, 5,  3, 4, 6, 7,  4, 5, 7, 8);
		float best_var = 1e9;
		vec3 best_mean = col;
		for (int qi = 0; qi < 4; qi++) {
			vec3 m = vec3(0.0), m2 = vec3(0.0);
			int cnt = 0;
			for (int k = 0; k < 4; k++) {
				int idx = Q[qi * 4 + k];
				if (nb_code[idx] < SOFT && abs(nb_d[idx] - d) < 0.22) {
					m += nb_c[idx]; m2 += nb_c[idx] * nb_c[idx]; cnt++;
				}
			}
			if (cnt >= 2) {
				m /= float(cnt);
				float v = dot(max(m2 / float(cnt) - m * m, vec3(0.0)), vec3(1.0));
				if (v < best_var) { best_var = v; best_mean = m; }
			}
		}
		col = mix(col, best_mean, 0.86);

		// Contours & wet edge bevels from the 4 already-fetched cardinal neighbors: up(1), down(7), left(3), right(5).
		const int CARD[4] = int[4](1, 7, 3, 5);
		const ivec2 OFF[4] = ivec2[4](ivec2(0, -1), ivec2(0, 1), ivec2(-1, 0), ivec2(1, 0));
		float lit = smoothstep(0.7, 1.4, max(col.r, max(col.g, col.b)));
		float gap = 0.0, gap_top = 0.0, lip = 0.0, crease = 0.0, shadow = 0.0;
		for (int i = 0; i < 4; i++) {
			int idx = CARD[i];
			float step_ = nb_d[idx] - d;
			if (step_ > 0.26) {
				float g = smoothstep(0.26, 0.82, step_);
				if (i == 0) { gap_top = max(gap_top, g); lip = max(lip, 0.75 * g); }
				else gap = max(gap, g);
			} else if (nb_code[idx] < SOFT && abs(step_) < 0.15) {
				vec3 on = code_normal(nb_code[idx]);
				vec2 turn = (mat3(VIEW_MATRIX) * on).xy - nv;
				float sharp = smoothstep(0.25, 0.6, 1.0 - dot(n, on));
				if (dot(turn, vec2(float(OFF[i].x), float(-OFF[i].y))) > 0.0) lip = max(lip, sharp * (0.35 + 0.65 * clamp(n.y, 0.0, 1.0)));
				else crease = max(crease, sharp);
			}
		}

		// Soft contact AO where forms meet.
		for (int i = 0; i < 8; i++) {
			float a = float(i) * 0.7854 + ign(FRAGCOORD.xy) * 0.7854;
			ivec2 q = p + ivec2(round(vec2(cos(a), sin(a)) * max(scale * (i % 2 == 0 ? 3.0 : 8.0), 1.0)));
			vec4 there = WORLD(q, DEPTH(q));
			float nearer = d - dot(there.xyz / there.w - origin, cam_fwd);
			shadow += smoothstep(0.03, 0.22, nearer) * (1.0 - smoothstep(0.5, 1.1, nearer)) * (i % 2 == 0 ? 1.0 : 0.6);
		}

		// Variable-weight calligraphic sel-out ink (rich in shadows, feathering on bright moonlit rims) + wet bevels.
		float luma = dot(col, vec3(0.2126, 0.7152, 0.0722));
		col *= 1.0 - 0.082 * shadow * (1.0 - lit);
		if (crease > 0.54) col *= mix(0.58, 0.82, smoothstep(0.05, 0.36, luma));
		float ink_w = smoothstep(0.30, 0.70, max(gap, gap_top * 0.62)) * mix(0.92, 0.48, smoothstep(0.08, 0.42, luma));
		vec3 callig_ink = mix(ink, col * 0.16 + ink * 0.75, 0.55);
		col = mix(col, callig_ink, ink_w * (1.0 - lit));
		if (gap < 0.06 && lip > 0.40) col += (col * 0.28 + moon * 0.020) * lip * (1.0 - lit);
		if (debug == 1) col = n * 0.5 + 0.5;
	}

	// Air: drifting water mist, moonlight shafts, and volumetric spell/lantern scattering.
	vec3 air = vec3(0.0);
	float veil = 1.0;
	if (u_mist > 0.0) {
		float top = u_water + 3.2;
		float enter = origin.y > top ? (ray.y < -1e-4 ? clamp((top - origin.y) / ray.y, 0.0, reach) : reach) : 0.0;
		float exit_air = ray.y > 1e-4 ? clamp((top - origin.y) / ray.y, 0.0, reach) : reach;
		if (ray.y < -1e-4) exit_air = min(exit_air, max(0.0, (u_water - origin.y) / ray.y));
		float span = clamp(exit_air - enter, 0.0, 40.0);
		vec3 from = origin + ray * enter;
		vec3 end = from + ray * span;
		float ea = exp(-(from.y - u_water) / MIST_DEEP), eb = exp(-max(end.y - u_water, 0.0) / MIST_DEEP), fall = end.y - from.y;
		float column = abs(fall) > 1e-3 ? span * MIST_DEEP * (ea - eb) / fall : span * ea;
		vec3 low = end + ray * min(0.0, (end.y - u_water - MIST_DEEP) / max(-ray.y, 0.05));
		float banks = noise(low.xz * 0.42 + vec2(TIME * 0.035, -TIME * 0.021)) * noise(low.xz * 1.1 - vec2(TIME * 0.05, TIME * 0.03));
		float offshore = smoothstep(0.75, 1.5, length((low.xz - u_island.xy) * u_island.zw));
		float thick = column * u_mist * (0.25 + 2.6 * banks + 1.2 * offshore);
		float mist_amount = 1.0 - exp(-thick * 0.42);
		veil = exp(-thick * 0.42 - span * 0.002);

		float shafts = 0.0, pace = span / float(SHAFT_STEPS), start = ign(FRAGCOORD.xy);
		for (int i = 0; i < SHAFT_STEPS; i++) {
			vec3 at = from + ray * ((float(i) + start) * pace);
			vec3 m = (u_shadow * vec4(at, 1.0)).xyz;
			bool open = any(greaterThan(abs(m.xy), vec2(0.5))) || m.z - 0.05 < textureLod(u_shadow_land, m.xy + 0.5, 0.0).r;
			shafts += float(open) * (0.035 + exp(-max(at.y - u_water, 0.0) / (MIST_DEEP * 2.2)));
		}
		float toward = 0.6 + 0.9 * pow(max(dot(ray, -u_moon_dir) * 0.5 + 0.5, 0.0), 3.0);
		air += moon * (shafts * pace * 0.011 * toward * u_mist * 1.95);
		air += vec3(0.018, 0.026, 0.044) * mist_amount;

		vec3 glows = vec3(0.0);
		for (int i = 0; i < u_light_count; i++) {
			vec3 to = u_light_pos[i].xyz - origin;
			float along = dot(to, ray), radius = 0.9 / u_light_pos[i].w, off2 = dot(to, to) - along * along;
			if (off2 < radius * radius) {
				float off = sqrt(max(off2, 0.0) + 0.006), window = 1.0 - off2 / (radius * radius);
				float glow = (atan((reach - along) / off) - atan(-along / off)) / off;
				float damp = 0.35 + exp(-max(u_light_pos[i].y - u_water, 0.0) / 0.9);
				glows += u_light_col[i].rgb * (u_light_col[i].a * glow * window * window * damp * 0.0085 * u_mist * 1.85);
			}
		}
		air += glows / (1.0 + 2.2 * max(glows.r, max(glows.g, glows.b)));
	}
	col = col * veil + air;

	float l = dot(col, vec3(0.2126, 0.7152, 0.0722));
	col = max(mix(vec3(l), col, 1.10), vec3(0.0));
	if (debug == 2) col = air;

	vec2 v = (FRAGCOORD.xy / VIEWPORT_SIZE) * 2.0 - 1.0;
	ALBEDO = col * (1.0 - 0.30 * dot(v * vec2(0.8, 0.9), v * vec2(0.8, 0.9)));
}
