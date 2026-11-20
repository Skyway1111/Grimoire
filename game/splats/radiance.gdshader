shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, skip_vertex_transform, depth_draw_never, shadows_disabled;
#include "res://splats/project.gdshaderinc"

varying vec2 kernel;
varying vec4 light;

void vertex() {
	// The proxy triangle has inradius 0.5, so the kernel covers radius 2.45 of the Gaussian.
	kernel = VERTEX.xy * 4.9;
	vec3 normal;
	float extent;
	VERTEX = project_splat(MODELVIEW_MATRIX, kernel, 0.0, normal, extent);
	light = COLOR;
}

void fragment() {
	float d2 = dot(kernel, kernel);
	if (d2 > 6.0) discard;
	float core = exp(-1.15 * d2);
	float halo = exp(-0.36 * d2);
	float fade = 1.0 - smoothstep(4.2, 6.0, d2);
	// Incandescent plasma core on intense bolts/flames; soft floor halos stay rich colored without milky washout
	float hot_core = smoothstep(0.28, 0.72, light.a);
	ALBEDO = light.rgb * (0.65 * halo + 2.4 * core) + vec3(0.45) * (core * core * hot_core);
	// Pixel-art light: alpha steps in sixteenths with an ordered dither on the art grid, so faint glow stipples.
	ivec2 q = ivec2(FRAGCOORD.xy) & ivec2(3);
	float bayer = (float[16](0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0)[q.y * 4 + q.x] + 0.5) / 16.0;
	ALPHA = floor(light.a * (0.28 * halo + 0.72 * core) * fade * 16.0 + bayer) / 16.0;
}
