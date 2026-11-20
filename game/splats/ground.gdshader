shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
varying vec4 patch;
varying vec2 world;

void vertex() {
	patch = INSTANCE_CUSTOM;
	world = MODEL_MATRIX[3].xz + VERTEX.xz;
}

float hash2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

void fragment() {
	vec2 p = floor(world * 44.0) / 44.0;
	vec2 uv = fract(world);
	int edges = int(patch.y);
	float shore = min(min((edges & 1) != 0 ? 1.0 : uv.x, (edges & 2) != 0 ? 1.0 : 1.0 - uv.x),
		min((edges & 4) != 0 ? 1.0 : uv.y, (edges & 8) != 0 ? 1.0 : 1.0 - uv.y));
	float wave = sin(p.x * 16.0 + sin(p.y * 12.0)) * 0.5 + sin(p.y * 23.0 + p.x * 10.0) * 0.5;
	float edge = shore - (0.11 + 0.055 * wave);
	if (edge < 0.0) discard;

	int kind = int(patch.x);
	float rim = 1.0 - smoothstep(0.0, 0.04, edge);
	float thread = smoothstep(0.76, 0.97, sin(p.y * 38.0 + p.x * 9.0 + wave * 3.4 - TIME * 1.8));
	float spark = step(0.92, hash2(p + floor(TIME * 2.5) * 0.01));

	vec3 base, glint;
	float alpha = 0.56;
	if (kind == 1) { // Wet: shimmering reflective dark-teal puddle
		base = vec3(0.010, 0.16, 0.21);
		glint = vec3(0.16, 0.6, 0.62);
		alpha = 0.52 + rim * 0.24;
	} else if (kind == 2) { // Ice: jagged crystalline frost-rime with bright cracks
		float crack = smoothstep(0.86, 0.98, abs(sin((p.x + p.y) * 26.0 + wave * 2.0)));
		base = vec3(0.06, 0.20, 0.34);
		glint = vec3(0.45, 0.75, 1.1);
		thread = max(thread * 0.5, crack);
		alpha = 0.62 + rim * 0.2;
	} else if (kind == 3) { // Ember: scorched obsidian crust with incandescent lava veins
		float vein = smoothstep(0.58, 0.94, sin(p.x * 20.0 - p.y * 18.0 + wave * 3.0) * 0.5 + 0.5);
		base = vec3(0.12, 0.016, 0.008);
		glint = vec3(2.2, 0.46, 0.04);
		thread = max(vein * (0.65 + 0.35 * sin(TIME * 4.0 + p.x * 7.0)), spark);
		alpha = 0.70 + rim * 0.16;
	} else { // Mire: bubbling bioluminescent poison rot
		float bubble = smoothstep(0.82, 0.98, sin(p.x * 28.0 + TIME * 1.4) * cos(p.y * 28.0 - TIME * 1.1));
		base = vec3(0.036, 0.088, 0.018);
		glint = vec3(0.36, 0.7, 0.1);
		thread = max(thread * 0.45, bubble);
		alpha = 0.68 + rim * 0.20;
	}

	ALBEDO = mix(base, glint, max(rim * 0.68, thread * (0.45 + 0.35 * wave)));
	ALPHA = alpha * patch.z;
}
