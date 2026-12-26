@tool
extends EditorPlugin
# LightmapGI betikten pişirilemez; bu eklenti düzenleyicideki düğmeye basar ve bitince çıkar.

const SCENE := "res://isik.tscn"

func _enter_tree():
	if OS.get_cmdline_args().has(SCENE): _run()

func _run():
	var root: Node = null
	while root == null or root.scene_file_path != SCENE:
		await get_tree().create_timer(1.0).timeout
		root = EditorInterface.get_edited_scene_root()
	while EditorInterface.get_resource_filesystem().is_scanning(): await get_tree().create_timer(1.0).timeout
	await get_tree().create_timer(3.0).timeout
	var light: LightmapGI = root.get_node("Isik")
	var select := EditorInterface.get_selection()
	select.clear()
	select.add_node(light)
	EditorInterface.edit_node(light)
	await get_tree().create_timer(1.0).timeout
	var label := TranslationServer.get_or_add_domain("godot.editor").translate("Bake Lightmaps")
	for button: Button in EditorInterface.get_base_control().find_children("*", "Button", true, false):
		if button.text not in ["Bake Lightmaps", label] or not button.is_visible_in_tree(): continue
		var start := Time.get_ticks_msec()
		button.pressed.emit() # Pişirme bitene kadar dönmez.
		print("Işık pişti: %d ağ, %d sn" % [light.light_data.get_user_count(), (Time.get_ticks_msec() - start) / 1000])
		break
	get_tree().quit()
