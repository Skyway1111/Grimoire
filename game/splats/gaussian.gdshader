shader_type spatial;
render_mode unshaded, cull_disabled, skip_vertex_transform, shadows_disabled;
#include "res://splats/project.gdshaderinc"

// Splat COLOR = (ramp row, baked light 0..1, baked lantern light, kind). Night, lamps and spells walk each
// splat along its own material ramp; a splat is one dab of that ramp's color, its grain fixed to the splat.
// Effect particles are unlit: COLOR.b is coverage (0.5 = solid, less thins it, more hardens the rim). FX glows and cools
// along its ramp from core to rim, SMOKE only cools, FLAT is one stop.
uniform sampler2D palette : source_color, filter_nearest;
uniform vec4 u_light_pos[16]; // xyz = world pos, w = 1 / radius
uniform vec4 u_light_col[16]; // rgb = linear color, a = intensity
uniform int u_light_count = 0;
uniform float u_night = 0.66;
uniform vec4 u_island = vec4(11.0, 6.5, 0.09, 0.15); // xz center, 1 / radii: darkness gathers outside
uniform float u_grain = 0.55; // ramp stops of per-splat variation
uniform vec3 u_lamp = vec3(1.0, 0.52, 0.18);

instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform vec3 gait = vec3(0.0);

const float FOLIAGE = 1.0, METAL = 2.0, GLOW = 3.0, FX = 4.0, SMOKE = 5.0, FLAT = 6.0;
const vec3 SUN = vec3(-0.48, 0.77, 0.42);
const float EDGE = 3.0; // kernel radius squared where a dab ends

varying vec2 kernel;
varying flat vec3 dab;   // the splat's color
varying flat vec2 soft;  // coverage (0 = solid dab), falloff toward the rim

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

void vertex() {
	kernel = VERTEX.xy * 3.6;
	vec3 normal;
	float pixels;
	vec3 vpos = project_splat(MODELVIEW_MATRIX, PROJECTION_MATRIX, VIEWPORT_SIZE, kernel, 0.75, normal, pixels);
	vec4 clip = PROJECTION_MATRIX * vec4(MODELVIEW_MATRIX[3].xyz, 1.0);
	if (pixels < 0.12 || any(greaterThan(abs(clip.xy / max(abs(clip.w), 1e-5)), vec2(1.16)))) {
		VERTEX = vec3(0.0, 0.0, 100.0);
		dab = vec3(0.0);
		soft = vec2(0.0);
	} else {
		vec3 world = MODEL_MATRIX[3].xyz;
		float kind = COLOR.a;
		int row = int(COLOR.r + 0.5);
		float grain = (fract(float(INSTANCE_ID) * 0.61803399) - 0.5) * u_grain / 6.0;
		if (dot(gait, gait) > 1e-6)
			vpos += mat3(VIEW_MATRIX) * vec3(gait.x * INSTANCE_CUSTOM.x,
				max(0.0, gait.y * INSTANCE_CUSTOM.y) + gait.y * INSTANCE_CUSTOM.z, gait.z * INSTANCE_CUSTOM.x);
		if (kind == FOLIAGE) {
			float gust = sin(world.x * 1.55 + world.z * 0.95 + TIME * 1.35) + 0.38 * sin(world.y * 3.8 - TIME * 2.1 + world.x);
			vpos += mat3(VIEW_MATRIX) * vec3(0.032, 0.013, 0.022) * gust;
		}
		VERTEX = vpos;
		soft = vec2(0.0, 0.05);

		if (kind >= FX) {
			vec3 c = ramp(row, COLOR.g + grain * 0.5);
			float v = peak(c);
			dab = kind == FX ? emit(c, 0.9 + 5.0 * v * v * v) : c;
			soft = vec2(COLOR.b * 2.0, kind == FLAT ? 0.0 : 0.11);
		} else if (kind == GLOW) {
			// A tint (crests, runes) gives a grey glow ramp its hue.
			float pulse = 1.0 + 0.07 * sin(TIME * 3.4 + world.y * 5.2 + world.x * 1.7);
			vec3 c = ramp(row, COLOR.g + grain);
			float v = peak(c);
			bool grey = min(tint.r, min(tint.g, tint.b)) > 0.97 * peak(tint.rgb);
			dab = emit(grey ? c : tint.rgb * v, (0.35 + 3.4 * v * v) * pulse);
		} else {
			vec3 n = normalize(transpose(mat3(VIEW_MATRIX)) * normal);
			vec2 edge = (world.xz - u_island.xy) * u_island.zw;
			float dark = smoothstep(0.85, 1.4, length(edge)) * 0.4 + (1.0 - smoothstep(-1.1, 0.0, world.y)) * 0.45;
			float t = COLOR.g * u_night * (1.0 - dark);
			if (kind == METAL) {
				vec3 h = normalize(SUN + INV_VIEW_MATRIX[2].xyz);
				t += pow(max(dot(n, h), 0.0), 24.0) * 0.4;
			}
			float lamp = COLOR.b * (0.9 + 0.1 * sin(TIME * 9.0 + world.x * 4.0 + world.z * 3.0));
			vec3 hue = u_lamp * lamp;
			float gain = lamp * 0.8;
			for (int i = 0; i < u_light_count; i++) {
				vec3 d = u_light_pos[i].xyz - world;
				float r = length(d) * u_light_pos[i].w;
				if (r < 1.0) {
					float k = (1.0 - r) * (1.0 - r) * (0.35 + 0.65 * max(0.0, dot(n, d / max(length(d), 1e-4)))) * u_light_col[i].a;
					gain += k;
					hue += u_light_col[i].rgb * k;
				}
			}
			t += gain * 0.55;
			hue /= max(peak(hue), 1e-4);
			vec3 status = kind == METAL ? mix(vec3(1.0), tint.rgb, 0.3) : tint.rgb;
			dab = ramp(row, clamp(t, 0.0, 0.999) + grain) * status * mix(vec3(1.0), hue * 1.45, clamp(gain * 0.8, 0.0, 0.7));
		}
	}
}

void fragment() {
	float d2 = dot(kernel, kernel);
	if (d2 > EDGE) discard;
	// A thinned particle dissolves grain by grain from its rim inward.
	if (soft.x > 0.0 && ign(FRAGCOORD.xy) >= soft.x * clamp(2.0 - d2 * 0.66, 0.0, 1.0)) discard;
	ALBEDO = dab * (1.0 - soft.y * d2);
}
