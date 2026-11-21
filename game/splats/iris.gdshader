shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
#include "res://splats/project.gdshaderinc"

uniform sampler3D cloud : repeat_enable, filter_linear;
uniform sampler2D u_front : filter_nearest, repeat_disable;
instance uniform vec4 hue : source_color = vec4(0.58, 0.30, 0.95, 1.0);
varying vec3 stone;

void vertex() {
	vec2 p = VERTEX.xy;
	float r2 = dot(p, p);
	VERTEX.z *= 0.018 + r2 * (0.78 + 0.07 * sin(9.0 * r2 + p.x * 3.0 + TIME * 0.35));
	stone = VERTEX;
}

void fragment() {
	bool mirrored = (CAMERA_VISIBLE_LAYERS & MIRROR_VIEW) != 0u;
	if ((CAMERA_VISIBLE_LAYERS & FRONT_VIEW) != 0u) {
		ALBEDO = vec3(pack_depth(-VERTEX.z), float(SOFT));
	} else if (!mirrored && -VERTEX.z > unpack_depth(texelFetch(u_front, ivec2(FRAGCOORD.xy), 0).rg) + 0.02) {
		discard;
	} else {
	vec2 p = stone.xy;
	float r = length(p), t = TIME * 0.14;
	float turn = 5.4 * (1.0 - r) + t;
	vec2 flow = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * p;
	float bank = texture(cloud, vec3(flow * 0.65, stone.z * 0.48 + t * 0.06)).r;
	float fold = texture(cloud, vec3(flow * 1.75 + bank * 0.22, 0.37 + stone.z * 0.6 - t * 0.04)).r;
	float veil = smoothstep(0.30, 0.78, bank + 0.24 * (fold - 0.5));
	float lip = 0.44 + 0.16 * flow.x - 0.24 * flow.y + (bank - 0.5) * 0.33;
	float d = r - lip;
	float core = exp(-abs(d) * 58.0), wake = exp(-abs(d - 0.08) * 6.0);
	float silk = 0.5 + 0.5 * cos(78.0 * d + 9.0 * fold);
	float filament = pow(silk, 9.0) * smoothstep(0.35, 0.75, fold) * wake;
	float light = (0.06 + 0.85 * veil) * wake + 1.8 * filament + core * (0.42 + 2.8 * veil);
	float open = smoothstep(-0.10, 0.012, d);
	vec3 color = mix(vec3(0.002, 0.004, 0.014), hue.rgb * (0.04 + light), open);
	color += mix(hue.rgb, vec3(1.0), 0.55) * core * veil * 0.72;
	color *= 1.0 - 0.66 * smoothstep(0.85, 1.0, r);
	ALBEDO = color;
	}
}
