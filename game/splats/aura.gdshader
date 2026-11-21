shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, skip_vertex_transform, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
#include "res://splats/project.gdshaderinc"

// Every other splat of a sculpture again, each blurred by REACH into light of one hue: together, its silhouette blurred.
// Seen only where the scene lies well behind the splat, so it rings the sculpture without veiling it and fades where it
// meets the ground. Premultiplied blending saturates overlaps toward the hue instead of letting them add without end.
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
// Linear hue, strength. Indexed past gaussian.gdshader's four instance uniforms, whose slots on the model it shares.
instance uniform vec4 aura : instance_index(4) = vec4(0.0);
const float REACH = 0.1;
const uint SHADOW_VIEW = 262144u;

varying vec2 kernel;
varying flat float weight;
varying flat float center_z;

void vertex() {
	kernel = VERTEX.xy * 3.0;
	center_z = -MODELVIEW_MATRIX[3].z;
	mat3 rows = transpose(mat3(MODELVIEW_MATRIX));
	float xx = dot(rows[0], rows[0]), yy = dot(rows[1], rows[1]), xy = dot(rows[0], rows[1]), s = REACH * REACH;
	// A splat's share is its own area over its blurred one, so the sum is the same at every level of detail. Scaled for the
	// splats skipped and the kernel's lesser volume, a surface's two layers sum to about aura.a at the silhouette.
	weight = (INSTANCE_ID & 1) == 0 ? 5.3 * aura.a * sqrt(max(xx * yy - xy * xy, 0.0) / ((xx + s) * (yy + s) - xy * xy)) : 0.0;
	float px = 0.5 * abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y / (PROJECTION_MATRIX[3][3] == 0.0 ? max(center_z, 1e-3) : 1.0);
	float pixels, narrow;
	VERTEX = weight <= 0.0 || (CAMERA_VISIBLE_LAYERS & SHADOW_VIEW) != 0u ? vec3(0.0, 0.0, 100.0)
		: project_splat(MODELVIEW_MATRIX, PROJECTION_MATRIX, VIEWPORT_SIZE, kernel, REACH * px, pixels, narrow);
}

void fragment() {
	float fall = 1.0 - dot(kernel, kernel) / 2.25;
	if (fall <= 0.0) discard;
	vec4 scene = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texelFetch(depth_tex, ivec2(FRAGCOORD.xy), 0).r, 1.0);
	float w = weight * fall * fall * smoothstep(0.2, 0.6, -scene.z / scene.w - center_z);
	if (w < 1e-3) discard;
	ALBEDO = aura.rgb * w;
	ALPHA = 0.8 * w;
}
