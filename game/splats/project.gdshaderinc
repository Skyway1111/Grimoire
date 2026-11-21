// Project covariance through the perspective divide, then convolve with a pixel before factoring.
// Depth is the conditional mean on this footprint, including the low-pass at grazing angles.
// `pixels` is the splat's size on screen, `narrow` the lesser radius of its footprint in view units.
vec3 project_splat(mat4 modelview, mat4 projection, vec2 viewport, vec2 uv, float min_px, out float pixels, out float narrow) {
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
	float trace = ax * ax + ay * ay + by * by;
	narrow = sqrt(max(0.5 * (trace - sqrt(max(trace * trace - 4.0 * ax * ax * by * by, 0.0))), 0.0));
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

// The opaque pass has one RGBA16F target and no way to write alpha, so each pixel's surface normal rides in the low
// four mantissa bits of its three color channels (under 2% of the color, which the resolve pass rounds away).
// 12 bits: octahedral normal 6 + 5, and SOFT for pixels that take no contour (particles, water).
const uint SOFT = 2048u;

uint normal_code(vec3 n) {
	n /= abs(n.x) + abs(n.y) + abs(n.z);
	vec2 e = n.y >= 0.0 ? n.xz : (1.0 - abs(n.zx)) * mix(vec2(-1.0), vec2(1.0), greaterThanEqual(n.xz, vec2(0.0)));
	uvec2 q = uvec2(clamp(e * 0.5 + 0.5, 0.0, 1.0) * vec2(63.0, 31.0) + 0.5);
	return q.x | (q.y << 6u);
}

vec3 code_normal(uint code) {
	return octahedral(vec2(float(code & 63u) / 63.0, float((code >> 6u) & 31u) / 31.0) * 2.0 - 1.0);
}

vec3 stow(vec3 color, uint code) {
	uvec3 bits = floatBitsToUint(clamp(color, vec3(1.0 / 1024.0), vec3(60000.0)));
	return uintBitsToFloat((bits & uvec3(0xFFFE0000u)) | ((uvec3(code, code >> 4u, code >> 8u) & uvec3(15u)) << uvec3(13u)));
}

// A stowed pixel's code; color gets the pixel's color with the code rounded out of it.
uint unstow(vec3 pixel, out vec3 color) {
	uvec3 bits = floatBitsToUint(pixel);
	color = uintBitsToFloat((bits & uvec3(0xFFFE0000u)) | uvec3(0x10000u));
	uvec3 c = (bits >> uvec3(13u)) & uvec3(15u);
	return c.x | (c.y << 4u) | (c.z << 8u);
}
