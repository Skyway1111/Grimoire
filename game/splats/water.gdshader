shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
#include "res://splats/project.gdshaderinc"

// Dark marsh water. It mirrors the world (a second view of the scene, reflected in this plane) through layered
// ripples, more at grazing angles and less looking straight down into the depths; lights glitter on the wave
// crests, and rings spread from whatever strikes it and from the rain.
uniform vec4 deep : source_color = vec4(0.006, 0.012, 0.032, 1.0);
uniform vec4 shoal : source_color = vec4(0.014, 0.060, 0.085, 1.0);
uniform vec4 sheen : source_color = vec4(0.24, 0.56, 0.62, 1.0);
uniform vec4 shallows : source_color = vec4(0.02, 0.20, 0.23, 1.0);
uniform sampler2D mirror : filter_linear, repeat_disable; // drawn upside down
uniform sampler2D u_front : filter_nearest, repeat_disable;
uniform sampler2D land : filter_linear, repeat_disable;   // height of the banks
uniform vec4 land_bounds;
uniform vec2 focal = vec2(11.0, 7.0);
uniform vec4 island = vec4(11.0, 6.5, 0.09, 0.15); // xz center, 1 / radii: the marsh sinks into the void beyond
uniform vec3 u_moon_dir = vec3(-0.6, 0.64, -0.48);

uniform vec4 u_light_pos[16];
uniform vec4 u_light_col[16];
uniform int u_light_count = 0;
uniform vec4 u_ripples[24]; // xz, time it struck, strength
uniform float u_now = 0.0;

varying vec3 at;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(52.839, 161.39))) * 41817.419);
}

float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p), u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
}

// Slope of one ring: a short wave packet riding outward from where and when the water was struck.
vec2 ring(vec2 p, vec2 center, float age, float strength) {
	vec2 d = p - center;
	float far = length(d), x = far - age * 1.25;
	float packet = exp(-x * x * 7.0) * strength * exp(-age * 0.9) / (1.0 + far * 0.8);
	return d / max(far, 1e-3) * (cos(x * 15.0) * packet);
}

void vertex() {
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	// The front view takes where the water lies; the paint view its color, where the water is what the eye meets.
	if ((CAMERA_VISIBLE_LAYERS & FRONT_VIEW) != 0u) {
		ALBEDO = vec3(pack_depth(-VERTEX.z), float(SOFT));
	} else if (-VERTEX.z > unpack_depth(texelFetch(u_front, ivec2(FRAGCOORD.xy), 0).rg) + 0.02) {
		discard;
	} else {
	vec2 p = at.xz;
	float time = TIME;
	vec3 eye = PROJECTION_MATRIX[3][3] == 0.0 ? normalize(INV_VIEW_MATRIX[3].xyz - at) : INV_VIEW_MATRIX[2].xyz;

	// Slope: slow swell and crossed chop, each train bent by the ones before it (no lattice to show through), then rings.
	float bend = 0.5 + 0.5 * sin(p.x * 0.83 + 1.7 * sin(p.y * 0.61 + time * 0.09)), bend2 = 0.5 + 0.5 * sin(p.y * 1.37 - 1.3 * sin(p.x * 0.97 - time * 0.07));
	vec2 slope = vec2(0.0);
	float warp = bend * 2.6 + bend2 * 1.9;
	for (int i = 0; i < 6; i++) {
		float a = float(i) * 2.1 + 0.4, f = 1.5 * exp2(float(i) * 0.66);
		vec2 dir = vec2(cos(a), sin(a));
		float wave = cos(dot(p, dir) * f + time * (0.55 + 0.22 * float(i)) + warp);
		slope += dir * (wave * 0.05 / (1.0 + 0.3 * float(i)));
		warp += wave * 0.9;
	}
	for (int i = 0; i < 24; i++) {
		float age = u_now - u_ripples[i].z;
		if (u_ripples[i].w > 0.0 && age < 6.0) slope += ring(p, u_ripples[i].xy, age, u_ripples[i].w);
	}
	// Rain: each cell of the marsh is struck now and then, and its ring has died before it could cross the next cell.
	vec2 cell = floor(p * 0.4);
	for (int i = 0; i < 9; i++) {
		vec2 c = cell + vec2(float(i % 3), float(i / 3)) - 1.0;
		float beat = 2.6 + 4.0 * hash(c + 7.7), phase = time / beat + hash(c), age = fract(phase) * beat;
		vec2 drop = (c + 0.15 + 0.7 * vec2(hash(c + floor(phase)), hash(c - floor(phase)))) / 0.4;
		if (age < 1.9) slope += ring(p, drop, age, 0.42 * (1.0 - age / 1.9));
	}
	vec3 n = normalize(vec3(-slope.x, 1.0, -slope.y));
	float facing = clamp(dot(n, eye), 0.0, 1.0);
	float fresnel = 0.10 + 0.90 * pow(1.0 - facing, 2.6);

	// Body: abyss, paler over the shoal the island stands on, shallows banding out from the banks.
	float pool = exp(-dot((p - focal) * vec2(0.085, 0.145), (p - focal) * vec2(0.085, 0.145)));
	vec3 body = mix(deep.rgb, shoal.rgb, clamp(0.06 + 0.5 * pool + 0.22 * noise(p * vec2(0.55, 0.8) + time * 0.08), 0.0, 1.0));
	float foam = 0.0;
	vec2 shore_uv = (p - land_bounds.xy) / land_bounds.zw;
	if (all(greaterThanEqual(shore_uv, vec2(0.0))) && all(lessThanEqual(shore_uv, vec2(1.0)))) {
		float reach = 0.0;
		for (int i = 0; i < 8; i++) {
			vec2 dir = vec2(cos(float(i) * 0.7854), sin(float(i) * 0.7854));
			for (int k = 0; k < 3; k++)
				reach += step(0.12, texture(land, shore_uv + dir * (0.24 + 0.5 * float(k) + 0.1 * bend) / land_bounds.zw).r) * (1.0 - 0.3 * float(k));
		}
		float wet = 1.0 - smoothstep(0.04, 0.15, texture(land, shore_uv).r);
		reach = clamp(reach / 9.0, 0.0, 1.0);
		body = mix(body, shallows.rgb, min(reach * reach, 0.5) * wet);
		foam = smoothstep(0.45, 0.75, reach) * wet * smoothstep(0.35, 0.6, sin(bend * 9.0 + bend2 * 5.0 + time * 1.3) * 0.5 + 0.5);
	}

	// The mirrored world, pushed about by the slope; where it shows nothing, the night sky.
	vec2 tilt = (mat3(VIEW_MATRIX) * vec3(slope.x, 0.0, slope.y)).xy;
	float view_depth = PROJECTION_MATRIX[3][3] == 0.0 ? max(-VERTEX.z, 0.5) : 1.0;
	vec2 push = tilt * vec2(PROJECTION_MATRIX[0][0], -PROJECTION_MATRIX[1][1]) * (0.64 / view_depth);
	vec3 seen = texture(mirror, vec2(SCREEN_UV.x, 1.0 - SCREEN_UV.y) + push).rgb;
	vec3 up = reflect(-eye, n);
	vec3 sky = mix(vec3(0.030, 0.075, 0.105), vec3(0.008, 0.014, 0.036), clamp(up.y * 1.4, 0.0, 1.0));
	vec3 color = body * (1.0 - fresnel) + (seen * 0.85 + sky * (1.0 - smoothstep(0.0, 0.05, max(seen.r, max(seen.g, seen.b))))) * fresnel;

	// Glitter: the moon's path, and every light near enough, caught on facets of the chop.
	color += vec3(0.55, 0.72, 1.0) * pow(max(dot(n, normalize(u_moon_dir + eye)), 0.0), 260.0) * 0.2;
	for (int i = 0; i < u_light_count; i++) {
		vec3 d = u_light_pos[i].xyz - at;
		float far = length(d), r = far * u_light_pos[i].w * 0.8;
		if (r < 1.0) {
			float fall = (1.0 - r) * (1.0 - r) * u_light_col[i].a;
			color += u_light_col[i].rgb * fall * (0.05 + 2.4 * pow(max(dot(n, normalize(d / far + eye)), 0.0), 90.0));
		}
	}
	color = mix(color, sheen.rgb, foam * 0.55);

	float void_ = smoothstep(1.0, 1.7, length((p - island.xy) * island.zw));
	ALBEDO = color * (1.0 - void_);
	}
}
