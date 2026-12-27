extends SceneTree
## Ağları Godot'nun kendi sadeleştiricisiyle azaltır; her ağ için kabaya giden basamaklar yazar.
##   godot --headless --path Kaynak/silah/arac --script azalt.gd -- <klasör>
## Girdi: ag.json (köşe sayısı, üçgen sayısı, düz boyalı mı), ag.bin (köşeler, normaller, üçgenler). Çıktı: basamak.json (ağ, hata, üçgen sayısı), basamak.bin.


func _initialize():
	var folder := OS.get_cmdline_user_args()[0].trim_suffix("/") + "/"
	var list: Array = JSON.parse_string(FileAccess.get_file_as_string(folder + "ag.json"))
	var data := FileAccess.open(folder + "ag.bin", FileAccess.READ)
	var out := FileAccess.open(folder + "basamak.bin", FileAccess.WRITE)
	var steps := []
	for k in list.size():
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = data.get_buffer(int(list[k][0]) * 12).to_vector3_array()
		arrays[Mesh.ARRAY_NORMAL] = data.get_buffer(int(list[k][0]) * 12).to_vector3_array()
		arrays[Mesh.ARRAY_TEX_UV] = data.get_buffer(int(list[k][0]) * 8).to_vector2_array()
		arrays[Mesh.ARRAY_INDEX] = data.get_buffer(int(list[k][1]) * 12).to_int32_array()
		var mesh := ImporterMesh.new()
		mesh.add_surface(Mesh.PRIMITIVE_TRIANGLES, arrays)
		mesh.generate_lods(70.0 if list[k][2] else 25.0, 60.0, [])  # Düz boyalı parçanın dokusu kaymaz, köşeleri daha rahat birleşir.
		for i in mesh.get_surface_lod_count(0):
			var faces: PackedInt32Array = mesh.get_surface_lod_indices(0, i)
			steps.append([k, mesh.get_surface_lod_size(0, i), faces.size() / 3])
			out.store_buffer(faces.to_byte_array())
	var note := FileAccess.open(folder + "basamak.json", FileAccess.WRITE)
	note.store_string(JSON.stringify(steps))
	quit(0)
