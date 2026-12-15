shader_type canvas_item;
uniform sampler2D drift : repeat_enable, filter_linear;
uniform sampler2D dissolve : repeat_enable, filter_linear;

varying float fade;
void vertex() { fade = COLOR.a; }

void fragment() {
    vec2 p = UV * vec2(3.6, 1.0);
    vec2 flow = texture(drift, p * 0.65 + TIME * vec2(0.04, 0.08)).rg - 0.5;
    float noise = texture(dissolve, p + TIME * vec2(-0.05, 0.09)).r;
    float fog = 0.0;
    for (int i = 0; i < 5; i++) {
        float n = float(i);
        vec2 center = vec2(0.48 + n * 0.66, 0.55 + 0.06 * sin(TIME * 1.7 + n * 2.6));
        vec2 uv = (p - center) * vec2(0.92, 1.1) + 0.5 + flow * 0.16;
        vec2 frame = vec2(mod(n, 2.0), mod(floor(n * 0.5), 2.0));
        vec4 smoke = texture(TEXTURE, (clamp(uv, vec2(0.01), vec2(0.99)) + frame) * 0.5);
        fog = max(fog, smoke.a * (1.0 - smoothstep(0.34, 0.5, length(uv - 0.5))));
    }
    vec3 tint = mix(vec3(0.9632, 0.4037, 0.4616), vec3(1.0, 0.5221, 0.5221), noise);
    COLOR = vec4(tint, fog * (0.25 + noise * 0.48) * fade);
}
