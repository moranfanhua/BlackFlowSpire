shader_type canvas_item;
render_mode unshaded, blend_mix;

uniform sampler2D sweep : filter_linear, repeat_disable;

void fragment() {
    // loop_ticket encodes the two dissolve thresholds in vertex green and blue.
    float ramp = texture(sweep, UV).r;
    float leading = smoothstep(COLOR.b - 0.05, COLOR.b, ramp);
    float trailing = 1.0 - smoothstep(1.0 - COLOR.g, 1.8 - COLOR.g, ramp);
    COLOR = vec4(vec3(1.0), COLOR.a * leading * trailing);
}
