extends SceneTree
# Sokak eşyasının malzemeleri: demir, tel, tahta, palmiye, tabela, direk, klima → Varliklar/otuken/yuzey/*.tres
# Önce resim_esya.py, model_esya.py ve yuzey.gd koşar, dokular --import ile içeri alınır.
const D := "res://Varliklar/otuken/doku/"
const O := "res://Varliklar/otuken/yuzey/"

func _initialize():
	for name in ["demir", "tel"]:
		var m := ShaderMaterial.new()
		m.shader = load(O + name + ".gdshader")
		if name == "demir": m.set_shader_parameter("leke", load(O + "leke.png"))
		ResourceSaver.save(m, O + name + ".tres")
	var plank: ShaderMaterial = load(O + "ahsap.tres").duplicate() # Ağarmış kasa ve palet tahtası
	plank.set_shader_parameter("renk", load(D + "tahta_renk.jpg"))
	plank.set_shader_parameter("ton", Vector3(0.72, 0.69, 0.66))
	plank.set_shader_parameter("toz", 0.45)
	ResourceSaver.save(plank, O + "tahta.tres")
	for name in ["direk", "klima"]:
		var m := ORMMaterial3D.new()
		m.albedo_texture = load(D + name + "_renk.jpg")
		m.normal_enabled = true
		m.normal_texture = load(D + name + "_normal.jpg")
		m.orm_texture = load(D + name + "_orm.jpg")
		m.metallic = 0.35 # Yansıması gökten gelir; tam metal gölgede kararır
		m.albedo_color = Color(0.95, 0.97, 1.0) if name == "direk" else Color(1.05, 1.02, 0.95)
		m.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
		ResourceSaver.save(m, O + name + ".tres")
	var palm := StandardMaterial3D.new() # Gövde ve yaprak tek dokuda; yaprağın rengi köşelerden
	palm.vertex_color_use_as_albedo = true
	palm.albedo_texture = load(D + "hurma_renk.jpg")
	palm.normal_enabled = true
	palm.normal_texture = load(D + "hurma_normal.jpg")
	palm.cull_mode = BaseMaterial3D.CULL_DISABLED
	palm.roughness = 0.75
	palm.metallic_specular = 0.25
	palm.backlight_enabled = true
	palm.backlight = Color(0.16, 0.17, 0.06)
	palm.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	ResourceSaver.save(palm, O + "palmiye.tres")
	var board := StandardMaterial3D.new()
	board.albedo_texture = load(D + "tabela_renk.jpg")
	board.vertex_color_use_as_albedo = true
	board.albedo_color = Color(0.82, 0.82, 0.82)
	board.roughness = 0.8
	board.metallic_specular = 0.3
	board.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	ResourceSaver.save(board, O + "tabela.tres")
	quit()
