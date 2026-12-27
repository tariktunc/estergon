extends SceneTree
## Ham modeli (glb ya da fbx) açar; bütün ağları tek düzende yazar: <hedef>/parcalar.json, veri.bin ve gömülü dokular.
##   godot --headless --path Kaynak/bicak/arac --script ac.gd -- <model> <hedef klasör> [hareket] [düğüm]
## hareket: modelin duruşu bu kaydın ilk karesinden alınır. düğüm: uzayı bu düğümünküdür.
## Köşeler modelin kendi uzayında, metredir. Üçgenlerin sırası glTF'teki gibidir (saat yönünün tersi ön yüz).

var target: String
var blob: FileAccess
var parts := []
var materials := {}
var saved := {}


func _initialize():
	var args := OS.get_cmdline_user_args()
	target = args[1].trim_suffix("/") + "/"
	DirAccess.make_dir_recursive_absolute(target)
	blob = FileAccess.open(target + "veri.bin", FileAccess.WRITE)
	var document: GLTFDocument = FBXDocument.new() if args[0].to_lower().ends_with("fbx") else GLTFDocument.new()
	var state: GLTFState = FBXState.new() if document is FBXDocument else GLTFState.new()
	var failed := document.append_from_file(args[0], state)
	if failed != OK:
		printerr("açılmadı: ", args[0], " ", failed)
		quit(1)
		return
	var scene := document.generate_scene(state)
	if args.size() > 2:
		root.add_child(scene)
		var player: AnimationPlayer = scene.find_children("*", "AnimationPlayer", true, false)[0]
		player.play(args[2])
		player.seek(0.0, true)
	var base := Transform3D.IDENTITY
	if args.size() > 3:
		var node: Node = scene.find_child(args[3], true, false)
		while node is Node3D:
			base = (node as Node3D).transform * base
			node = node.get_parent()
	walk(scene, base.affine_inverse(), "")
	var note := FileAccess.open(target + "parcalar.json", FileAccess.WRITE)
	note.store_string(JSON.stringify({"parcalar": parts, "malzemeler": materials}, " "))
	scene.free()
	quit(0)


func walk(node: Node, above: Transform3D, path: String):
	var place := above * (node as Node3D).transform if node is Node3D else above
	var name := path + "/" + node.name if path else String(node.name)
	if node is MeshInstance3D and node.mesh:
		for i in node.mesh.get_surface_count():
			surface(node, i, place, name)
	elif node is ImporterMeshInstance3D and node.mesh:
		for i in node.mesh.get_surface_count():
			surface(node, i, place, name)
	for child in node.get_children():
		walk(child, place, name)


func surface(node: Node, index: int, place: Transform3D, name: String):
	var arrays: Array = node.mesh.surface_get_arrays(index) if node is MeshInstance3D else node.mesh.get_surface_arrays(index)
	var material: Material = node.mesh.surface_get_material(index) if node is MeshInstance3D else node.mesh.get_surface_material(index)
	var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
	var uv: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV] if arrays[Mesh.ARRAY_TEX_UV] else PackedVector2Array()
	var faces: PackedInt32Array = arrays[Mesh.ARRAY_INDEX] if arrays[Mesh.ARRAY_INDEX] else PackedInt32Array(range(points.size()))
	if uv.is_empty():
		uv.resize(points.size())
	var turned := place.basis.inverse().transposed()
	for i in points.size():
		points[i] = place * points[i]
		normals[i] = (turned * normals[i]).normalized()
	var flip := place.basis.determinant() > 0  # Godot'da ön yüz saat yönündedir; glTF düzenine çevrilir.
	if flip:
		for i in range(0, faces.size(), 3):
			var other := faces[i + 1]
			faces[i + 1] = faces[i + 2]
			faces[i + 2] = other
	parts.append({"ad": name, "malzeme": look(material), "kose": points.size(), "ucgen": faces.size() / 3, "yer": blob.get_position()})
	blob.store_buffer(points.to_byte_array())
	blob.store_buffer(normals.to_byte_array())
	blob.store_buffer(uv.to_byte_array())
	blob.store_buffer(faces.to_byte_array())


func look(material: Material) -> String:
	var m: BaseMaterial3D = material as BaseMaterial3D if material is BaseMaterial3D else StandardMaterial3D.new()
	var name := String(m.resource_name) if m.resource_name else "adsiz_%d" % (m.get_instance_id() if material else 0)
	if name in materials:
		return name
	var note := {"renk": [m.albedo_color.r, m.albedo_color.g, m.albedo_color.b, m.albedo_color.a], "metal": m.metallic, "puruz": m.roughness,
		"olcek": [m.uv1_scale.x, m.uv1_scale.y], "kayma": [m.uv1_offset.x, m.uv1_offset.y], "saydam": m.transparency != 0, "isik": m.emission_enabled}
	var slots := {"doku_renk": m.albedo_texture, "doku_metal": m.metallic_texture, "doku_puruz": m.roughness_texture, "doku_normal": m.normal_texture, "doku_ao": m.ao_texture}
	for slot in slots:
		var texture: Texture2D = slots[slot]
		if not texture or not texture.get_image():
			continue
		if not texture in saved:
			saved[texture] = "doku_%d.png" % saved.size()
			var image := texture.get_image()
			if image.is_compressed():
				image.decompress()
			image.save_png(target + saved[texture])
		note[slot] = saved[texture]
	materials[name] = note
	return name
