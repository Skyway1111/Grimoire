shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform vec4 deep : source_color = vec4(0.014, 0.025, 0.058, 1.0);
uniform vec4 shoal : source_color = vec4(0.036, 0.145, 0.185, 1.0);
uniform vec4 sheen : source_color = vec4(0.24, 0.56, 0.62, 1.0);
uniform sampler2D land : source_color, filter_linear, repeat_disable;
uniform vec4 land_bounds;
uniform vec2 focal = vec2(11.0, 7.0);
uniform vec4 island = vec4(11.0, 6.5, 0.09, 0.15); // xz center, 1 / radii: the marsh sinks into the void beyond

// Dynamic spell & portal lights shimmer across the dark marsh ripples!
uniform vec4 u_light_pos[16];
uniform vec4 u_light_col[16];
uniform int u_light_count = 0;

varying vec2 p;
varying float wy;

float hash(vec2 at) {
	return fract(sin(dot(at, vec2(52.839, 161.39))) * 41817.419);
}

float noise(vec2 at) {
	vec2 i = floor(at);
	vec2 f = fract(at);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x),
		mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
}

void vertex() {
	vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	p = wp.xz;
	wy = wp.y;
}

void fragment() {
	vec2 pixel = floor(p * 64.0) / 64.0;
	float time = TIME * 0.30;
	float pool = exp(-dot((p - focal) * vec2(0.085, 0.145), (p - focal) * vec2(0.085, 0.145)));
	float n = noise(p * vec2(0.55, 0.8) + time * 0.28);
	float mist = noise(p * 0.36 + vec2(-time * 0.35, time * 0.22)) * noise(p * 0.19);
	float bend = noise(pixel * vec2(1.4, 1.1) + time * 0.24);
	float bend2 = noise(pixel * vec2(2.6, 1.9) - vec2(time * 0.18, -time * 0.22));
	float ripple = sin(pixel.y * 16.0 + pixel.x * 4.5 + bend * 9.5 + bend2 * 4.0 - time * 3.1) * 0.65
		+ sin(pixel.x * 11.0 - pixel.y * 8.0 + bend2 * 7.0 + time * 2.2) * 0.35;
	float crest = smoothstep(0.72, 0.98, ripple) * smoothstep(0.32, 0.78, bend) * (0.14 + 0.86 * pool);

	// Quantized pixel-art depth bands (Animal Well / Sunken Causeway look)
	float bands = clamp(0.08 + 0.44 * pool + 0.34 * n + 0.22 * mist, 0.0, 1.0);
	vec3 color = mix(deep.rgb, shoal.rgb, floor(bands * 12.0) / 12.0);

	// Shoreline foam ring where island masonry & cliffs meet the water
	vec2 shore_uv = (p - land_bounds.xy) / land_bounds.zw;
	if (all(greaterThanEqual(shore_uv, vec2(0.0))) && all(lessThanEqual(shore_uv, vec2(1.0)))) {
		vec2 px_off = vec2(0.28) / land_bounds.zw;
		float h0 = texture(land, shore_uv).a;
		float h1 = max(max(texture(land, shore_uv + vec2(px_off.x, 0.0)).a, texture(land, shore_uv - vec2(px_off.x, 0.0)).a),
			max(texture(land, shore_uv + vec2(0.0, px_off.y)).a, texture(land, shore_uv - vec2(0.0, px_off.y)).a));
		float foam = smoothstep(0.06, 0.26, h1) * (1.0 - smoothstep(0.04, 0.15, h0));
		float foam_wave = smoothstep(0.35, 0.85, sin(bend * 9.0 + time * 4.5));
		color = mix(color, sheen.rgb * 1.05, foam * (0.24 + 0.28 * foam_wave));
	}

	// Planar raymarched reflection of the sanctuary towers, arches, trees & statue
	vec3 eye = INV_VIEW_MATRIX[2].xyz;
	vec2 dir = -eye.xz / max(0.14, eye.y);
	vec2 start = p + vec2(bend - 0.5, ripple) * vec2(0.14, 0.055);
	for (int i = 1; i <= 10; i++) {
		float height = float(i) * 0.44;
		vec2 uv = (start + dir * height - land_bounds.xy) / land_bounds.zw;
		if (any(lessThan(uv, vec2(0.0))) || any(greaterThan(uv, vec2(1.0)))) continue;
		vec4 stone = texture(land, uv);
		if (stone.a * (255.0 / 42.0) - 0.6 > wy + height) {
			color = mix(color, stone.rgb * vec3(0.22, 0.36, 0.52), 0.46 - 0.026 * float(i));
			break;
		}
	}

	// Tight shimmering specular reflections on wave crests from spells, glowing tower crests & portals
	vec3 shimmer = vec3(0.0);
	float glisten = 0.07 + 0.93 * pow(smoothstep(0.35, 0.95, ripple), 2.2);
	for (int i = 0; i < 16; i++) {
		if (i >= u_light_count) break;
		vec3 d = vec3(p.x, wy, p.y) - u_light_pos[i].xyz;
		float rn = length(d) * u_light_pos[i].w * 1.15;
		if (rn < 1.0) {
			float a = (1.0 - rn);
			float fall = a * a * a;
			shimmer += u_light_col[i].rgb * (fall * u_light_col[i].a * glisten * 0.42);
		}
	}

	float void_ = smoothstep(1.0, 1.7, length((p - island.xy) * island.zw));
	ALBEDO = (mix(color, sheen.rgb, crest * 0.48) + shimmer) * (1.0 - void_);
}
