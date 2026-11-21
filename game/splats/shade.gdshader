shader_type spatial;
render_mode unshaded, blend_mul, cull_disabled, skip_vertex_transform, depth_draw_never, depth_test_disabled, shadows_disabled;
#include "res://splats/project.gdshaderinc"

// Cast shadow: multiplies what lies under it toward COLOR.rgb.
uniform sampler2D u_front : filter_nearest, repeat_disable;
varying vec2 kernel;
varying vec4 shade;

void vertex() {
	kernel = VERTEX.xy * 4.9;
	float pixels;
	VERTEX = project_splat(MODELVIEW_MATRIX, PROJECTION_MATRIX, VIEWPORT_SIZE, kernel, 0.0, pixels);
	shade = COLOR;
}

void fragment() {
	float d2 = dot(kernel, kernel);
	// It lies on the ground: whatever stands nearer than it covers it.
	if (d2 > 6.0 || -VERTEX.z > unpack_depth(texelFetch(u_front, ivec2(FRAGCOORD.xy), 0).rg) + 0.06) discard;
	ALBEDO = mix(vec3(1.0), shade.rgb, shade.a * exp(-0.55 * d2) * (1.0 - smoothstep(4.2, 6.0, d2)));
}
