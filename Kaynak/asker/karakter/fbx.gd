extends SceneTree
# FBX karakteri GLB'ye çevirir (kaplamalar alınmaz; yap.py onları tablodan bulur).
# godot --headless --path <boş klasör> --script fbx.gd -- <giriş.fbx> <çıkış.glb>

func _init() -> void:
	var a := OS.get_cmdline_user_args()
	var oku := FBXDocument.new()
	var durum := FBXState.new()
	var e := oku.append_from_file(a[0], durum)
	if e != OK:
		printerr("okunamadı ", e)
		quit(1)
		return
	var kok := oku.generate_scene(durum)
	for d in kok.find_children("*", "", true, false):
		var ag: ImporterMesh = d.mesh if d is ImporterMeshInstance3D else null
		if ag == null: continue
		for s in ag.get_surface_count():
			var m := ag.get_surface_material(s)
			var ad: String = m.resource_name if m else "-"
			var bos := StandardMaterial3D.new()
			bos.resource_name = ad
			ag.set_surface_material(s, bos)
			var w = ag.get_surface_arrays(s)[Mesh.ARRAY_WEIGHTS]
			print(d.name, " | ", ad, " | üçgen ", ag.get_surface_arrays(s)[Mesh.ARRAY_INDEX].size() / 3, " | ağırlık/köşe ", (w.size() / ag.get_surface_arrays(s)[Mesh.ARRAY_VERTEX].size()) if w else 0)
	var yaz := GLTFDocument.new()
	var cikti := GLTFState.new()
	yaz.append_from_scene(kok, cikti)
	print("yazıldı ", yaz.write_to_filesystem(cikti, a[1]))
	quit()
