// Project covariance through the perspective divide, then convolve with a pixel before factoring.
// Depth is the conditional mean on this footprint, including the low-pass at grazing angles.
vec3 project_splat(mat4 modelview, mat4 projection, vec2 viewport, vec2 uv, float min_px, out float pixels) {
	vec3 center = modelview[3].xyz;
	bool perspective = projection[3][3] == 0.0;
	float depth = max(-center.z, 1e-3);
	vec2 slope = perspective ? -center.xy / depth : vec2(0.0);
	mat3 rows = transpose(mat3(modelview));
	vec3 z = rows[2], x = rows[0] - slope.x * z, y = rows[1] - slope.y * z;
	float px = 0.5 * abs(projection[1][1]) * viewport.y / (perspective ? depth : 1.0);
	float sigma = min_px / px;
	float xx = dot(x, x), yy = dot(y, y);
	pixels = sqrt(0.5 * (xx + yy)) * px;
	float ax = sqrt(max(xx + sigma * sigma, 1e-12)), ay = dot(x, y) / ax;
	float by = sqrt(max(yy + sigma * sigma - ay * ay, 1e-12));
	float az = dot(x, z) / ax, bz = (dot(y, z) - ay * az) / by;
	float dz = dot(uv, vec2(az, bz));
	return center + vec3(vec2(ax * uv.x, ay * uv.x + by * uv.y) + slope * dz, dz);
}

// Interleaved gradient noise: a per-pixel threshold with no visible structure at native resolution.
float ign(vec2 pixel) {
	return fract(52.9829189 * fract(dot(pixel, vec2(0.06711056, 0.00583715))));
}

vec3 octahedral(vec2 e) {
	vec3 v = vec3(e.x, 1.0 - abs(e.x) - abs(e.y), e.y);
	float t = max(-v.y, 0.0);
	v.xz += mix(vec2(t), vec2(-t), greaterThanEqual(v.xz, vec2(0.0)));
	return normalize(v);
}

// Which view is drawing: a marker bit in its camera's cull mask.
const uint SHADOW_VIEW = 262144u, MIRROR_VIEW = 524288u, FRONT_VIEW = 1048576u, PAINT_VIEW = 2097152u;

// The front view is the surface the eye meets first at each pixel, as data: its distance along the view axis in rg (0
// where nothing stands) and in b a code: its normal (octahedral, 6 + 5 bits), or SOFT for what takes no contour
// (particles, water).
const uint SOFT = 2048u;

// A depth in two half-float channels, exact to 1/4096.
vec2 pack_depth(float depth) {
	return vec2(floor(depth * 4.0) / 256.0, fract(depth * 4.0));
}

float unpack_depth(vec2 packed) {
	return (floor(packed.r * 256.0 + 0.5) + packed.g) * 0.25;
}

uint normal_code(vec3 n) {
	n /= abs(n.x) + abs(n.y) + abs(n.z);
	vec2 e = n.y >= 0.0 ? n.xz : (1.0 - abs(n.zx)) * mix(vec2(-1.0), vec2(1.0), greaterThanEqual(n.xz, vec2(0.0)));
	uvec2 q = uvec2(clamp(e * 0.5 + 0.5, 0.0, 1.0) * vec2(63.0, 31.0) + 0.5);
	return q.x | (q.y << 6u);
}

vec3 code_normal(uint code) {
	return octahedral(vec2(float(code & 63u) / 63.0, float((code >> 6u) & 31u) / 31.0) * 2.0 - 1.0);
}
