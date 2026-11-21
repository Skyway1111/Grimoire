shader_type spatial;
render_mode unshaded, cull_disabled, depth_test_disabled, depth_draw_never, fog_disabled;
#include "res://splats/project.gdshaderinc"

// Resolve: the picture, and everything between the splats and the eye.
// The paint view holds each pixel's sum of weighted colors and of weights. Their quotient is the surface: a smooth
// blend of the Gaussians that overlap there. Where no surface stands, what weight there is fades a splat's edge out.
// Contours from the front view's depths and normals: thin indigo ink where a form ends against something farther and
// in concave creases, a cool lip on convex edges and upper rims, contact shadow where forms meet. Then the air: mist
// lying on the water, haze that every light and the moon's shafts scatter in, heat that bends what is seen through
// it, a lens that softens what lies far before or behind the focus, and a vignette into the void. Widths are in
// 1080p pixels.
uniform sampler2D u_front : filter_nearest, repeat_disable;
uniform sampler2D u_paint : filter_nearest, repeat_disable;
uniform vec3 ink = vec3(0.010, 0.009, 0.030);
uniform vec3 moon = vec3(0.50, 0.68, 1.0);
uniform int debug = 0; // 1 shows the surface normals, 2 the air alone
uniform int u_look = 1;

uniform vec4 u_light_pos[16]; // xyz = world pos, w = 1 / radius
uniform vec4 u_light_col[16]; // rgb = linear color, a = intensity
uniform int u_light_count = 0;
uniform vec4 u_heat[8];       // xyz = world pos, w = radius; negative radius swirls instead of rising
uniform float u_heat_gain[8];
uniform int u_heat_count = 0;
uniform mat4 u_shadow;
uniform sampler2D u_shadow_land : filter_nearest, repeat_disable;
uniform vec3 u_moon_dir = vec3(-0.6, 0.64, -0.48);
uniform float u_water = -0.47;
uniform vec4 u_island = vec4(11.0, 6.5, 0.09, 0.15);
uniform float u_mist = 1.0;
uniform vec2 u_focus = vec2(60.0, 16.0); // distance to the focus, span of the view there

const float MIST_DEEP = 0.34; // height over the water at which the mist has thinned to 1/e
const float FAR = 160.0;     // the camera's far plane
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

// The painted color of a pixel.
vec3 painted(ivec2 pixel) {
	vec4 sum = texelFetch(u_paint, pixel, 0);
	return sum.rgb / max(sum.a, 1e-4) * (texelFetch(u_front, pixel, 0).rg == vec2(0.0) ? min(sum.a / 0.3, 1.0) : 1.0);
}

void fragment() {
	ivec2 size = ivec2(VIEWPORT_SIZE);
	ivec2 p = ivec2(FRAGCOORD.xy);
	int w = max(1, int(VIEWPORT_SIZE.y / 1080.0 + 0.5));
	mat4 unproject = INV_VIEW_MATRIX * INV_PROJECTION_MATRIX;
	vec3 forward = -INV_VIEW_MATRIX[2].xyz;
	#define WORLD(pixel, z) (unproject * vec4((vec2(pixel) + 0.5) / VIEWPORT_SIZE * 2.0 - 1.0, z, 1.0))
	#define FRONT(pixel) texelFetch(u_front, clamp(pixel, ivec2(0), size - 1), 0)
	// Distance along the view axis to what stands at a pixel; the far plane where nothing does.
	#define DEPTH(pixel) (FRONT(pixel).rg == vec2(0.0) ? FAR : unpack_depth(FRONT(pixel).rg))

	// The eye's ray through this pixel.
	vec4 near = WORLD(p, 1.0), deeper = WORLD(p, 0.5);
	vec3 origin = near.xyz / near.w, ray = normalize(deeper.xyz / deeper.w - origin);
	float d = DEPTH(p), reach = (d - dot(origin - INV_VIEW_MATRIX[3].xyz, forward)) / dot(ray, forward);

	// Heat between the eye and the scene bends the view: look up a displaced pixel from here on.
	vec2 bend = vec2(0.0);
	for (int i = 0; i < u_heat_count; i++) {
		vec3 to = u_heat[i].xyz - origin;
		float along = dot(to, ray), radius = abs(u_heat[i].w), off = length(to - ray * along) / radius;
		if (off < 1.0 && reach > along - radius) {
			float k = (1.0 - off) * (1.0 - off) * u_heat_gain[i], phase = FRAGCOORD.y / float(w) * 0.21 + TIME * 7.0 + float(i) * 1.7;
			bend += u_heat[i].w > 0.0
				? k * vec2(sin(phase + 2.0 * sin(FRAGCOORD.x / float(w) * 0.13 - TIME * 2.3)), 0.5 * cos(phase * 1.3))
				: k * 1.8 * normalize(vec2(to.z, -to.x) * mat2(vec2(ray.z, -ray.x), vec2(-ray.x, -ray.z)) + 1e-4) * sin(off * 9.0 - TIME * 5.0);
		}
	}
	if (dot(bend, bend) > 0.0) {
		p = clamp(p + ivec2(bend * float(w) * 2.6), ivec2(0), size - 1);
		near = WORLD(p, 1.0);
		deeper = WORLD(p, 0.5);
		origin = near.xyz / near.w;
		ray = normalize(deeper.xyz / deeper.w - origin);
		d = DEPTH(p);
		reach = (d - dot(origin - INV_VIEW_MATRIX[3].xyz, forward)) / dot(ray, forward);
	}

	vec4 front = FRONT(p);
	vec3 col = painted(p);
	uint code = uint(front.b + 0.5);
	vec3 hit = origin + ray * reach;
	bool surface = front.rg != vec2(0.0);
	// Depth of field, barely there: the diorama's near and far edges fall a little out of focus.
	float blur = u_look == 3 ? 0.0 : smoothstep(0.3, 0.8, abs(d - u_focus.x) / u_focus.y) * 1.8 * float(w);
	if (u_look == 4) {
		// Kuwahara: of the four quarters around the pixel, keep the mean of the calmest. Paint laid in flat strokes.
		float calm = 1e9;
		for (int k = 0; k < 4; k++) {
			vec3 mean = vec3(0.0), square = vec3(0.0);
			for (int j = 0; j < 9; j++) {
				vec3 c = painted(clamp(p + ivec2(j % 3, j / 3) * ivec2(k % 2 == 0 ? -1 : 1, k < 2 ? -1 : 1) * w * 2, ivec2(0), size - 1));
				mean += c; square += c * c;
			}
			mean /= 9.0;
			float spread = dot(square / 9.0 - mean * mean, vec3(1.0));
			if (spread < calm) { calm = spread; col = mean; }
		}
	} else if (blur > 0.4) {
		for (int i = 0; i < 8; i++) {
			float a = float(i) * 0.7854 + ign(FRAGCOORD.xy) * 6.2832;
			col += painted(clamp(p + ivec2(vec2(cos(a), sin(a)) * blur * (i % 2 == 0 ? 1.0 : 0.55)), ivec2(0), size - 1));
		}
		col /= 9.0;
	}
	if (u_look == 5) w *= 2;
	if (surface && code < SOFT && blur < 1.5 * float(w)) {
		vec3 n = code_normal(code);
		vec2 nv = (mat3(VIEW_MATRIX) * n).xy;
		float lit = smoothstep(0.7, 1.4, max(col.r, max(col.g, col.b)));
		float gap = 0.0, lip = 0.0, crease = 0.0, shadow = 0.0;
		for (int i = 0; i < 4; i++) {
			ivec2 o = ivec2[4](ivec2(0, -1), ivec2(0, 1), ivec2(-1, 0), ivec2(1, 0))[i];
			ivec2 q = clamp(p + o * w, ivec2(0), size - 1);
			uint other = uint(FRONT(q).b + 0.5);
			float step_ = DEPTH(q) - d;
			if (step_ > 0.3) {
				// The form ends here: its top rim catches the moon, its other edges take ink.
				if (i == 0) lip = max(lip, 0.75);
				else gap = max(gap, smoothstep(0.3, 0.9, step_));
			} else if (other < SOFT && abs(step_) < 0.15) {
				// One surface turning: outward is an edge that catches light, inward a crease that holds shadow.
				vec2 turn = (mat3(VIEW_MATRIX) * code_normal(other)).xy - nv;
				float sharp = smoothstep(0.25, 0.6, 1.0 - dot(n, code_normal(other)));
				if (dot(turn, vec2(float(o.x), float(-o.y))) > 0.0) lip = max(lip, sharp * (0.35 + 0.65 * clamp(n.y, 0.0, 1.0)));
				else crease = max(crease, sharp);
			}
		}
		// Contact shadow: nearer things close by darken, most where they stand right against this pixel.
		for (int i = 0; i < 8; i++) {
			float a = float(i) * 0.7854 + ign(FRAGCOORD.xy) * 0.7854;
			float nearer = d - DEPTH(p + ivec2(vec2(cos(a), sin(a)) * float(w) * (i % 2 == 0 ? 3.0 : 8.0)));
			shadow += smoothstep(0.03, 0.22, nearer) * (1.0 - smoothstep(0.5, 1.1, nearer)) * (i % 2 == 0 ? 1.0 : 0.6);
		}
		col *= 1.0 - 0.075 * shadow * (1.0 - lit);
		if (u_look == 2 || u_look == 4) gap = crease = lip = 0.0;
		if (u_look == 5) {
			// Hatching where the form turns from the light.
			float dusk = 1.0 - smoothstep(0.02, 0.09, max(col.r, max(col.g, col.b)));
			col *= 1.0 - 0.6 * dusk * step(0.55, fract((FRAGCOORD.x + FRAGCOORD.y) / float(w * 3)));
			gap = max(gap, crease);
		}
		col = mix(col, ink + col * (u_look == 5 ? 0.0 : 0.3), max(gap, 0.55 * crease) * (1.0 - lit));
		if (gap < 0.05) col += (col * 0.35 + moon * 0.012) * lip * (1.0 - lit);
		if (debug == 1) col = n * 0.5 + 0.5;
	}

	// Air. Mist thickens toward the water as exp(-height / MIST_DEEP); a thin haze stands in it up to the treetops.
	vec3 air = vec3(0.0);
	float veil = 1.0;
	if (u_mist > 0.0) {
		float top = u_water + 3.2;
		// (A ray that skims the water runs on to the far plane: the air it counts ends 40 past where it enters.)
		float enter = origin.y > top ? (ray.y < -1e-4 ? clamp((top - origin.y) / ray.y, 0.0, reach) : reach) : 0.0;
		float exit_air = ray.y > 1e-4 ? clamp((top - origin.y) / ray.y, 0.0, reach) : reach;
		// The fog bank ends at the water even on rays that miss the finite water mesh.
		if (ray.y < -1e-4) exit_air = min(exit_air, max(0.0, (u_water - origin.y) / ray.y));
		float span = clamp(exit_air - enter, 0.0, 40.0);
		vec3 from = origin + ray * enter;
		vec3 end = from + ray * span;
		float ea = exp(-(from.y - u_water) / MIST_DEEP), eb = exp(-max(end.y - u_water, 0.0) / MIST_DEEP), fall = end.y - from.y;
		float column = abs(fall) > 1e-3 ? span * MIST_DEEP * (ea - eb) / fall : span * ea;
		// Drifting banks: thicker here, torn open there, read where the ray sinks into the mist.
		vec3 low = end + ray * min(0.0, (end.y - u_water - MIST_DEEP) / max(-ray.y, 0.05));
		float banks = noise(low.xz * 0.42 + vec2(TIME * 0.035, -TIME * 0.021)) * noise(low.xz * 1.1 - vec2(TIME * 0.05, TIME * 0.03));
		float offshore = smoothstep(0.75, 1.5, length((low.xz - u_island.xy) * u_island.zw));
		float thick = column * u_mist * (0.25 + 2.6 * banks + 1.2 * offshore);
		veil = exp(-thick * 0.42 - span * 0.002);

		// Moonlight in the haze, cut by the land's shadow: shafts.
		float shafts = 0.0, pace = span / float(SHAFT_STEPS), start = ign(FRAGCOORD.xy);
		for (int i = 0; i < SHAFT_STEPS; i++) {
			vec3 at = from + ray * ((float(i) + start) * pace);
			vec3 m = (u_shadow * vec4(at, 1.0)).xyz;
			bool open = any(greaterThan(abs(m.xy), vec2(0.5))) || m.z - 0.05 < textureLod(u_shadow_land, m.xy + 0.5, 0.0).r;
			shafts += float(open) * (0.035 + exp(-max(at.y - u_water, 0.0) / (MIST_DEEP * 2.2)));
		}
		float toward = 0.6 + 0.9 * pow(max(dot(ray, -u_moon_dir) * 0.5 + 0.5, 0.0), 3.0);
		air += moon * (shafts * pace * 0.011 * toward * u_mist);
		air += vec3(0.008, 0.019, 0.030) * (1.0 - exp(-thick * 0.42));

		// Every light glows in the air around it, as far as the scene behind lets the eye see into it. A crowd of
		// lights thickens the glow toward a ceiling rather than whiting the frame out.
		vec3 glows = vec3(0.0);
		for (int i = 0; i < u_light_count; i++) {
			vec3 to = u_light_pos[i].xyz - origin;
			float along = dot(to, ray), radius = 0.9 / u_light_pos[i].w, off2 = dot(to, to) - along * along;
			if (off2 < radius * radius) {
				float off = sqrt(max(off2, 0.0) + 0.006), window = 1.0 - off2 / (radius * radius);
				float glow = (atan((reach - along) / off) - atan(-along / off)) / off;
				float damp = 0.35 + exp(-max(u_light_pos[i].y - u_water, 0.0) / 0.9);
				glows += u_light_col[i].rgb * (u_light_col[i].a * glow * window * window * damp * 0.0085 * u_mist);
			}
		}
		air += glows / (1.0 + 2.2 * max(glows.r, max(glows.g, glows.b)));
	}
	col = col * veil + air;
	if (debug == 2) col = air;

	vec2 v = (FRAGCOORD.xy / VIEWPORT_SIZE) * 2.0 - 1.0;
	ALBEDO = col * (1.0 - 0.32 * dot(v * vec2(0.8, 0.9), v * vec2(0.8, 0.9)));
}
