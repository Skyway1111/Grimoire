shader_type spatial;
render_mode unshaded, cull_disabled, skip_vertex_transform, shadows_disabled;
#include "res://splats/project.gdshaderinc"

// Splat COLOR = (ramp row, baked light 0..1, baked lantern light, kind). Night, lamps and spells walk each
// splat along its own material ramp; the fragment picks the ramp stop with an ordered dither on the art grid.
// Effect particles are unlit: COLOR.b is coverage (0.5 = solid, less stipples, more hardens the rim). FX glows and cools
// along its ramp from core to rim, SMOKE only cools, FLAT is one stop.
uniform sampler2D palette : source_color, filter_nearest;
uniform vec4 u_light_pos[16]; // xyz = world pos, w = 1 / radius
uniform vec4 u_light_col[16]; // rgb = linear color, a = intensity
uniform int u_light_count = 0;
uniform float u_night = 0.66;
uniform vec4 u_island = vec4(11.0, 6.5, 0.09, 0.15); // xz center, 1 / radii: darkness gathers outside
uniform float u_dither = 0.5;
uniform vec3 u_lamp = vec3(1.0, 0.52, 0.18);

instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform vec3 gait = vec3(0.0);
// Art pixels of outline: the model drawn again, swollen and set back, in flat tint, so only its rim shows.
instance uniform float halo = 0.0;

const float FOLIAGE = 1.0, METAL = 2.0, GLOW = 3.0, FX = 4.0, SMOKE = 5.0, FLAT = 6.0, HALO = 7.0;
const vec3 SUN = vec3(-0.48, 0.77, 0.42);
const float BAYER[16] = float[16](0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0);

varying vec2 kernel;
varying flat vec3 lit;    // ramp row, light, kind
varying flat vec3 shift;  // color multiplier: light hue, status tint, glow
varying flat float cover;

void vertex() {
	kernel = VERTEX.xy * 3.6;
	vec3 normal;
	float extent;
	vec3 vpos = project_splat(MODELVIEW_MATRIX, kernel, halo * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y), normal, extent);
	vpos.z -= 0.14 * sign(halo);
	vec4 clip = PROJECTION_MATRIX * vec4(MODELVIEW_MATRIX[3].xyz, 1.0);
	if (extent < 0.0025 || any(greaterThan(abs(clip.xy / max(abs(clip.w), 1e-5)), vec2(1.16)))) {
		VERTEX = vec3(0.0, 0.0, 100.0);
		lit = vec3(0.0);
		shift = vec3(0.0);
	} else {
		vec3 world = MODEL_MATRIX[3].xyz;
		float kind = COLOR.a;
		if (dot(gait, gait) > 1e-6)
			vpos += mat3(VIEW_MATRIX) * vec3(gait.x * INSTANCE_CUSTOM.x,
				max(0.0, gait.y * INSTANCE_CUSTOM.y) + gait.y * INSTANCE_CUSTOM.z, gait.z * INSTANCE_CUSTOM.x);
		if (kind == FOLIAGE) {
			float gust = sin(world.x * 1.55 + world.z * 0.95 + TIME * 1.35) + 0.38 * sin(world.y * 3.8 - TIME * 2.1 + world.x);
			vpos += mat3(VIEW_MATRIX) * vec3(0.032, 0.013, 0.022) * gust;
		}
		VERTEX = vpos;

		cover = COLOR.b * 2.0;
		if (halo > 0.0) {
			lit = vec3(0.0, 0.0, HALO);
			shift = tint.rgb;
		} else if (kind >= FX) {
			lit = vec3(COLOR.r, COLOR.g, kind);
			shift = vec3(1.0);
		} else if (kind == GLOW) {
			float pulse = 1.0 + 0.07 * sin(TIME * 3.4 + world.y * 5.2 + world.x * 1.7);
			lit = vec3(COLOR.r, COLOR.g, kind);
			shift = tint.rgb * pulse;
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
			for (int i = 0; i < 16; i++) {
				if (i >= u_light_count) break;
				vec3 d = u_light_pos[i].xyz - world;
				float r = length(d) * u_light_pos[i].w;
				if (r < 1.0) {
					float k = (1.0 - r) * (1.0 - r) * (0.35 + 0.65 * max(0.0, dot(n, d / max(length(d), 1e-4)))) * u_light_col[i].a;
					gain += k;
					hue += u_light_col[i].rgb * k;
				}
			}
			t += gain * 0.55;
			hue /= max(max(hue.r, max(hue.g, hue.b)), 1e-4);
			vec3 status = kind == METAL ? mix(vec3(1.0), tint.rgb, 0.3) : tint.rgb;
			lit = vec3(COLOR.r, clamp(t, 0.0, 0.999), kind);
			shift = status * mix(vec3(1.0), hue * 1.45, clamp(gain * 0.8, 0.0, 0.7));
		}
	}
}

void fragment() {
	float d2 = dot(kernel, kernel);
	if (lit.z == HALO) {
		if (d2 > 3.0) discard;
		ALBEDO = shift;
	} else {
	ivec2 q = ivec2(FRAGCOORD.xy) & ivec2(3);
	float bayer = (BAYER[q.y * 4 + q.x] + 0.5) / 16.0;
	if (d2 > 2.75 + 0.25 * (float(q.x & 1) + 2.0 * float(q.y & 1))) discard;
	int row = int(lit.x + 0.5);
	int len = int(texelFetch(palette, ivec2(0, row), 0).a * 255.0 / 16.0 + 0.5);
	float fall = 0.03;
	if (lit.z >= FX) {
		if (bayer >= cover * clamp(2.0 - d2 * 0.66, 0.0, 1.0)) discard;
		fall = lit.z == FLAT ? 0.0 : 0.085;
	}
	float t = lit.y - fall * d2;
	int stop = clamp(int(floor(t * float(len) + (bayer - 0.5) * u_dither)), 0, len - 1);
	vec3 color = texelFetch(palette, ivec2(stop, row), 0).rgb;
	if (lit.z == FX) {
		float v = max(color.r, max(color.g, color.b));
		color *= 0.92 + 0.75 * v * v;
	} else if (lit.z == GLOW) {
		// A tint (crests, runes) gives a grey glow ramp its hue; the top stop burns toward white.
		float v = max(color.r, max(color.g, color.b));
		vec3 deep = pow(max(shift, vec3(0.001)), vec3(1.4));
		vec3 crest = mix(deep, shift, smoothstep(0.25, 0.8, v)) * (0.3 + 1.25 * v) + mix(shift, vec3(1.0), 0.5) * smoothstep(0.82, 1.0, v) * 0.5;
		color = min(shift.r, min(shift.g, shift.b)) > 0.97 * max(shift.r, max(shift.g, shift.b)) ? color * (0.85 + 0.35 * v) : crest;
	} else if (lit.z < FX) color *= shift;
	ALBEDO = color;
	}
}
