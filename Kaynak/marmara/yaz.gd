extends SceneTree
# Aracın çıktısını (kent.txt, kent.bin) oyunun dosyalarına çevirir: malzemeler, sehir.scn, carpisma.scn.
# Oyunun kökünde: godot --headless --path . -s res://Kaynak/marmara/yaz.gd -- CIKTI_KLASORU
const OWN := "res://Varliklar/marmara/"
const DETAIL_FAR := 45.0 # İnce ayrıntı bundan uzakta çizilmez
const FAR_TILE := "100" # Deniz, tepeler, uzak yapılar: gölge düşürmez

var _shade_leaf := {} # Yaprak malzemesi -> gölge malzemesi
var _shade: Material

func _initialize():
	var dir := OS.get_cmdline_user_args()[0]
	var plain := StandardMaterial3D.new()
	plain.cull_mode = BaseMaterial3D.CULL_DISABLED
	_shade = _keep(plain, "golge")
	var skins := {}
	var city := Node3D.new()
	city.name = "Sehir"
	var body := StaticBody3D.new()
	body.name = "Carpisma"
	body.collision_mask = 0
	var tiles := {} # Karo ve tür -> ağ
	var shades := {} # Karo -> gölge üçgenleri
	var data := FileAccess.open(dir + "/kent.bin", FileAccess.READ)
	for line in FileAccess.get_file_as_string(dir + "/kent.txt").split("\n", false):
		var v := line.strip_edges().split(";")
		match v[0]:
			"malzeme": skins[v[1]] = _skin(v)
			"yuzey": _surface(v, data, skins, tiles, shades)
			"kutu": _box(body, v)
			"ortucu":
				var hide := OccluderInstance3D.new()
				var box := BoxOccluder3D.new()
				box.size = Vector3(float(v[4]), float(v[5]), float(v[6]))
				hide.occluder = box
				hide.position = Vector3(float(v[1]), float(v[2]), float(v[3]))
				hide.name = "Ortucu" + str(city.get_child_count())
				city.add_child(hide)
	var surfaces := 0
	for key in tiles:
		var node := _node(city, key, tiles[key])
		if key.ends_with("ince"): node.visibility_range_end = DETAIL_FAR
		surfaces += tiles[key].get_surface_count()
	for key in shades:
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = shades[key].p
		arrays[Mesh.ARRAY_INDEX] = shades[key].i
		if shades[key].leaf: arrays[Mesh.ARRAY_TEX_UV] = shades[key].uv
		var mesh := ArrayMesh.new()
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
		mesh.surface_set_material(0, _shade_leaf[shades[key].leaf] if shades[key].leaf else _shade)
		_node(city, "Golge" + key, mesh).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
	_sky(city)
	_save(city, "sehir")
	_save(body, "carpisma")
	print("karo ağı ", tiles.size(), ", yüzey ", surfaces, ", gölge ağı ", shades.size(), ", çarpışma ", body.get_child_count())
	city.free()
	body.free()
	quit()

func _box(body: StaticBody3D, v: PackedStringArray):
	var shape := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = Vector3(float(v[5]), float(v[6]), float(v[7]))
	shape.shape = box
	shape.transform = Transform3D(Basis(Vector3(float(v[8]), float(v[9]), float(v[10])), Vector3(float(v[11]), float(v[12]), float(v[13])), Vector3(float(v[14]), float(v[15]), float(v[16]))).orthonormalized(), Vector3(float(v[2]), float(v[3]), float(v[4])))
	shape.name = v[1] + str(body.get_child_count())
	body.add_child(shape)

func _sky(city: Node3D):
	var ball := SphereMesh.new()
	ball.radius = 1.0
	ball.height = 2.0
	ball.radial_segments = 24
	ball.rings = 12
	var skin := ShaderMaterial.new()
	skin.shader = load(OWN + "yuzey/gok.gdshader")
	skin.set_shader_parameter("renk", load(OWN + "doku/gok.webp"))
	ball.material = _keep(skin, "gok")
	var node := _node(city, "Gok", ball)
	node.layers = 1 # Mermi izi düşmez
	node.custom_aabb = AABB(Vector3(-400, -400, -400), Vector3(800, 800, 800))
	node.ignore_occlusion_culling = true

func _node(city: Node3D, name: String, mesh: Mesh) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	node.name = name
	node.mesh = mesh
	node.layers = 2 # Mermi izi düşer
	node.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	city.add_child(node)
	return node

func _surface(v: PackedStringArray, data: FileAccess, skins: Dictionary, tiles: Dictionary, shades: Dictionary):
	var n := int(v[4])
	var m := int(v[5])
	data.seek(int(v[6]))
	var a := []
	a.resize(Mesh.ARRAY_MAX)
	a[Mesh.ARRAY_VERTEX] = data.get_buffer(n * 12).to_vector3_array()
	a[Mesh.ARRAY_NORMAL] = data.get_buffer(n * 12).to_vector3_array()
	a[Mesh.ARRAY_TANGENT] = data.get_buffer(n * 16).to_float32_array()
	a[Mesh.ARRAY_TEX_UV] = data.get_buffer(n * 8).to_vector2_array()
	a[Mesh.ARRAY_CUSTOM0] = data.get_buffer(n * 4)
	a[Mesh.ARRAY_INDEX] = data.get_buffer(m * 4).to_int32_array()
	var key := "Karo%s_%s" % [v[1], v[2]]
	if not tiles.has(key): tiles[key] = ArrayMesh.new()
	var mesh: ArrayMesh = tiles[key]
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, (Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT) | Mesh.ARRAY_FLAG_COMPRESS_ATTRIBUTES)
	mesh.surface_set_material(mesh.get_surface_count() - 1, skins[v[3]])
	if v[2] != "ana" or v[1] == FAR_TILE or v[3].contains("cam") and not v[3].begins_with("arac"): return # Camın gölgesi yok
	var leaf: String = v[3] if _shade_leaf.has(v[3]) else ""
	var id := v[1] + leaf
	if not shades.has(id): shades[id] = {p = PackedVector3Array(), uv = PackedVector2Array(), i = PackedInt32Array(), known = {}, leaf = leaf}
	var s: Dictionary = shades[id]
	for k in a[Mesh.ARRAY_INDEX]:
		var p: Vector3 = a[Mesh.ARRAY_VERTEX][k]
		var name = [p, a[Mesh.ARRAY_TEX_UV][k]] if leaf else p
		var at: int = s.known.get(name, -1)
		if at < 0:
			at = s.p.size()
			s.known[name] = at
			s.p.append(p)
			s.uv.append(a[Mesh.ARRAY_TEX_UV][k])
		s.i.append(at)

# malzeme;ad;tür;doku;ölçek;ton(3);pürüz;metal;parlak;kabartma;ışık(3)
func _skin(v: PackedStringArray) -> Material:
	var m := ShaderMaterial.new()
	var kind: String = {duz = "marmara", su = "deniz"}.get(v[2], v[2])
	m.shader = load(OWN + "yuzey/%s.gdshader" % kind)
	m.set_shader_parameter("ton", Vector3(float(v[5]), float(v[6]), float(v[7])))
	if v[3] != "": m.set_shader_parameter("renk", _picture(v[3], "renk"))
	if kind in ["marmara", "yazi"]: m.set_shader_parameter("parilti", Vector3(float(v[12]), float(v[13]), float(v[14])))
	if kind in ["marmara", "deniz"]:
		var bump := _picture(v[3], "normal") if v[3] != "" else null
		if bump: m.set_shader_parameter("normal", bump)
		m.set_shader_parameter("kabart", float(v[11]))
	if kind == "marmara":
		m.set_shader_parameter("puruz", float(v[8]))
		m.set_shader_parameter("metal", float(v[9]))
		m.set_shader_parameter("parlak", float(v[10]))
		m.set_shader_parameter("ayna", 1.0 if float(v[9]) > 0.5 or float(v[8]) < 0.2 and v[1] != "yon" else 0.0)
	if kind == "yaprak":
		var shade := StandardMaterial3D.new()
		shade.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
		shade.alpha_scissor_threshold = 0.4
		shade.cull_mode = BaseMaterial3D.CULL_DISABLED
		shade.albedo_texture = _picture(v[3], "renk")
		_shade_leaf[v[1]] = _keep(shade, "golge_" + v[1])
	return _keep(m, v[1])

func _picture(name: String, kind: String) -> Texture2D:
	for end in ["jpg", "png"]:
		var path := OWN + "doku/%s_%s.%s" % [name, kind, end]
		if ResourceLoader.exists(path): return load(path)
	if kind == "renk": push_error("resim yok: " + name)
	return null

func _keep(m: Material, name: String) -> Material:
	var path := OWN + "yuzey/%s.tres" % name
	ResourceSaver.save(m, path)
	return load(path)

func _save(root: Node, name: String):
	for child in root.get_children(): child.owner = root
	var scene := PackedScene.new()
	scene.pack(root)
	ResourceSaver.save(scene, OWN + name + ".scn", ResourceSaver.FLAG_COMPRESS)
