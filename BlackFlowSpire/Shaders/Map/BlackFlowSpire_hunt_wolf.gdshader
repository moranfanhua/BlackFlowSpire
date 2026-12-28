shader_type canvas_item;
render_mode unshaded;

uniform sampler2D disturb : repeat_enable;
uniform sampler2D disturb_mask;
uniform sampler2D dissolve : repeat_enable;
uniform sampler2D dissolve_mask;
uniform float disturb_scale;
uniform float disturb_speed;
uniform float disturb_strength;
uniform float dissolve_speed;
uniform float threshold;
uniform float softness;
uniform bool animate = true;
varying vec4 tint;

void vertex() {
	tint = COLOR;
}

void fragment() {
	float t = animate ? TIME : 0.0;
	vec2 noise_uv = UV * vec2(disturb_scale, 4.0) + vec2(disturb_speed * t, 0.0);
	vec2 displacement = texture(disturb, noise_uv).rg - vec2(0.5);
	vec2 uv = UV + displacement * texture(disturb_mask, UV).r * disturb_strength;
	vec4 wolf = texture(TEXTURE, clamp(uv, vec2(0.0), vec2(1.0)));
	float noise = texture(dissolve, UV * vec2(3.0, 4.0) + vec2(dissolve_speed, 0.1) * t).r;
	float fade = smoothstep(threshold, threshold + softness, noise);
	wolf.a *= mix(1.0, fade, texture(dissolve_mask, UV).r);
	COLOR = wolf * tint;
}
