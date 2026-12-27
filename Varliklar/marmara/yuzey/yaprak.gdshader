shader_type spatial;
render_mode cull_disabled, specular_disabled, alpha_to_coverage;
// Çınar, zeytin, servi, çit yaprağı. Sabittir, sallanmaz. Işık marmara.gdshader ile aynıdır.
uniform sampler2D renk : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 ton = vec3(1.0);
varying vec3 isik;

void vertex() {
	isik = CUSTOM0.rgb;
}

void fragment() {
	vec4 t = texture(renk, UV);
	float kat = max(0.0, textureQueryLod(renk, UV).x); // Uzakta küçülen katlarda yaprak erimesin
	ALPHA = clamp(t.a * (1.0 + kat * 0.22), 0.0, 1.0);
	ALPHA_SCISSOR_THRESHOLD = 0.45;
	ALBEDO = t.rgb * ton;
	ROUGHNESS = 0.9;
	EMISSION = t.rgb * ton * isik * isik * 5.0;
	AO = 0.0;
}

void light() {
	// Işık yaprağın içinden de geçer: arkadan vuran güneş yaprağı karartmaz
	float n = 0.3 + 0.7 * clamp(dot(NORMAL, LIGHT), 0.0, 1.0);
	DIFFUSE_LIGHT += LIGHT_COLOR * ATTENUATION * n / PI * (LIGHT_IS_DIRECTIONAL ? vec3(0.80, 1.0, 1.32) : vec3(1.0));
}
