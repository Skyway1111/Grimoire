shader_type spatial;
render_mode unshaded, blend_mul, cull_disabled, skip_vertex_transform, depth_draw_never, shadows_disabled;
#include "res://splats/project.gdshaderinc"

// Cast shadow: multiplies what lies under it toward COLOR.rgb.
varying vec2 kernel;
varying vec4 shade;

void vertex() {
	kernel = VERTEX.xy * 4.9;
	vec3 normal;
	float pixels;
	VERTEX = project_splat(MODELVIEW_MATRIX, PROJECTION_MATRIX, VIEWPORT_SIZE, kernel, 0.0, normal, pixels);
	shade = COLOR;
}

void fragment() {
	float d2 = dot(kernel, kernel);
	if (d2 > 6.0) discard;
	ALBEDO = mix(vec3(1.0), shade.rgb, shade.a * exp(-0.55 * d2) * (1.0 - smoothstep(4.2, 6.0, d2)));
}
