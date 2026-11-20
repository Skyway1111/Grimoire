// Orthographic 3D Gaussian covariance projection recovering exact depth on the ellipsoid's mean plane.
// Returns view-space vertex position, surface normal, and projected screen extent for sub-pixel culling.
vec3 project_splat(mat4 modelview, vec2 uv, out vec3 normal, out float extent) {
	mat3 axes = mat3(modelview);
	vec3 x = vec3(axes[0].x, axes[1].x, axes[2].x);
	vec3 y = vec3(axes[0].y, axes[1].y, axes[2].y);
	vec3 z = vec3(axes[0].z, axes[1].z, axes[2].z);
	float xx = sqrt(max(dot(x, x), 1e-10));
	vec3 u = x / xx;
	float yx = dot(y, u);
	vec3 v = y - u * yx;
	float yy = sqrt(max(dot(v, v), 1e-10));
	extent = xx + yy;
	vec3 major = vec3(xx, yx, dot(z, u));
	vec3 minor = vec3(0.0, yy, dot(z, v) / yy);
	normal = normalize(cross(major, minor));
	return modelview[3].xyz + major * uv.x + minor * uv.y;
}
