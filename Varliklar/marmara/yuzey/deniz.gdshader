shader_type spatial;
render_mode specular_schlick_ggx;
// Deniz: iki ince dalga resmi ağır ağır kayar, gökyüzünü yansıtır. Saydam değildir, derinlik ya da ekran resmi okumaz.
uniform sampler2D renk : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform sampler2D normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 ton = vec3(1.0);
uniform float kabart = 0.55;
varying vec3 isik;

void vertex() {
	isik = CUSTOM0.rgb;
}

void fragment() {
	vec3 n = texture(normal, UV + vec2(0.006, 0.004) * TIME).rgb + texture(normal, UV * vec2(0.27, 0.31) + vec2(-0.0025, 0.002) * TIME).rgb;
	vec3 c = texture(renk, UV).rgb * ton;
	float uzak = clamp(-VERTEX.z / 260.0, 0.0, 1.0), f = 0.03 + 0.97 * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 5.0);
	NORMAL_MAP = n * 0.5;
	NORMAL_MAP_DEPTH = kabart * (1.0 - 0.7 * uzak);
	ALBEDO = c;
	ROUGHNESS = 0.12 + 0.25 * uzak;
	SPECULAR = 0.35;
	// Ufka doğru gökyüzünün açık mavisine karışır
	EMISSION = c * isik * isik * 5.0 + vec3(0.56, 0.73, 0.90) * 0.55 * min(f, 0.75);
	AO = 0.35;
	AO_LIGHT_AFFECT = 0.0;
}
