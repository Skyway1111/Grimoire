shader_type spatial;
render_mode unshaded, cull_disabled, depth_test_disabled, depth_draw_never, fog_disabled;
#include "res://splats/project.gdshaderinc"

// Resolve. Contours come from depth and from the surface normals the splats stowed in the color buffer: thin indigo
// ink where a form ends against something farther and in concave creases, a cool moonlit lip on convex edges and
// upper rims, contact shadow where forms meet, and a vignette into the void. Widths are in 1080p pixels.
uniform sampler2D screen_tex : hint_screen_texture, filter_nearest;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform vec3 ink = vec3(0.010, 0.009, 0.030);
uniform vec3 moon = vec3(0.50, 0.68, 1.0);
uniform int debug = 0; // 1 shows the stowed normals

void vertex() {
	POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

float depth_at(ivec2 p, ivec2 size, mat4 inv_proj) {
	vec2 uv = (vec2(p) + 0.5) / vec2(size);
	vec4 v = inv_proj * vec4(uv * 2.0 - 1.0, texelFetch(depth_tex, p, 0).r, 1.0);
	return -v.z / v.w;
}

void fragment() {
	ivec2 size = ivec2(VIEWPORT_SIZE);
	ivec2 p = ivec2(FRAGCOORD.xy);
	int w = max(1, int(VIEWPORT_SIZE.y / 1080.0 + 0.5));
	vec3 col;
	uint code = unstow(texelFetch(screen_tex, p, 0).rgb, col);
	float d = depth_at(p, size, INV_PROJECTION_MATRIX);
	if (d < 80.0 && code < SOFT) {
		vec3 n = code_normal(code);
		vec2 nv = (mat3(VIEW_MATRIX) * n).xy;
		float lit = smoothstep(0.7, 1.4, max(col.r, max(col.g, col.b)));
		float gap = 0.0, lip = 0.0, crease = 0.0;
		for (int i = 0; i < 4; i++) {
			ivec2 o = ivec2[4](ivec2(0, -1), ivec2(0, 1), ivec2(-1, 0), ivec2(1, 0))[i];
			ivec2 q = clamp(p + o * w, ivec2(0), size - 1);
			vec3 unused;
			uint other = unstow(texelFetch(screen_tex, q, 0).rgb, unused);
			float step_ = depth_at(q, size, INV_PROJECTION_MATRIX) - d;
			if (step_ > 0.3) {
				// The form ends here: its top rim catches the moon, its other edges take ink.
				if (i == 0) lip = max(lip, 0.75);
				else gap = max(gap, smoothstep(0.3, 0.9, step_));
			} else if (other < SOFT && abs(step_) < 0.15) {
				// One surface turning: outward is an edge that catches light, inward a crease that holds shadow.
				vec2 turn = (mat3(VIEW_MATRIX) * code_normal(other)).xy - nv;
				float bend = dot(turn, vec2(float(o.x), float(-o.y)));
				float sharp = smoothstep(0.25, 0.6, 1.0 - dot(n, code_normal(other)));
				if (bend > 0.0) lip = max(lip, sharp * (0.35 + 0.65 * clamp(n.y, 0.0, 1.0)));
				else crease = max(crease, sharp);
			}
		}
		float shadow = 0.0;
		for (int i = 0; i < 4; i++) {
			ivec2 o = ivec2[4](ivec2(2, 1), ivec2(-1, 2), ivec2(-2, -1), ivec2(1, -2))[i] * w;
			float dd = d - depth_at(clamp(p + o, ivec2(0), size - 1), size, INV_PROJECTION_MATRIX);
			shadow += smoothstep(0.05, 0.3, dd) * (1.0 - smoothstep(0.6, 1.2, dd));
		}
		col *= 1.0 - 0.09 * shadow * (1.0 - lit);
		col = mix(col, ink + col * 0.3, max(gap, 0.55 * crease) * (1.0 - lit));
		if (gap < 0.05) col += (col * 0.35 + moon * 0.012) * lip * (1.0 - lit);
		if (debug == 1) col = n * 0.5 + 0.5;
	}
	vec2 v = (FRAGCOORD.xy / VIEWPORT_SIZE) * 2.0 - 1.0;
	ALBEDO = col * (1.0 - 0.32 * dot(v * vec2(0.8, 0.9), v * vec2(0.8, 0.9)));
}
