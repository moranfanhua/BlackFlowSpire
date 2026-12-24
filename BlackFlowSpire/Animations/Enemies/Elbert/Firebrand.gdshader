shader_type canvas_item;
uniform sampler2D flow : repeat_enable;
void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float noise = texture(flow, UV * 0.7 + vec2(0.0, TIME * 0.52)).r;
    float gold = texture(TEXTURE, fract(UV + vec2(0.0, TIME * 0.29))).r;
    float rise = max(0.0, -p.y);
    p.x += sin(TIME * 5.0 + p.y * 6.0) * rise * 0.2;
    float radius = length(vec2(p.x * (1.2 + rise), p.y + 0.12)) - noise * (0.16 + rise * 0.28);
    float alpha = 1.0 - smoothstep(0.45, 0.83, radius);
    vec3 amber = mix(vec3(0.89, 0.24, 0.025), vec3(1.0, 0.84, 0.32), gold);
    vec3 color = mix(amber, vec3(1.0, 1.0, 0.84), 1.0 - smoothstep(0.12, 0.50, radius));
    COLOR = vec4(color, alpha * COLOR.a);
}
