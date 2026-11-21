shader_type spatial;
render_mode unshaded, cull_disabled, depth_test_disabled, depth_draw_never, fog_disabled;

// Resolve: thin indigo ink where a nearer form meets something farther, a moonlit lip on top edges,
// contact shadow in creases, and a vignette into the void. Widths are in 1080p pixels.
uniform sampler2D screen_tex : hint_screen_texture, filter_nearest;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform vec3 ink = vec3(0.012, 0.010, 0.030);
uniform vec3 moon = vec3(0.55, 0.70, 0.95);

void vertex() {
	POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

float depth_at(ivec2 p, ivec2 size, mat4 inv_proj) {
	p = clamp(p, ivec2(0), size - 1);
	vec2 uv = (vec2(p) + 0.5) / vec2(size);
	vec4 v = inv_proj * vec4(uv * 2.0 - 1.0, texelFetch(depth_tex, p, 0).r, 1.0);
	return -v.z / v.w;
}

void fragment() {
	ivec2 size = ivec2(VIEWPORT_SIZE);
	ivec2 p = ivec2(FRAGCOORD.xy);
	int w = max(1, int(VIEWPORT_SIZE.y / 1080.0 + 0.5));
	vec3 col = texelFetch(screen_tex, p, 0).rgb;
	float d = depth_at(p, size, INV_PROJECTION_MATRIX);
	if (d < 80.0) {
		float up = depth_at(p + ivec2(0, -w), size, INV_PROJECTION_MATRIX);
		float down = depth_at(p + ivec2(0, w), size, INV_PROJECTION_MATRIX);
		float left = depth_at(p + ivec2(-w, 0), size, INV_PROJECTION_MATRIX);
		float right = depth_at(p + ivec2(w, 0), size, INV_PROJECTION_MATRIX);
		float lit = smoothstep(0.7, 1.4, max(col.r, max(col.g, col.b)));
		float gap = max(max(down, left), right) - d;
		if (up - d > 0.3 && gap < 0.3) col = mix(col, col * 1.3 + moon * 0.02, 1.0 - lit);
		else if (gap > 0.3) col = mix(col, ink + col * 0.3, smoothstep(0.3, 0.9, gap) * (1.0 - lit));
		float crease = 0.0;
		for (int i = 0; i < 4; i++) {
			ivec2 o = ivec2[4](ivec2(2, 1), ivec2(-1, 2), ivec2(-2, -1), ivec2(1, -2))[i] * w;
			float dd = d - depth_at(p + o, size, INV_PROJECTION_MATRIX);
			crease += smoothstep(0.05, 0.3, dd) * (1.0 - smoothstep(0.6, 1.2, dd));
		}
		col *= 1.0 - 0.09 * crease * (1.0 - lit);
	}
	vec2 v = (FRAGCOORD.xy / VIEWPORT_SIZE) * 2.0 - 1.0;
	ALBEDO = col * (1.0 - 0.32 * dot(v * vec2(0.8, 0.9), v * vec2(0.8, 0.9)));
}
