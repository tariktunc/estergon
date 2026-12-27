extends SceneTree
# Her dosyanın iskeletini ve her karede kemiklerin genel pozunu yazar.
func _init():
	var out := FileAccess.open("res://hareket.json", FileAccess.WRITE)
	var all := {}
	for name in DirAccess.get_files_at("res://fbx"):
		if not (name.ends_with(".fbx") or name.ends_with(".glb")): continue
		var scene: Node = load("res://fbx/" + name).instantiate()
		var info := {"scene": tree(scene, 0)}
		var sk: Skeleton3D = null
		for n in scene.find_children("*", "Skeleton3D", true, false): sk = n; break
		if sk == null and name.find("Model") < 0 and name.find("Rifle.") < 0: print("iskelet yok ", name)
		if sk:
			var bones := []
			for b in sk.get_bone_count(): bones.append([sk.get_bone_name(b), sk.get_bone_parent(b), xf(sk.get_bone_global_rest(b))])
			info["bones"] = bones
			var place := Transform3D.IDENTITY
			var up: Node = sk
			while up is Node3D: place = up.transform * place; up = up.get_parent()
			info["place"] = xf(place)
			var clips := {}
			for p: AnimationPlayer in scene.find_children("*", "AnimationPlayer", true, false):
				for a in p.get_animation_list():
					var an := p.get_animation(a)
					var frames := []
					var count := int(round(an.length * 30.0)) + 1
					for f in count:
						sk.reset_bone_poses()
						var t: float = min(f / 30.0, an.length)
						for k in an.get_track_count():
							var b := sk.find_bone(an.track_get_path(k).get_concatenated_subnames())
							if b < 0: continue
							match an.track_get_type(k):
								Animation.TYPE_POSITION_3D: sk.set_bone_pose_position(b, an.position_track_interpolate(k, t))
								Animation.TYPE_ROTATION_3D: sk.set_bone_pose_rotation(b, an.rotation_track_interpolate(k, t))
								Animation.TYPE_SCALE_3D: sk.set_bone_pose_scale(b, an.scale_track_interpolate(k, t))
						var row := []
						var gl := []
						for b in sk.get_bone_count():
							var lo := sk.get_bone_pose(b)
							gl.append(gl[sk.get_bone_parent(b)] * lo if sk.get_bone_parent(b) >= 0 else lo)
							row.append(xf(gl[b]))
						frames.append(row)
					clips[a] = {"length": an.length, "loop": an.loop_mode, "frames": frames}
			info["clips"] = clips
		all[name] = info
		print(name, " ", sk.get_bone_count() if sk else 0, " ", info.get("clips", {}).keys().size())
		scene.free()
	out.store_string(JSON.stringify(all))
	out.close()
	quit()
func tree(n: Node, d: int) -> String:
	var s := " ".repeat(d) + n.name + ":" + n.get_class() + ((" " + str(n.transform)) if n is Node3D else "") + "\n"
	if d < 4: for c in n.get_children(): s += tree(c, d + 1)
	return s
func xf(t: Transform3D) -> Array:
	var q := t.basis.orthonormalized().get_rotation_quaternion()
	var r := func(v): return snapped(v, 0.000001)
	return [r.call(q.x), r.call(q.y), r.call(q.z), r.call(q.w), r.call(t.origin.x), r.call(t.origin.y), r.call(t.origin.z)]
