shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, skip_vertex_transform, depth_draw_never, shadows_disabled;
#include "res://splats/project.gdshaderinc"

// Additive light: COLOR.rgb is the hue, COLOR.a the strength. A soft halo of pure hue around a core that burns hotter than white.
varying vec2 kernel;
varying vec4 light;

void vertex() {
	// The proxy triangle has inradius 0.5, so the kernel covers radius 2.45 of the Gaussian.
	kernel = VERTEX.xy * 4.9;
	vec3 normal;
	float pixels;
	VERTEX = project_splat(MODELVIEW_MATRIX, PROJECTION_MATRIX, VIEWPORT_SIZE, kernel, 0.0, normal, pixels);
	light = COLOR;
}

void fragment() {
	float d2 = dot(kernel, kernel);
	if (d2 > 6.0) discard;
	float core = exp(-1.15 * d2), halo = exp(-0.36 * d2);
	ALBEDO = light.rgb * (0.6 * halo + 2.6 * core * (1.0 + 2.5 * smoothstep(0.28, 0.72, light.a) * core));
	ALPHA = light.a * (0.28 * halo + 0.72 * core) * (1.0 - smoothstep(4.2, 6.0, d2));
}
