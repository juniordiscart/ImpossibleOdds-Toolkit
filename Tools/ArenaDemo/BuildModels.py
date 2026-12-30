"""
Builds the low-poly models of the Arena Demo and exports them as FBX files.

Run it from Blender's scripting workspace, or through the Blender MCP add-on. It works in a scene
of its own ("ArenaDemoModels"), so the open scene isn't touched. Set EXPORT_DIR to the demo's Models folder.

Conventions:
- 1 unit = 1 metre, Z up, models face -Y (Blender's front view). The FBX export turns that into
  Unity's Y up and +Z forward.
- Pivots sit on the ground (z = 0), except for projectiles, which are centred.
- Flat shading, no textures. Each material slot is named after an entry of the demo's material palette
  (Palette_*). The Unity import maps the slots onto the palette's materials by name.
"""

import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon

if "EXPORT_DIR" not in globals():
	EXPORT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Impossible Odds", "Toolkit", "Samples", "ArenaDemo", "Models")

# The palette: name -> (colour, emissive). Keep in sync with the MaterialPalette asset in Unity.
PALETTE = {
	"Palette_PlayerHull": ((0.16, 0.78, 0.72), False),
	"Palette_PlayerDark": ((0.07, 0.16, 0.2), False),
	"Palette_PlayerGlow": ((0.35, 1.0, 0.95), True),
	"Palette_Wedge": ((1.0, 0.45, 0.12), False),
	"Palette_Saucer": ((0.55, 0.32, 0.95), False),
	"Palette_Ram": ((0.78, 0.12, 0.14), False),
	"Palette_EnemyDark": ((0.1, 0.09, 0.11), False),
	"Palette_EnemyLight": ((0.92, 0.86, 0.76), False),
	"Palette_EnemyGlow": ((1.0, 0.85, 0.3), True),
	"Palette_PlayerBolt": ((1.0, 0.9, 0.35), True),
	"Palette_EnemyOrb": ((1.0, 0.25, 0.6), True),
	"Palette_FloorPanel": ((0.06, 0.07, 0.1), False),
	"Palette_FloorEdge": ((0.14, 0.16, 0.22), False),
	"Palette_Wall": ((0.24, 0.28, 0.38), False),
	"Palette_WallTrim": ((1.0, 0.72, 0.2), True),
	"Palette_Gate": ((0.18, 0.2, 0.27), False),
	"Palette_GateGlow": ((1.0, 0.28, 0.3), True),
	"Palette_Telegraph": ((1.0, 0.28, 0.3), True),
}


# ---------- Materials ----------

def get_material(name):
	material = bpy.data.materials.get(name)
	if material is None:
		material = bpy.data.materials.new(name)

	color, emissive = PALETTE[name]
	material.diffuse_color = (*color, 1.0)
	material.use_nodes = True
	bsdf = material.node_tree.nodes.get("Principled BSDF")
	if bsdf is not None:
		bsdf.inputs["Base Color"].default_value = (*color, 1.0)
		bsdf.inputs["Roughness"].default_value = 0.6
		if emissive:
			bsdf.inputs["Emission Color"].default_value = (*color, 1.0)
			bsdf.inputs["Emission Strength"].default_value = 2.0
	return material


class Builder:
	"""Collects parts in one bmesh, each part with its own material slot."""

	def __init__(self):
		self.bm = bmesh.new()
		self.slots = []

	def slot(self, material_name):
		if material_name not in self.slots:
			self.slots.append(material_name)
		return self.slots.index(material_name)

	def _tag(self, faces, material_name):
		index = self.slot(material_name)
		for face in faces:
			face.material_index = index

	def box(self, center, size, material_name, rotation=None):
		before = set(self.bm.faces)
		matrix = Matrix.Translation(Vector(center))
		if rotation is not None:
			matrix = matrix @ rotation.to_4x4()
		matrix = matrix @ Matrix.Diagonal((*size, 1.0))
		bmesh.ops.create_cube(self.bm, size=1.0, matrix=matrix)
		self._tag(set(self.bm.faces) - before, material_name)

	def cylinder(self, center, radius_bottom, radius_top, height, segments, material_name, rotation=None):
		before = set(self.bm.faces)
		matrix = Matrix.Translation(Vector(center))
		if rotation is not None:
			matrix = matrix @ rotation.to_4x4()
		bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=radius_bottom, radius2=radius_top, depth=height, matrix=matrix)
		self._tag(set(self.bm.faces) - before, material_name)

	def ico(self, center, radius, subdivisions, material_name, scale=(1.0, 1.0, 1.0)):
		before = set(self.bm.faces)
		matrix = Matrix.Translation(Vector(center)) @ Matrix.Diagonal((*scale, 1.0))
		bmesh.ops.create_icosphere(self.bm, subdivisions=subdivisions, radius=radius, matrix=matrix)
		self._tag(set(self.bm.faces) - before, material_name)

	def uv_sphere(self, center, radius, segments, rings, material_name, scale=(1.0, 1.0, 1.0)):
		before = set(self.bm.faces)
		matrix = Matrix.Translation(Vector(center)) @ Matrix.Diagonal((*scale, 1.0))
		bmesh.ops.create_uvsphere(self.bm, u_segments=segments, v_segments=rings, radius=radius, matrix=matrix)
		self._tag(set(self.bm.faces) - before, material_name)

	def hull(self, verts, faces, material_name):
		"""A closed shape from explicit vertices and faces (vertex indices, counter-clockwise from outside)."""
		bm_verts = [self.bm.verts.new(v) for v in verts]
		new_faces = [self.bm.faces.new([bm_verts[i] for i in face]) for face in faces]
		self._tag(new_faces, material_name)
		return new_faces

	def prism(self, outline, z_bottom, z_top, material_name, top_material=None):
		"""Extrudes a counter-clockwise outline (x, y) from z_bottom to z_top. The outline may be concave."""
		n = len(outline)
		verts = [(x, y, z_bottom) for x, y in outline] + [(x, y, z_top) for x, y in outline]
		# Triangulate the caps up front: a renderer splits a concave quad along either diagonal.
		triangles = tessellate_polygon([[Vector((x, y, 0.0)) for x, y in outline]])
		top_faces = []
		for a, b, c in triangles:
			if Vector(outline[b]).to_3d().cross(Vector(outline[c]).to_3d()).z + Vector(outline[a]).to_3d().cross(Vector(outline[b]).to_3d()).z + Vector(outline[c]).to_3d().cross(Vector(outline[a]).to_3d()).z < 0.0:
				a, b = b, a
			top_faces.append([n + a, n + b, n + c])
		faces = [[f[2] - n, f[1] - n, f[0] - n] for f in top_faces] + top_faces
		for i in range(n):
			j = (i + 1) % n
			faces.append([i, j, n + j, n + i])
		created = self.hull(verts, faces, material_name)
		if top_material is not None:
			self._tag(created[len(triangles):2 * len(triangles)], top_material)
		return created

	def ring(self, center, radius_outer, radius_inner, height, segments, material_name):
		cx, cy, cz = center
		verts = []
		for z in (cz, cz + height):
			for r in (radius_outer, radius_inner):
				for i in range(segments):
					a = 2.0 * math.pi * i / segments
					verts.append((cx + r * math.cos(a), cy + r * math.sin(a), z))
		s = segments
		bo, bi, to, ti = 0, s, 2 * s, 3 * s
		faces = []
		for i in range(s):
			j = (i + 1) % s
			faces.append([to + i, to + j, ti + j, ti + i])  # top
			faces.append([bo + j, bo + i, bi + i, bi + j])  # bottom
			faces.append([bo + i, bo + j, to + j, to + i])  # outer wall
			faces.append([bi + j, bi + i, ti + i, ti + j])  # inner wall
		self.hull(verts, faces, material_name)

	def to_object(self, name, collection, parent=None, location=(0.0, 0.0, 0.0)):
		mesh = bpy.data.meshes.new(name)
		self.bm.to_mesh(mesh)
		self.bm.free()
		for face in mesh.polygons:
			face.use_smooth = False
		for slot_name in self.slots:
			mesh.materials.append(get_material(slot_name))
		obj = bpy.data.objects.new(name, mesh)
		obj.location = location
		collection.objects.link(obj)
		if parent is not None:
			obj.parent = parent
		return obj


# ---------- Models (front = -Y) ----------

def player_tank(col):
	b = Builder()
	# Hull: wider at the bottom, sloped nose.
	b.hull(
		[(-0.5, -0.62, 0.2), (0.5, -0.62, 0.2), (0.5, 0.68, 0.2), (-0.5, 0.68, 0.2),
		 (-0.4, -0.3, 0.5), (0.4, -0.3, 0.5), (0.4, 0.6, 0.5), (-0.4, 0.6, 0.5)],
		[[3, 2, 1, 0], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]],
		"Palette_PlayerHull")
	# Hover pods with glow strips underneath, and rear thrusters.
	for side in (-1, 1):
		b.box((side * 0.6, 0.0, 0.26), (0.24, 1.3, 0.26), "Palette_PlayerDark")
		b.box((side * 0.6, 0.0, 0.11), (0.18, 1.1, 0.04), "Palette_PlayerGlow")
		b.cylinder((side * 0.26, 0.72, 0.36), 0.1, 0.1, 0.08, 8, "Palette_PlayerGlow", rotation=Matrix.Rotation(math.radians(90), 3, "X"))
	hull = b.to_object("PlayerTank", col)

	t = Builder()
	t.cylinder((0.0, 0.0, 0.09), 0.34, 0.26, 0.18, 6, "Palette_PlayerHull")
	t.box((0.0, -0.5, 0.09), (0.12, 0.7, 0.12), "Palette_PlayerDark")
	t.box((0.0, -0.87, 0.09), (0.16, 0.06, 0.16), "Palette_PlayerGlow")
	t.box((0.0, 0.12, 0.2), (0.22, 0.2, 0.05), "Palette_PlayerGlow")
	# The muzzle point is added in Unity: FBX doesn't bake the axis conversion into empties.
	t.to_object("Turret", col, parent=hull, location=(0.0, 0.1, 0.5))
	return hull


def wedge(col):
	b = Builder()
	outline = [(0.0, -0.62), (0.46, 0.42), (0.0, 0.2), (-0.46, 0.42)]
	b.prism(outline, 0.16, 0.42, "Palette_Wedge")
	# Raised spine.
	b.hull(
		[(0.0, -0.45, 0.42), (0.16, 0.25, 0.42), (0.0, 0.18, 0.42), (-0.16, 0.25, 0.42), (0.0, 0.05, 0.62)],
		[[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [3, 2, 1, 0]],
		"Palette_EnemyDark")
	b.box((0.0, -0.5, 0.36), (0.14, 0.08, 0.08), "Palette_EnemyGlow")
	b.prism([(x * 0.7, y * 0.7) for x, y in outline], 0.08, 0.16, "Palette_EnemyDark")
	return b.to_object("Wedge", col)


def saucer(col):
	b = Builder()
	b.uv_sphere((0.0, 0.0, 0.5), 0.62, 12, 6, "Palette_Saucer", scale=(1.0, 1.0, 0.24))
	b.cylinder((0.0, 0.0, 0.5), 0.64, 0.64, 0.04, 12, "Palette_EnemyGlow")
	b.ico((0.0, 0.0, 0.6), 0.25, 1, "Palette_EnemyLight", scale=(1.0, 1.0, 0.8))
	b.cylinder((0.0, 0.0, 0.3), 0.12, 0.25, 0.14, 8, "Palette_EnemyDark")
	return b.to_object("Saucer", col)


def ram(col):
	b = Builder()
	b.box((0.0, 0.1, 0.45), (0.95, 1.05, 0.55), "Palette_Ram")
	# Plow: a slanted plate at the front.
	b.box((0.0, -0.5, 0.42), (1.1, 0.14, 0.62), "Palette_EnemyLight", rotation=Matrix.Rotation(math.radians(-25), 3, "X"))
	for side in (-1, 1):
		b.cylinder((side * 0.36, -0.78, 0.62), 0.09, 0.0, 0.42, 6, "Palette_EnemyLight", rotation=Matrix.Rotation(math.radians(90), 3, "X"))
		b.box((side * 0.55, 0.12, 0.22), (0.2, 1.15, 0.3), "Palette_EnemyDark")
	b.box((0.0, -0.32, 0.74), (0.5, 0.08, 0.06), "Palette_EnemyGlow")
	return b.to_object("Ram", col)


def player_bolt(col):
	b = Builder()
	b.hull(
		[(0.0, -0.32, 0.0), (0.0, 0.32, 0.0), (0.08, 0.0, 0.0), (-0.08, 0.0, 0.0), (0.0, 0.0, 0.08), (0.0, 0.0, -0.08)],
		[[0, 2, 4], [2, 1, 4], [1, 3, 4], [3, 0, 4], [2, 0, 5], [1, 2, 5], [3, 1, 5], [0, 3, 5]],
		"Palette_PlayerBolt")
	return b.to_object("PlayerBolt", col)


def enemy_orb(col):
	b = Builder()
	b.ico((0.0, 0.0, 0.0), 0.2, 1, "Palette_EnemyOrb")
	return b.to_object("EnemyOrb", col)


def floor_tile(col):
	b = Builder()
	b.box((0.0, 0.0, -0.1), (4.0, 4.0, 0.2), "Palette_FloorEdge")
	b.box((0.0, 0.0, -0.09), (3.76, 3.76, 0.2), "Palette_FloorPanel")
	return b.to_object("FloorTile", col)


def wall_segment(col):
	b = Builder()
	b.box((0.0, 0.0, 0.5), (4.0, 0.5, 1.0), "Palette_Wall")
	b.box((0.0, -0.26, 0.9), (4.0, 0.04, 0.06), "Palette_WallTrim")
	b.box((0.0, 0.0, 1.03), (4.0, 0.56, 0.06), "Palette_Gate")
	return b.to_object("WallSegment", col)


def pillar(col):
	b = Builder()
	b.box((0.0, 0.0, 0.7), (1.0, 1.0, 1.4), "Palette_Wall")
	b.box((0.0, 0.0, 1.45), (1.1, 1.1, 0.1), "Palette_Gate")
	b.box((0.0, 0.0, 1.55), (0.4, 0.4, 0.1), "Palette_WallTrim")
	return b.to_object("Pillar", col)


def gate(col):
	b = Builder()
	for side in (-1, 1):
		b.box((side * 1.75, 0.0, 0.9), (0.5, 0.6, 1.8), "Palette_Gate")
		b.box((side * 1.47, -0.31, 0.9), (0.06, 0.04, 1.6), "Palette_GateGlow")
	b.box((0.0, 0.0, 1.95), (4.0, 0.6, 0.3), "Palette_Gate")
	b.box((0.0, -0.31, 1.75), (2.9, 0.04, 0.06), "Palette_GateGlow")
	return b.to_object("Gate", col)


def telegraph_ring(col):
	b = Builder()
	b.ring((0.0, 0.0, 0.0), 0.8, 0.62, 0.02, 32, "Palette_Telegraph")
	return b.to_object("TelegraphRing", col)


MODELS = [player_tank, wedge, saucer, ram, player_bolt, enemy_orb, floor_tile, wall_segment, pillar, gate, telegraph_ring]


# ---------- Build and export ----------

def build():
	scene = bpy.data.scenes.get("ArenaDemoModels")
	if scene is not None:
		for obj in list(scene.objects):
			bpy.data.objects.remove(obj, do_unlink=True)
	else:
		scene = bpy.data.scenes.new("ArenaDemoModels")

	collection = scene.collection
	roots = []
	for make in MODELS:
		root = make(collection)
		roots.append(root)
	return scene, roots


def export(scene, roots, directory):
	os.makedirs(directory, exist_ok=True)
	window = bpy.context.window_manager.windows[0]
	exported = []
	with bpy.context.temp_override(window=window, scene=scene):
		previous_scene = window.scene
		window.scene = scene
		try:
			for root in roots:
				for obj in scene.objects:
					obj.select_set(False)
				root.select_set(True)
				for child in root.children_recursive:
					child.select_set(True)
				path = os.path.join(directory, root.name + ".fbx")
				bpy.ops.export_scene.fbx(
					filepath=path,
					use_selection=True,
					object_types={"MESH"},
					apply_scale_options="FBX_SCALE_ALL",
					axis_forward="-Z",
					axis_up="Y",
					bake_space_transform=True,
					mesh_smooth_type="FACE",
					use_mesh_modifiers=True,
					add_leaf_bones=False,
					bake_anim=False,
				)
				exported.append(path)
		finally:
			window.scene = previous_scene
	return exported


scene, roots = build()
exported = export(scene, roots, EXPORT_DIR)
result = {
	"exported": exported,
	"objects": {root.name: {"faces": len(root.data.polygons), "slots": [m.name for m in root.data.materials], "children": [c.name for c in root.children_recursive]} for root in roots},
}
