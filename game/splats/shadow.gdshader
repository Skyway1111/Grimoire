shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled;

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	ALBEDO = vec3(0.008, 0.016, 0.021);
	ALPHA = exp(-dot(p, p) * 3.8) * (1.0 - smoothstep(0.50, 1.0, length(p))) * 0.59;
}
