shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, skip_vertex_transform, depth_draw_never, depth_test_disabled, shadows_disabled;
#include "res://splats/project.gdshaderinc"

// Additive light: COLOR.rgb is the hue, COLOR.a the strength. A soft halo of pure hue around a core that burns hotter than white.
// The glow is air, not a surface: each pixel shows as much of it as lies between the eye and the scene there, so it
// wraps what stands inside it instead of cutting across it.
uniform sampler2D u_front : filter_nearest, repeat_disable;
varying vec2 kernel;
varying vec4 light;
varying flat vec2 span; // the glow's center and extent along the view axis

void vertex() {
	// The proxy triangle has inradius 0.5, so the kernel covers radius 2.45 of the Gaussian.
	kernel = VERTEX.xy * 4.9;
	float pixels;
	VERTEX = project_splat(MODELVIEW_MATRIX, PROJECTION_MATRIX, VIEWPORT_SIZE, kernel, 0.0, pixels);
	span = vec2(-MODELVIEW_MATRIX[3].z, length(transpose(mat3(MODELVIEW_MATRIX))[2]));
	light = COLOR;
}

void fragment() {
	float d2 = dot(kernel, kernel);
	if (d2 > 6.0) discard;
	// (The water's mirror has no front view of its own: there the glow shows whole.)
	float scene = (CAMERA_VISIBLE_LAYERS & MIRROR_VIEW) != 0u ? 0.0 : unpack_depth(texelFetch(u_front, ivec2(FRAGCOORD.xy), 0).rg);
	float before = scene > 0.0 ? smoothstep(-1.7, 1.7, (scene - span.x) / max(span.y, 1e-4)) : 1.0;
	float core = exp(-1.15 * d2), halo = exp(-0.36 * d2);
	ALBEDO = light.rgb * (0.6 * halo + 2.6 * core * (1.0 + 2.5 * smoothstep(0.28, 0.72, light.a) * core));
	ALPHA = light.a * (0.28 * halo + 0.72 * core) * (1.0 - smoothstep(4.2, 6.0, d2)) * before;
}
