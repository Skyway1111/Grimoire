shader_type canvas_item;

// Native-resolution display pass over the 540p SubViewport (TextureFilter = Linear):
// Base pixel snaps to exact texel centers for razor-sharp integer pixel art, while hardware-linear
// taps add silky monitor-resolution warm optical bloom and delicate cold-press watercolor paper tooth.
float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

vec3 bright_pass(vec3 c) {
	float l = max(c.r, max(c.g, c.b));
	float k = smoothstep(0.60, 0.92, l);
	return max(mix(vec3(l), c, 1.40), vec3(0.0)) * k;
}

void fragment() {
	vec2 px = TEXTURE_PIXEL_SIZE;
	vec2 snapped = clamp((floor(UV / px) + 0.5) * px, px * 0.5, 1.0 - px * 0.5);
	vec3 col = texture(TEXTURE, snapped).rgb;

	// Hardware-linear 3-ring optical bloom at native display resolution.
	vec3 glow = vec3(0.0);
	float wsum = 0.0;
	for (int r = 1; r <= 3; r++) {
		float rad = 3.2 * float(r);
		float w = exp(-float(r) * 0.62);
		for (int i = 0; i < 8; i++) {
			float a = float(i) * 0.78539816 + float(r) * 0.3927;
			vec2 off = vec2(cos(a) * 1.05, sin(a)) * rad * px;
			glow += bright_pass(texture(TEXTURE, UV + off).rgb) * w;
			wsum += w;
		}
	}
	glow /= wsum;

	float paper = (hash21(floor(FRAGCOORD.xy * 0.35)) - 0.5) * 0.032;
	COLOR = vec4(col * (1.0 + paper) + glow * vec3(1.06, 1.01, 0.94) * 0.44, 1.0);
}
