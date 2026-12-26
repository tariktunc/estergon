extends SceneTree
# Taranmış duvarın düz bölümünü karşıdan çizip döşenebilir tuğla dokusunun ham resmini alır: tugla_{renk,normal}.png
const FROM := "wall_brick_modular_01"
const AREA := Rect2(0.62, 0.55, 1.6, 1.6) # Duvarın sol altından metre
func _initialize(): _run()
func _run():
	var view := SubViewport.new()
	view.size = Vector2i(1024, 1024)
	view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	view.own_world_3d = true
	root.add_child(view)
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	doc.append_from_file("res://ham/%s.glb" % FROM, state)
	var scan := doc.generate_scene(state)
	var part: MeshInstance3D = scan.find_children("*", "MeshInstance3D", true, false)[0]
	var mesh := part.mesh
	var at := Transform3D.IDENTITY # Parçanın ölçeği düğümde
	var up: Node = part
	while up != scan:
		at = up.transform * at
		up = up.get_parent()
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.transform = at
	view.add_child(node)
	var box := at * mesh.get_aabb()
	var cam := Camera3D.new()
	cam.projection = Camera3D.PROJECTION_ORTHOGONAL
	cam.size = AREA.size.x
	view.add_child(cam)
	cam.position = Vector3(box.position.x + AREA.get_center().x, box.position.y + AREA.get_center().y, 4)
	for kind in ["renk", "normal"]:
		var shader := Shader.new()
		shader.code = "shader_type spatial; render_mode unshaded; uniform sampler2D doku : %s, filter_linear_mipmap; void fragment() { %s }" % [
			"source_color" if kind == "renk" else "hint_normal", "ALBEDO = texture(doku, UV).rgb;" if kind == "renk" else
			"vec3 t = texture(doku, UV).rgb * 2.0 - 1.0; t.z = sqrt(max(0.0, 1.0 - dot(t.xy, t.xy))); vec3 n = normalize(TANGENT * t.x + BINORMAL * t.y + NORMAL * t.z); ALBEDO = pow(n * 0.5 + 0.5, vec3(2.2));"]
		var m := ShaderMaterial.new()
		m.shader = shader
		m.set_shader_parameter("doku", load("res://Varliklar/otuken/doku/%s_%s.jpg" % [FROM, kind]))
		node.material_override = m
		for f in 4: await process_frame
		await RenderingServer.frame_post_draw
		view.get_texture().get_image().save_png("res://tugla_%s.png" % kind)
	quit()
