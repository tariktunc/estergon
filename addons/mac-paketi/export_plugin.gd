@tool
extends EditorExportPlugin
## Estergon.app imzalandıktan sonra içine dosya konursa imza bozulur ve macOS "hasarlı" der.
## Bu yüzden yan dosyalar imzadan önce, dışa aktarma sırasında eklenir.

## Buradaki her dosya (epic.cfg, varlik_*.pck, Lisanslar.txt) Estergon.app/Contents/Resources içine girer.
const SIDE_FILES := "res://Dagitim/mac-ek"
const HERE := "res://addons/mac-paketi"


func _get_name() -> String:
	return "Mac paketi"


func _export_begin(features: PackedStringArray, _is_debug: bool, _path: String, _flags: int) -> void:
	if not features.has("macos"):
		return
	for language: String in ["tr", "en"]:
		add_shared_object("%s/%s.lproj/InfoPlist.strings" % [HERE, language], [], "Contents/Resources/%s.lproj" % language)
	if DirAccess.dir_exists_absolute(SIDE_FILES):
		for file: String in DirAccess.get_files_at(SIDE_FILES):
			add_shared_object(SIDE_FILES.path_join(file), [], "Contents/Resources")
	else:
		push_warning("%s yok: Mac paketine epic.cfg ve varlik paketleri konmadi." % SIDE_FILES)
