extends SceneTree
## Varlıklar'daki her dosyanın hangi dosyalara bağlı olduğunu JSON olarak yazar; hazirla.py kullanılmayanları buradan bulur.
##   godot --headless --path . --script res://Yayin/bagimlilik.gd -- C:/.../bagimlilik.json

func _init() -> void:
	var links := {}
	var folders: Array[String] = ["res://Varliklar"]
	while not folders.is_empty():
		var folder: String = folders.pop_back()
		for name in DirAccess.get_directories_at(folder):
			folders.append(folder.path_join(name))
		for name in DirAccess.get_files_at(folder):
			var file := folder.path_join(name)
			if name.get_extension() in ["import", "uid"] or not ResourceLoader.exists(file):
				continue
			var needs: Array[String] = []
			for link in ResourceLoader.get_dependencies(file):
				var parts := link.split("::")
				var id := ResourceUID.text_to_id(parts[0]) if parts[0].begins_with("uid://") else ResourceUID.INVALID_ID
				needs.append(ResourceUID.get_id_path(id) if ResourceUID.has_id(id) else parts[-1])
			links[file.trim_prefix("res://")] = needs.map(func(path: String) -> String: return path.trim_prefix("res://"))
	FileAccess.open(OS.get_cmdline_user_args()[0], FileAccess.WRITE).store_string(JSON.stringify(links, "\t", true))
	quit()
