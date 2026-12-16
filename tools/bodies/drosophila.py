# Builds the fly's body parts from the NeuroMechFly micro-CT model (NeLy-EPFL/flygym, Apache-2.0; Lobato-Rios et al. 2022,
# Wang-Chen et al. 2024) and writes them as one .swbody file.
#
#   blender -b -P tools/bodies/drosophila.py -- <folder with the STL files> <output .swbody>
#
# The source meshes are in metres, each in the frame of its own joint: x forward, y left, z up. They come out in
# millimetres in the simulator's frame (x right, y up, z forward), welded, smoothed and thinned to what is visible at the
# magnification the simulator allows. Only the left side exists in the source; the right side is its mirror image.
import struct
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

# part name -> (source files with the offset of each along the part, triangle budget, smoothing rounds)
PARTS = {
    "Thorax": (["c_thorax"], 1900, 1),
    "Head": (["c_head"], 1700, 1),
    "Rostrum": (["c_rostrum"], 420, 1),
    "Haustellum": (["c_haustellum"], 620, 1),
    "Abdomen1": (["c_abdomen12"], 620, 1),
    "Abdomen3": (["c_abdomen3"], 560, 1),
    "Abdomen4": (["c_abdomen4"], 560, 1),
    "Abdomen5": (["c_abdomen5"], 520, 1),
    "Abdomen6": (["c_abdomen6"], 640, 1),
    "Eye": (["l_eye"], 1200, 2),
    "Pedicel": (["l_pedicel"], 180, 0),
    "Funiculus": (["l_funiculus"], 260, 0),
    "Arista": (["l_arista"], 420, 0),
    "Haltere": (["l_haltere"], 220, 0),
    "CoxaF": (["lf_coxa"], 220, 0),
    "CoxaM": (["lm_coxa"], 180, 0),
    "CoxaH": (["lh_coxa"], 180, 0),
    "FemurF": (["lf_trochanterfemur"], 300, 0),
    "FemurM": (["lm_trochanterfemur"], 300, 0),
    "FemurH": (["lh_trochanterfemur"], 300, 0),
    "TibiaF": (["lf_tibia"], 200, 0),
    "TibiaM": (["lm_tibia"], 200, 0),
    "TibiaH": (["lh_tibia"], 200, 0),
    "TarsusF": (["lf_tarsus1", "lf_tarsus2", "lf_tarsus3", "lf_tarsus4", "lf_tarsus5"], 420, 0),
    "TarsusM": (["lm_tarsus1", "lm_tarsus2", "lm_tarsus3", "lm_tarsus4", "lm_tarsus5"], 420, 0),
    "TarsusH": (["lh_tarsus1", "lh_tarsus2", "lh_tarsus3", "lh_tarsus4", "lh_tarsus5"], 420, 0),
}
# Joint to joint along each tarsus, mm (rigging.yaml).
TARSUS = {
    "lf": [0.0, 0.225, 0.379, 0.4775, 0.5645],
    "lm": [0.0, 0.292, 0.452, 0.5431, 0.6066],
    "lh": [0.0, 0.353, 0.528, 0.6247, 0.698],
}


def read_stl(path):
    data = path.read_bytes()
    count = struct.unpack_from("<I", data, 80)[0]
    triangles = []
    for i in range(count):
        v = struct.unpack_from("<9f", data, 84 + i * 50 + 12)
        triangles.append([Vector(v[k:k + 3]) * 1000.0 for k in (0, 3, 6)])
    return triangles


def to_unity(p):
    return Vector((-p.y, p.z, p.x))


def build(name, sources, folder, budget, smooth):
    bm = bmesh.new()
    for source in sources:
        drop = 0.0
        if "tarsus" in source:
            drop = TARSUS[source[:2]][int(source[-1]) - 1]
        for triangle in read_stl(folder / f"{source}.stl"):
            corners = [bm.verts.new(to_unity(p + Vector((0.0, 0.0, -drop)))) for p in triangle]
            # The change of axes turns the winding round.
            bm.faces.new((corners[0], corners[2], corners[1]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5)
    for _ in range(smooth):
        bmesh.ops.smooth_vert(bm, verts=bm.verts, factor=0.4, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    body = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(body)
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    faces = len(mesh.polygons)
    if faces > budget:
        modifier = body.modifiers.new("thin", "DECIMATE")
        modifier.ratio = budget / faces
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    triangulate = body.modifiers.new("tri", "TRIANGULATE")
    bpy.ops.object.modifier_apply(modifier=triangulate.name)
    mesh = body.data
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    mesh.update()
    positions = [v.co.copy() for v in mesh.vertices]
    normals = [v.normal.copy() for v in mesh.vertices]
    triangles = [tuple(p.vertices) for p in mesh.polygons]
    # Blender's normals follow the right-hand rule; in the simulator's left-handed frame the stored winding is already
    # turned round, so a positive volume there means the faces look outward.
    volume = sum(positions[a].dot(positions[b].cross(positions[c])) for a, b, c in triangles) / 6.0
    bpy.data.objects.remove(body)
    return positions, normals, triangles, volume


def main():
    folder, output = (Path(p) for p in sys.argv[sys.argv.index("--") + 1:][:2])
    out = bytearray(b"SWBD")
    out += struct.pack("<I", len(PARTS))
    total = 0
    for name, (sources, budget, smooth) in PARTS.items():
        positions, normals, triangles, volume = build(name, sources, folder, budget, smooth)
        if volume < -1e-3:
            triangles = [(a, c, b) for a, b, c in triangles]
            normals = [-n for n in normals]
        encoded = name.encode()
        out += struct.pack("<B", len(encoded)) + encoded
        out += struct.pack("<II", len(positions), len(triangles))
        for p in positions:
            out += struct.pack("<3f", *p)
        for n in normals:
            out += struct.pack("<3f", *n)
        for t in triangles:
            out += struct.pack("<3H", *t)
        low = [min(p[i] for p in positions) for i in range(3)]
        high = [max(p[i] for p in positions) for i in range(3)]
        total += len(triangles)
        print(f"{name:<11} {len(positions):>5} vertices {len(triangles):>5} triangles  x {low[0]:.3f}..{high[0]:.3f}  y {low[1]:.3f}..{high[1]:.3f}  z {low[2]:.3f}..{high[2]:.3f}  volume {volume:+.5f}")
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_bytes(out)
    print(f"{total} triangles, {len(out)} bytes -> {output}")


main()
