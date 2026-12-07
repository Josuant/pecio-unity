# Pecio — prepara un modelo de Meshy para el juego, en Blender sin ventana (lo lanza MeshyInbox desde Unity):
#   blender -b --factory-startup -P meshy_prepare.py -- <entrada.fbx> <color.png|-> <metal.png|-> <salida.fbx>
#           <tris> <tamaño> <medida> <base> <tex> <giro> [preview.png]
# - junta todas las mallas en una y la reduce a <tris> triángulos (Decimate, conserva las UV);
# - la orienta: lo más largo en horizontal pasa a ser el frente (+Y de Blender, que Unity lee como −Z, la proa del
#   prototipo), y luego la
#   gira <giro> grados (180 si el frente quedó al revés: no se puede saber solo qué punta es la proa);
# - la escala para que <medida> («largo», «alto» o «max») mida <tamaño> metros;
# - pone el origen: «suelo» (la base en 0) o «agua» (la quilla a 0,25 m bajo el origen, para las barcas);
# - copia la textura de color y la del metal reducidas a <tex> píxeles al lado de la salida;
# - exporta el FBX sin texturas dentro (Unity las encuentra por nombre) y, si se pide, una vista previa.
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix

a = sys.argv[sys.argv.index('--') + 1:]
src, color, metal, out = a[0], a[1], a[2], a[3]
tris, size, measure, base, tex, turn = int(a[4]), float(a[5]), a[6], a[7], int(a[8]), float(a[9])
preview = a[10] if len(a) > 10 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in bpy.context.scene.objects: o.select_set(o in meshes)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1: bpy.ops.object.join()
obj = bpy.context.view_layer.objects.active
for o in list(bpy.context.scene.objects):
    if o != obj: bpy.data.objects.remove(o, do_unlink=True)
obj.parent = None
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

before = sum(len(p.vertices) - 2 for p in obj.data.polygons)
if before > tris:
    mod = obj.modifiers.new("Reducir", 'DECIMATE')
    mod.ratio = tris / before
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=mod.name)
after = sum(len(p.vertices) - 2 for p in obj.data.polygons)

def bounds():
    vs = [obj.matrix_world @ v.co for v in obj.data.vertices]
    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return lo, hi

# lo más largo en horizontal, a lo largo de Y (el frente es +Y: −Z local en Unity, como en el prototipo)
lo, hi = bounds()
if (hi.x - lo.x) > (hi.y - lo.y):
    obj.matrix_world = Matrix.Rotation(math.radians(-90), 4, 'Z') @ obj.matrix_world
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
if turn:
    obj.matrix_world = Matrix.Rotation(math.radians(turn), 4, 'Z') @ obj.matrix_world
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

lo, hi = bounds()
d = hi - lo
ref = {'largo': max(d.x, d.y), 'alto': d.z, 'max': max(d.x, d.y, d.z)}[measure]
k = size / ref if ref > 0 else 1.0
lo, hi = bounds()
c = (lo + hi) / 2
floor = -0.25 if base == 'agua' else 0.0
obj.matrix_world = Matrix.Translation((0, 0, floor)) @ Matrix.Scale(k, 4) @ Matrix.Translation((-c.x, -c.y, -lo.z)) @ obj.matrix_world
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

def shrink(path, name):
    if path == '-' or not os.path.exists(path): return None
    img = bpy.data.images.load(path)
    w, h = img.size
    if max(w, h) > tex: img.scale(min(w, tex), min(h, tex))
    dst = os.path.join(os.path.dirname(out), name)
    img.filepath_raw = dst; img.file_format = 'PNG'; img.save()
    return img

stem = os.path.splitext(os.path.basename(out))[0]
img = shrink(color, stem + '_Color.png')
shrink(metal, stem + '_Metal.png')
# un material sencillo con la textura de color (Unity lo cambia por Pecio/Model)
mat = bpy.data.materials.new(stem); mat.use_nodes = True
if img is not None:
    t = mat.node_tree.nodes.new("ShaderNodeTexImage"); t.image = img
    mat.node_tree.links.new(t.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
obj.data.materials.clear(); obj.data.materials.append(mat)
obj.name = stem; obj.data.name = stem

os.makedirs(os.path.dirname(out), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=False, path_mode='STRIP', embed_textures=False,
                         apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE')
lo, hi = bounds()
print(f"PECIO tris {before} -> {after}; medida {tuple(round(x, 3) for x in (hi - lo))}")

if preview:
    scn = bpy.context.scene
    scn.render.engine = 'BLENDER_WORKBENCH'
    scn.display.shading.light = 'STUDIO'
    scn.display.shading.color_type = 'TEXTURE'
    scn.render.resolution_x = scn.render.resolution_y = 512
    scn.render.film_transparent = True
    cam = bpy.data.cameras.new("cam"); cam.type = 'ORTHO'
    co = bpy.data.objects.new("cam", cam); scn.collection.objects.link(co); scn.camera = co
    dd = hi - lo; mid = (lo + hi) / 2
    cam.ortho_scale = dd.length * 1.05
    co.location = mid + Vector((0.58, -0.58, 0.57)) * dd.length * 2
    co.rotation_euler = (math.radians(55), 0, math.radians(45))
    # una flecha roja delante del frente (+Y), apuntando hacia fuera, para comprobar hacia dónde mira
    bpy.ops.mesh.primitive_cone_add(radius1=max(hi - lo) * 0.06, depth=max(hi - lo) * 0.15, location=(0, hi.y + max(hi - lo) * 0.12, 0), rotation=(math.radians(-90), 0, 0))
    arrow = bpy.context.object; am = bpy.data.materials.new("flecha"); am.diffuse_color = (1, 0, 0, 1); arrow.data.materials.append(am)
    scn.render.filepath = preview
    bpy.ops.render.render(write_still=True)
