// 3D Gaussian covariance projection with exact depth on the ellipsoid's silhouette plane, as seen along the ray from
// the eye through its center (the view axis when orthographic), so a perspective camera gets the local affine
// (Jacobian) footprint. Returns the view-space corner for kernel coordinate uv (in sigmas), the plane's normal, and the
// footprint's mean radius in pixels. Each screen axis is widened to at least min_px (the EWA low-pass), so a splat
// thinner than a pixel neither sparkles nor drops out as the camera moves.
vec3 project_splat(mat4 modelview, mat4 projection, vec2 viewport, vec2 uv, float min_px, out vec3 normal, out float pixels) {
	vec3 center = modelview[3].xyz;
	bool perspective = projection[3][3] == 0.0;
	vec3 back = perspective ? normalize(-center) : vec3(0.0, 0.0, 1.0);
	vec3 right = normalize(cross(vec3(0.0, 1.0, 0.0), back));
	mat3 frame = mat3(right, cross(back, right), back);
	mat3 axes = transpose(frame) * mat3(modelview);
	vec3 x = vec3(axes[0].x, axes[1].x, axes[2].x);
	vec3 y = vec3(axes[0].y, axes[1].y, axes[2].y);
	vec3 z = vec3(axes[0].z, axes[1].z, axes[2].z);
	float xx = sqrt(max(dot(x, x), 1e-10));
	vec3 u = x / xx;
	float yx = dot(y, u);
	vec3 v = y - u * yx;
	float yy = sqrt(max(dot(v, v), 1e-10));
	vec3 major = vec3(xx, yx, dot(z, u));
	vec3 minor = vec3(0.0, yy, dot(z, v) / yy);
	normal = frame * normalize(cross(major, minor));
	float px = 0.5 * abs(projection[1][1]) * viewport.y / (perspective ? max(-center.z, 1e-3) : 1.0); // pixels per view unit
	float s = min_px / px;
	pixels = 0.5 * (xx + yy) * px;
	major *= sqrt(1.0 + s * s / dot(major.xy, major.xy));
	minor *= sqrt(1.0 + s * s / (yy * yy));
	return center + frame * (major * uv.x + minor * uv.y);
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
