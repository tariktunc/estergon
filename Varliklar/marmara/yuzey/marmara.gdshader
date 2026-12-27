shader_type spatial;
// MARMARA'nın sıvası, taşı, ahşabı, camı. CUSTOM0 köşeye gelen sekmiş ışığın kareköküdür (Kaynak/marmara/arac pişirir): gök, güneşin
// yansıması ve ışık çizgileri. Güneşin kendisi oyunun gölgeli ışığıdır.
uniform sampler2D renk : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform sampler2D normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 ton = vec3(1.0);
uniform vec3 parilti = vec3(0.0); // Kendi ışığı: led çizgisi, tavan ışığı
uniform float puruz = 0.8;
uniform float metal = 0.0;
uniform float parlak = 0.04; // Dik bakışta yansıma
uniform float kabart = 1.0;
uniform float ayna = 0.0; // 1: cam, metal, boyalı kaporta gökyüzünü yansıtır; 0: mat yüzey yalnız pişmiş ışığı alır
varying vec3 isik;

const vec3 BEYAZ_GUNES = vec3(0.80, 1.0, 1.32); // Oyunun ikindi güneşi burada öğle beyazına çekilir

void vertex() {
	isik = CUSTOM0.rgb;
}

void fragment() {
	vec3 c = texture(renk, UV).rgb * ton;
	ALBEDO = c;
	NORMAL_MAP = texture(normal, UV).rgb;
	NORMAL_MAP_DEPTH = kabart;
	ROUGHNESS = puruz;
	METALLIC = metal;
	SPECULAR = parlak * 12.5;
	EMISSION = (c * (1.0 - metal) * isik * isik * 5.0 + parilti);
	AO = ayna;
	AO_LIGHT_AFFECT = 0.0;
}

void light() {
	float n = clamp(dot(NORMAL, LIGHT), 0.0, 1.0);
	vec3 l = LIGHT_COLOR * ATTENUATION * n / PI * (LIGHT_IS_DIRECTIONAL ? BEYAZ_GUNES : vec3(1.0));
	DIFFUSE_LIGHT += l * (1.0 - metal);
	vec3 h = normalize(LIGHT + VIEW);
	float a = max(0.0025, ROUGHNESS * ROUGHNESS), k = clamp(dot(NORMAL, h), 0.0, 1.0);
	a *= a;
	k = k * k * (a - 1.0) + 1.0;
	SPECULAR_LIGHT += l * mix(vec3(parlak), ALBEDO, metal) * min(8.0, a / (4.0 * k * k * max(0.1, dot(VIEW, h))));
}
