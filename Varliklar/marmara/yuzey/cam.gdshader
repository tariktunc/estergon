shader_type spatial;
render_mode blend_mix, depth_draw_never, specular_disabled, shadows_disabled;
// Vitrin ve korkuluk camı: yandan bakınca gökyüzü tonunu alır, dik bakınca arkası görünür. Gölge ve yansıma hesabı yoktur, ucuzdur.
uniform vec3 ton = vec3(0.7, 0.85, 0.84);
varying vec3 isik;

void vertex() {
	isik = CUSTOM0.rgb;
}

void fragment() {
	float f = 0.045 + 0.955 * pow(1.0 - clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0), 5.0);
	ALBEDO = vec3(0.0);
	EMISSION = mix(ton * 0.35, vec3(0.80, 0.98, 1.12), clamp(f * 3.0, 0.0, 1.0)) * (0.25 + 0.75 * clamp(isik, 0.0, 1.0));
	ALPHA = clamp(0.10 + f * 1.7, 0.0, 0.92);
	AO = 0.0;
}
