shader_type spatial;
render_mode unshaded, blend_mul, cull_disabled, skip_vertex_transform, depth_draw_never, shadows_disabled;
#include "res://splats/project.gdshaderinc"

// Cast shadow: multiplies what lies under it toward COLOR.rgb in dithered quarter steps.
varying vec2 kernel;
varying vec4 shade;

void vertex() {
	kernel = VERTEX.xy * 4.9;
	vec3 normal;
	float extent;
	VERTEX = project_splat(MODELVIEW_MATRIX, kernel, 0.0, normal, extent);
	shade = COLOR;
}

void fragment() {
	float d2 = dot(kernel, kernel);
	if (d2 > 6.0) discard;
	ivec2 q = ivec2(FRAGCOORD.xy) & ivec2(3);
	float bayer = (float[16](0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0)[q.y * 4 + q.x] + 0.5) / 16.0;
	ALBEDO = mix(vec3(1.0), shade.rgb, floor(shade.a * exp(-0.55 * d2) * 4.0 + bayer) / 4.0);
}
