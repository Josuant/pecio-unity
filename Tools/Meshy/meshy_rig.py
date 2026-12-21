# Pecio — prepara un personaje con esqueleto de Meshy (rigging) para Unity, en Blender sin ventana. No reduce ni junta
# mallas (rompería el esqueleto); solo deja los archivos ligeros:
#   blender -b --factory-startup -P meshy_rig.py -- model <entrada.fbx> <salida.fbx> <color.png|-> <metal.png|-> <tex>
#       el personaje sin texturas dentro (Unity encuentra <Nombre>_Color.png y _Metal.png al lado), reducidas a <tex>;
#   blender -b --factory-startup -P meshy_rig.py -- anim <entrada.fbx> <salida.fbx>
#       solo el esqueleto con su animación (caminar, correr…), sin la malla ni las texturas.
import bpy, sys, os

a = sys.argv[sys.argv.index('--') + 1:]
mode, src, out = a[0], a[1], a[2]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src, automatic_bone_orientation=False)
os.makedirs(os.path.dirname(out), exist_ok=True)

def shrink(path, name, size):
    if path == '-' or not os.path.exists(path): return
    img = bpy.data.images.load(path)
    w, h = img.size
    if max(w, h) > size: img.scale(min(w, size), min(h, size))
    img.filepath_raw = os.path.join(os.path.dirname(out), name); img.file_format = 'PNG'; img.save()

stem = os.path.splitext(os.path.basename(out))[0]
if mode == 'model':
    shrink(a[3], stem + '_Color.png', int(a[5]))
    shrink(a[4], stem + '_Metal.png', int(a[5]))
    bpy.ops.export_scene.fbx(filepath=out, path_mode='STRIP', embed_textures=False, add_leaf_bones=False,
                             bake_anim=False, apply_scale_options='FBX_SCALE_UNITS')
else:
    for o in list(bpy.context.scene.objects):
        if o.type != 'ARMATURE': bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.export_scene.fbx(filepath=out, object_types={'ARMATURE'}, add_leaf_bones=False, bake_anim=True,
                             bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
                             apply_scale_options='FBX_SCALE_UNITS')

arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
print(f"PECIO {mode}: {len(arm)} esqueleto(s), {len(arm[0].data.bones) if arm else 0} huesos, {len(meshes)} malla(s), "
      f"{sum(len(p.vertices) - 2 for m in meshes for p in m.data.polygons)} triángulos, "
      f"acciones {[x.name for x in bpy.data.actions]}")
