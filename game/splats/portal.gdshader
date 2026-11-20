shader_type spatial;
render_mode unshaded, cull_disabled;
instance uniform vec4 rune : source_color = vec4(0.37, 0.89, 0.94, 1);
varying vec2 p;

void vertex() {
	p = VERTEX.xy * 2.0;
}

void fragment() {
	float r = length(p);
	if (r > 1.0) discard;
	float a = atan(p.y, p.x);
	// Swirling Silicon-Jungle inspired arcane portal vortex with pitch-black abyssal core
	float twist = a * 20.0 + 3.2 * sin(a * 4.0 - TIME * 0.85) + 11.0 * log(max(0.16, r)) + TIME * 2.1;
	float ridge = pow(0.5 + 0.5 * sin(twist), 7.0);
	float counter = pow(0.5 + 0.5 * sin(-a * 12.0 + r * 18.0 - TIME * 1.5), 10.0);
	float iris = smoothstep(0.20, 0.48, r) * (1.0 - smoothstep(0.84, 1.0, r));
	float outer_ring = exp(-95.0 * abs(r - 0.89));
	float inner_ring = exp(-55.0 * abs(r - 0.31));
	float ticks = smoothstep(0.25, 0.78, cos(a * 36.0 - TIME * 1.2)) * exp(-75.0 * abs(r - 0.72));
	float stars = pow(max(0.0, sin(a * 11.0 + TIME * 0.5) * cos(r * 48.0 + a * 3.0)), 16.0);
	float core_void = smoothstep(0.18, 0.32, r);
	vec3 glow_col = rune.rgb * (iris * (0.14 + 1.85 * ridge + 0.85 * counter + 1.1 * stars) + 2.3 * outer_ring + 1.1 * inner_ring + 1.3 * ticks);
	ALBEDO = vec3(0.004, 0.007, 0.018) + glow_col * core_void + rune.rgb * (0.45 * outer_ring);
}
