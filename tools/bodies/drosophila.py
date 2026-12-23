# Builds the bodies of the two sexes of the fly from the anatomical model of flybody (TuragaLab/flybody, Apache-2.0;
# Vaxenburg et al. 2025, Nature), which was made from confocal stacks of a female, and writes each as a .swbody file.
#
#   blender -b <drosophila.blend> -P tools/bodies/drosophila.py -- <female|male> <output .swbody> [preview .blend]
#
# The map of the wing's veins, the same for both, is written beside it as DrosophilaWing.png.
#
# The source stands in a natural posture, 1 unit = 1 mm, head toward -X, left toward -Y, up +Z. It comes out in the
# simulator's frame (x right, y up, z forward) with the middle of the thorax at the origin, as one skin in that posture
# with the number of its part in every vertex, and the frame of every part, so that the parts can be posed.
#
# What the source does not have is added here from the literature: the dark bands of the back plates, the fine hairs of
# abdomen and legs, and the male (Bryant 1994; Kopp 2011; Rice et al. 2019): a narrower and shorter abdomen whose last
# two plates are black, the rounded genital arch in place of the ovipositor, and the sex comb on each foreleg.
#
# A vertex carries: colour red = dark pigment, green = thin pale cuticle, blue = its part, alpha = its share in that part
# (the rest belongs to the part before); uv = for cuticle, how far inside a dark band and inside pale skin it lies
# (in the width of the edge, so that the edge is drawn sharp per pixel); for the eye, its place in the lattice of facets.
import math
import random
import struct
import sys
import zlib
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import interpolate_bezier
from mathutils.interpolate import poly_3d_calc
from mathutils.kdtree import KDTree

ORIGIN = Vector((-0.08, 0.0, 1.17))
LEGS = [("T1", "left"), ("T2", "left"), ("T3", "left"), ("T1", "right"), ("T2", "right"), ("T3", "right")]
LEG_PARTS = ["Coxa", "Femur", "Tibia", "Tarsus", "Toes"]
CENTRAL = ["AntennaL", "AntennaR", "Head", "Rostrum", "Haustellum", "LabellumL", "LabellumR", "Thorax"] + \
          [f"Abdomen{k}" for k in range(1, 9)] + ["HaltereL", "HaltereR"]
PARTS = CENTRAL + [f"{p}{i}" for i in range(6) for p in LEG_PARTS]
# Ommatidia of an eye of the wild type; the source draws more of them than the animal has.
FACETS = 760
NONE = (-9.0, -9.0)
EDGE = 0.011

arguments = sys.argv[sys.argv.index("--") + 1:]
MALE = arguments[0] == "male"
OUT = Path(arguments[1])
PREVIEW = Path(arguments[2]) if len(arguments) > 2 else None
dice = random.Random(7)


# ---------------------------------------------------------------------------------------------- reading the source

def joint(bone):
    armature = bpy.data.objects["Armature"]
    return armature.matrix_world @ armature.data.bones[bone].head_local


def surface(name, materials=None):
    """The faces of an object that have one of the materials, as a bmesh in the frame of the world."""
    source = bpy.data.objects[name]
    mesh = bmesh.new()
    mesh.from_mesh(source.data)
    mesh.transform(source.matrix_world)
    if materials:
        wanted = {i for i, m in enumerate(source.data.materials) if m and m.name in materials}
        bmesh.ops.delete(mesh, geom=[f for f in mesh.faces if f.material_index not in wanted], context="FACES")
    bmesh.ops.delete(mesh, geom=[v for v in mesh.verts if not v.link_faces], context="VERTS")
    return mesh


def material_of(name, wanted):
    return {i for i, m in enumerate(bpy.data.objects[name].data.materials) if m and m.name == wanted}


def islands(mesh):
    seen, found = set(), []
    for start in mesh.verts:
        if start.index in seen:
            continue
        stack, island = [start], []
        seen.add(start.index)
        while stack:
            v = stack.pop()
            island.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w.index not in seen:
                    seen.add(w.index)
                    stack.append(w)
        found.append(island)
    return found


def thinned(mesh, triangles, symmetric=False):
    """Fewer triangles for the same shape: positions from the decimator, normals from the full surface."""
    count = sum(len(f.verts) - 2 for f in mesh.faces)
    full = BVHTree.FromBMesh(mesh)
    mesh.verts.ensure_lookup_table()
    mesh.faces.ensure_lookup_table()
    mesh.normal_update()
    data = bpy.data.meshes.new("work")
    mesh.to_mesh(data)
    work = bpy.data.objects.new("work", data)
    bpy.context.scene.collection.objects.link(work)
    less = work.modifiers.new("less", "DECIMATE")
    less.ratio = min(1.0, triangles / count)
    less.use_collapse_triangulate = True
    if symmetric:
        less.use_symmetry = True
        less.symmetry_axis = "Y"
    result = work.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    positions = [v.co.copy() for v in result.vertices]
    own = [v.normal.copy() for v in result.vertices]
    faces = [tuple(p.vertices) for p in result.polygons]
    normals = []
    for p, n in zip(positions, own):
        at, _, face, _ = full.find_nearest(p)
        corners = mesh.faces[face].verts
        shares = poly_3d_calc([c.co for c in corners], at)
        smooth = sum((c.normal * s for c, s in zip(corners, shares)), Vector())
        normals.append(smooth.normalized() if smooth.length > 1e-6 and smooth.dot(n) > 0.2 else n)
    bpy.data.objects.remove(work)
    bpy.data.meshes.remove(data)
    triangles_out = []
    for f in faces:
        triangles_out += [(f[0], f[k], f[k + 1]) for k in range(1, len(f) - 1)]
    return positions, eased(normals, triangles_out), triangles_out, full


def eased(normals, triangles, rounds=3):
    """The grain of the scan would show as facets in a highlight: each normal goes toward those beside it, but not over an
    edge of the body."""
    beside = [set() for _ in normals]
    for a, b, c in triangles:
        beside[a] |= {b, c}
        beside[b] |= {a, c}
        beside[c] |= {a, b}
    for _ in range(rounds):
        before = normals
        normals = []
        for n, around in zip(before, beside):
            total = sum((before[k] for k in around if before[k].dot(n) > 0.8), Vector())
            normals.append((n + total * (1.0 / max(1, len(around)))).normalized())
    return normals


# --------------------------------------------------------------------------------------------------- the skin made

class Skin:
    def __init__(self):
        self.positions, self.normals, self.colours, self.uvs, self.triangles = [], [], [], [], []

    def add(self, positions, normals, triangles, part, paint=None, mark=None, share=None):
        first = len(self.positions)
        for i, (p, n) in enumerate(zip(positions, normals)):
            dark, pale = paint(p, n) if paint else (0.0, 0.0)
            self.positions.append(p)
            self.normals.append(n)
            self.colours.append((dark, pale, PARTS.index(part) / 255.0, share(p) if share else 1.0))
            self.uvs.append(mark(p, n) if mark else NONE)
        self.triangles += [(a + first, b + first, c + first) for a, b, c in triangles]

    def hair(self, path, width, part, sides=3, dark=1.0, share=None):
        """A curved bristle: a tube along the path that thins to its tip."""
        first = len(self.positions)
        count = len(path)
        side = None
        for i, p in enumerate(path[:-1]):
            along = (path[min(i + 1, count - 1)] - path[max(i - 1, 0)]).normalized()
            side = along.orthogonal().normalized() if side is None else (side - along * side.dot(along)).normalized()
            up = along.cross(side)
            radius = 0.5 * width * (1.0 - 0.72 * i / (count - 1)) if i else 0.5 * width
            for k in range(sides):
                a = 2 * math.pi * k / sides
                out = side * math.cos(a) + up * math.sin(a)
                self._hair_vertex(p + out * radius, out, part, dark, share)
        tip = path[-1]
        self._hair_vertex(tip, (path[-1] - path[-2]).normalized(), part, dark, share)
        last = len(self.positions) - 1
        for i in range(count - 2):
            for k in range(sides):
                a, b = first + i * sides + k, first + i * sides + (k + 1) % sides
                self.triangles += [(a, b, b + sides), (a, b + sides, a + sides)]
        for k in range(sides):
            self.triangles.append((first + (count - 2) * sides + k, first + (count - 2) * sides + (k + 1) % sides, last))

    def _hair_vertex(self, p, n, part, dark, share):
        self.positions.append(p)
        self.normals.append(n)
        self.colours.append((dark, 0.0, PARTS.index(part) / 255.0, share(p) if share else 1.0))
        self.uvs.append(NONE)


class Body:
    """Everything that is drawn of the animal, near and from afar."""

    def __init__(self):
        self.near, self.far, self.eyes, self.far_eyes = Skin(), Skin(), Skin(), Skin()

    def cover(self, mesh, part, near, far, symmetric=False, paint=None, mark=None, share=None, bend=None):
        for skin, triangles in ((self.near, near), (self.far, far)):
            positions, normals, faces, _ = thinned(mesh, triangles, symmetric)
            colours = [paint(p, n) if paint else (0.0, 0.0) for p, n in zip(positions, normals)]
            marks = [mark(p, n) if mark else NONE for p, n in zip(positions, normals)]
            shares = [share(p) if share else 1.0 for p in positions]
            if bend:
                positions, normals = bent(positions, normals, bend)
            first = len(skin.positions)
            skin.positions += positions
            skin.normals += normals
            skin.colours += [(c[0], c[1], PARTS.index(part) / 255.0, s) for c, s in zip(colours, shares)]
            skin.uvs += marks
            skin.triangles += [(a + first, b + first, c + first) for a, b, c in faces]


def bent(positions, normals, bend):
    """Positions moved by a smooth map, and the normals turned with it."""
    moved, turned = [], []
    e = 2e-3
    for p, n in zip(positions, normals):
        q = bend(p)
        across = n.orthogonal().normalized()
        other = n.cross(across)
        m = (bend(p + across * e) - q).cross(bend(p + other * e) - q)
        moved.append(q)
        turned.append(m.normalized() if m.length > 1e-12 else n)
    return moved, turned


# ---------------------------------------------------------------------------------------------------------- bristles

def strands(mesh, skin_tree):
    """The middle line, root first, and the width at the root of every bristle of a mesh of separate tubes."""
    lines = []
    for island in islands(mesh):
        points = np.array([v.co[:] for v in island])
        centre = points.mean(0)
        axis = np.linalg.svd(points - centre, full_matrices=False)[2][0]
        along = (points - centre) @ axis
        ends = [Vector(points[along <= np.quantile(along, 0.08)].mean(0)), Vector(points[along >= np.quantile(along, 0.92)].mean(0))]
        reach = [skin_tree.find_nearest(e)[3] for e in ends]
        if reach[0] > reach[1]:
            along, axis = -along, -axis
        low, high = along.min(), along.max()
        steps = 5
        line, widths = [], []
        for i in range(steps):
            near = np.abs((along - low) / (high - low) - i / (steps - 1)) <= 0.5 / (steps - 1)
            ring = points[near] if near.sum() >= 3 else points[np.argsort(np.abs((along - low) / (high - low) - i / (steps - 1)))[:3]]
            middle = ring.mean(0)
            line.append(Vector(middle))
            off = ring - middle
            widths.append(2.0 * np.linalg.norm(off - np.outer(off @ axis, axis), axis=1).mean())
        # The rings at the two ends average half a step inward: put them back out.
        line[0] = line[0] + (line[0] - line[1]) * 0.35
        line[-1] = Vector(points[np.argmax(along)])
        lines.append((line, max(widths[0], widths[1])))
    return lines


def curve(root, away, along, length, lift=0.5, steps=4):
    """A bristle that leaves the skin and bends over along it."""
    start = (along * (1.0 - lift) + away * lift).normalized()
    over = (along * 0.96 + away * 0.10).normalized()
    a, b = root + start * length * 0.36, root + start * length * 0.42 + over * length * 0.28
    end = root + start * length * 0.45 + over * length * 0.55
    return interpolate_bezier(root - away * 0.004, a, b, end, steps)


# ------------------------------------------------------------------------------------------------------------- parts

def head(body):
    capsule = surface("head", {"body"})
    tree = BVHTree.FromBMesh(capsule)
    body.cover(capsule, "Head", 3600, 700, True, lambda p, n: (0.10 * max(0.0, n.z), 0.25 * min(1.0, max(0.0, (-0.95 - p.x) / 0.12))))
    ocelli = surface("head", {"ocelli"})
    body.cover(ocelli, "Head", 150, 24, False, lambda p, n: (0.55, 0.0))
    for line, width in strands(surface("head", {"black"}), tree):
        body.near.hair(line, width, "Head", 4)
        if width > 0.009:
            body.far.hair([line[0], line[2], line[4]], width, "Head")


def eyes(body):
    lenses = surface("head", {"red"})
    capsule = BVHTree.FromBMesh(surface("head", {"body"}))
    for side in (-1, 1):
        hexagons = [f for f in lenses.faces if len(f.verts) == 6 and f.calc_center_median().y * side > 0]
        centres = [f.calc_center_median() for f in hexagons]
        normals = [f.normal.copy() for f in hexagons]
        tree = KDTree(len(centres))
        for i, c in enumerate(centres):
            tree.insert(c, i)
        tree.balance()
        place = lattice(centres, normals, tree)
        scale = math.sqrt(FACETS / len(place))
        taken = {cell: i for i, cell in place.items()}
        order = {i: k for k, i in enumerate(place)}
        faces = []
        for (q, r), i in taken.items():
            for step in (((1, 0), (0, 1)), ((1, -1), (1, 0))):
                b, c = (taken.get((q + s[0], r + s[1])) for s in step)
                if b is not None and c is not None:
                    turn = (centres[b] - centres[i]).cross(centres[c] - centres[i]).dot(normals[i]) > 0
                    faces.append((order[i], order[b], order[c]) if turn else (order[i], order[c], order[b]))
        points = [centres[i].copy() for i in place]
        cells = [Vector(place[i]) for i in place]
        points, cells, faces = rimmed(points, cells, faces, capsule)
        mesh = bmesh.new()
        for p in points:
            mesh.verts.new(p)
        mesh.verts.ensure_lookup_table()
        for f in faces:
            mesh.faces.new([mesh.verts[i] for i in f])
        mesh.verts.index_update()
        # The lattice is smooth where the lenses are not: a round or two takes the last unevenness out.
        for _ in range(3):
            bmesh.ops.smooth_vert(mesh, verts=[v for v in mesh.verts if not v.is_boundary], factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
        mesh.normal_update()
        mesh.faces.ensure_lookup_table()
        dome = BVHTree.FromBMesh(mesh)

        def facet(p, n):
            at, _, face, _ = dome.find_nearest(p)
            corners = mesh.faces[face].verts
            shares = poly_3d_calc([c.co for c in corners], at)
            return tuple(sum((cells[c.index] * w for c, w in zip(corners, shares)), Vector((0, 0))) * scale)

        for skin, triangles in ((body.eyes, 1100), (body.far_eyes, 150)):
            positions, smooth, thin, _ = thinned(mesh, triangles)
            skin.add(positions, smooth, thin, "Head", None, facet)


def lattice(centres, normals, tree):
    """Whole-number axes of a hexagonal lattice for every lens, spreading out from the middle of the eye."""
    middle = sum(centres, Vector()) / len(centres)
    start = tree.find(middle)[1]
    first = centres[tree.find_n(centres[start], 2)[1][1]] - centres[start]
    place = {start: (0, 0)}
    axis = {start: first.normalized()}
    steps = [(1, 0), (0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1)]
    queue, at = [start], 0
    while at < len(queue):
        i = queue[at]
        at += 1
        n = normals[i]
        x = (axis[i] - n * axis[i].dot(n)).normalized()
        y = n.cross(x)
        for c, j, d in tree.find_n(centres[i], 7)[1:]:
            if d > 0.026:
                continue
            off = centres[j] - centres[i]
            turn = math.atan2(off.dot(y), off.dot(x)) / (math.pi / 3)
            k = round(turn)
            if abs(turn - k) > 0.36 or j in place:
                continue
            q, r = steps[k % 6]
            place[j] = (place[i][0] + q, place[i][1] + r)
            back = off.normalized()
            m = normals[j]
            a = -(k % 6) * math.pi / 3
            flat = (back - m * back.dot(m)).normalized()
            axis[j] = flat * math.cos(a) + m.cross(flat) * math.sin(a)
            queue.append(j)
    return place


def rimmed(points, cells, faces, capsule):
    """One more row around the edge, sunk under the skin of the head, so that no gap opens between eye and head."""
    edges = {}
    for f in faces:
        for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])):
            edges[(a, b)] = f
    border = [(a, b) for a, b in edges if (b, a) not in edges]
    around = {}
    for a, _ in border:
        near = cells[a]
        inner = [c for f in faces if a in f for c in f if c != a]
        inside = sum((points[c] for c in inner), Vector()) / len(inner)
        inside_cell = sum((cells[c] for c in inner), Vector((0, 0))) / len(inner)
        step = points[a] - inside
        around[a] = len(points)
        skin, outward, _, _ = capsule.find_nearest(points[a] + step.normalized() * 0.024)
        points.append(skin - outward * 0.016)
        cells.append(near + (near - inside_cell) * (0.024 / max(step.length, 1e-6)))
    for a, b in border:
        faces += [(b, a, around[a]), (b, around[a], around[b])]
    return points, cells, faces


def antennae(body):
    for side, part in (("left", "AntennaL"), ("right", "AntennaR")):
        whole = surface(f"antenna_{side}", {"body"})
        tree = BVHTree.FromBMesh(whole)
        root = joint(f"antenna_{side}")

        # The third segment is darker than the second; the feathered bristle on it is dark brown.
        def paint(p, n):
            return (0.75 if abs(p.y) > 0.17 else 0.22 * min(1.0, max(0.0, (root.z - 0.05 - p.z) / 0.03)), 0.12)

        body.cover(whole, part, 1500, 160, False, paint)
        for line, width in strands(surface(f"antenna_{side}", {"black"}), tree):
            body.near.hair(line, width, part, 4)


def thorax(body):
    trunk = surface("thorax", {"body"})
    tree = BVHTree.FromBMesh(trunk)

    # A faint darker trident down the back; flanks and underside paler.
    def paint(p, n):
        across = abs(p.y)
        line = max(math.exp(-((across - m) / w) ** 2) for m, w in ((0.0, 0.045), (0.16, 0.035)))
        fore = min(1.0, max(0.0, (0.38 - p.x) / 0.25))
        return (0.16 * line * fore * max(0.0, n.z), 0.35 * max(0.0, min(1.0, -n.z * 0.9 + 0.1)))

    body.cover(trunk, "Thorax", 5200, 1300, True, paint)
    for line, width in strands(surface("thorax", {"black"}), tree):
        large = (line[-1] - line[0]).length > 0.16
        body.near.hair(line, width if large else width * 0.72, "Thorax", 4 if large else 3)
        if large:
            body.far.hair([line[0], line[2], line[4]], width, "Thorax")
    for side, part in (("left", "HaltereL"), ("right", "HaltereR")):
        knob = surface(f"haltere_{side}")
        for _ in range(5):
            bmesh.ops.smooth_vert(knob, verts=knob.verts, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
        body.cover(knob, part, 420, 80, False, lambda p, n: (0.0, 1.0))


def proboscis(body):
    root, elbow, tip = joint("rostrum"), joint("haustellum"), joint("labrum_left")
    rostrum = surface("rostrum", {"body"})
    tree = BVHTree.FromBMesh(rostrum)
    along = (elbow - root).normalized()
    length = (elbow - root).length
    # The hind rim of the mouth.
    rim = Vector((-0.695, 0.0, 0.845))

    def smooth(t):
        t = min(1.0, max(0.0, t))
        return t * t * (3 - 2 * t)

    # The rostrum is a stiff plate in front, with the palps, and soft skin behind that is fast to the rim of the mouth and
    # is drawn out when the plate swings down.
    def share(p):
        way = (p - root).dot(along) / length
        plate = smooth((root.z - 0.045 - p.z) / 0.045) * smooth((way + 0.2) / 0.35)
        return max(plate, smooth((way - 0.66) / 0.2))

    # What lies folded inside the mouth is that soft skin: it starts at the rim.
    for v in rostrum.verts:
        inside = 1.0 - share(v.co)
        if inside > 0.0 and v.co.x > rim.x - 0.16:
            v.co = v.co.lerp(Vector((rim.x, max(-0.11, min(0.11, v.co.y)), rim.z)), inside * smooth((v.co.x - rim.x + 0.16) / 0.12))
    rostrum.normal_update()

    body.cover(rostrum, "Rostrum", 1900, 260, True, lambda p, n: (0.0, 0.45), None, share)
    for line, width in strands(surface("rostrum", {"bristle-brown"}), tree):
        body.near.hair(line, width, "Rostrum", 3, 1.0, share)
    lower = surface("haustellum", {"body"})
    tree = BVHTree.FromBMesh(lower)

    def hinge(p):
        t = min(1.0, max(0.0, 0.5 + (p - elbow).dot((tip - elbow).normalized()) / 0.09))
        return t * t * (3 - 2 * t)

    body.cover(lower, "Haustellum", 1100, 160, True, lambda p, n: (0.06, 0.5), None, hinge)
    for line, width in strands(surface("haustellum", {"black"}), tree):
        body.near.hair(line, width, "Haustellum")
    for side, part in (("left", "LabellumL"), ("right", "LabellumR")):
        lobe = surface(f"labrum_{side}")
        body.cover(lobe, part, 760, 120, False, lambda p, n: (0.0, 0.7))
        taste_hairs(body, lobe, elbow, tip, part, -1.0 if side == "left" else 1.0)


def taste_hairs(body, lobe, elbow, tip, part, side):
    """The thirty-one taste bristles on the outer face of each lobe, in rows, longer toward its rim."""
    tree = BVHTree.FromBMesh(lobe)
    forward = (tip - elbow).normalized()
    middle = sum((v.co for v in lobe.verts), Vector()) / len(lobe.verts)
    down = Vector((0.0, 1.0, 0.0)).cross(forward).normalized()
    size = max((v.co - middle).length for v in lobe.verts)
    for row, count in enumerate((11, 11, 9)):
        for k in range(count):
            angle = math.radians(-118 + 236 * (k + 0.5 * (row % 2)) / (count - 1) + dice.uniform(-4, 4))
            lean = 0.30 + 0.32 * row
            out = (forward * math.cos(angle) + down * math.sin(angle)) * math.cos(lean) + Vector((0.0, side, 0.0)) * math.sin(lean)
            hit = tree.ray_cast(middle + out * size * 2, -out, size * 3)
            if hit[0] is None or hit[1].y * side < 0.05:
                continue
            body.near.hair(curve(hit[0], hit[1], forward, (0.062, 0.050, 0.040)[row] * dice.uniform(0.9, 1.1), 0.35, 3), 0.0034, part)


class Abdomen:
    """The chain of the abdominal segments, and how the male's differs from the female's it is made from."""

    # Length and width of each segment of the male as a share of the female's, and how far it is turned under, degrees.
    LENGTH = [1.0, 0.96, 0.90, 0.88, 0.90, 0.92, 0.60, 0.50]
    WIDTH = [0.95, 0.90, 0.86, 0.85, 0.87, 0.92, 0.86, 0.60, 0.42]
    UNDER = [0.0, 0.0, 0.0, 0.0, 0.0, 6.0, 14.0, 0.0]

    def __init__(self):
        self.source = [joint(f"abdomen_{k}") for k in range(1, 9)] + [joint("abdomen_end") + Vector((0.10, 0.0, -0.15))]
        for p in self.source:
            p.y = 0.0
        self.joints = [p.copy() for p in self.source]
        self.turns = [Matrix.Identity(3) for _ in range(8)]
        if MALE:
            turn = Matrix.Identity(3)
            for k in range(8):
                turn = turn @ Matrix.Rotation(math.radians(self.UNDER[k]), 3, "Y")
                self.turns[k] = turn.copy()
                self.joints[k + 1] = self.joints[k] + turn @ (self.source[k + 1] - self.source[k]) * self.LENGTH[k]

    def bend(self, k):
        """The map from the female's segment k (from 0) to this animal's, or none."""
        if not MALE:
            return None
        a, b = self.source[k], self.source[k + 1]
        axis = (b - a).normalized()
        length = (b - a).length

        def moved(p):
            off = p - a
            t = off.dot(axis) / length
            wide = self.WIDTH[k] + (self.WIDTH[k + 1] - self.WIDTH[k]) * min(1.6, max(-0.8, t))
            return self.joints[k] + self.turns[k] @ (axis * (t * length * self.LENGTH[k]) + (off - axis * off.dot(axis)) * wide)

        return moved


def abdomen(body, chain):
    # Width of the dark band at the hind edge of each back plate, mm: none on the first, widening backwards.
    bands = [0.0, 0.040, 0.062, 0.074, 0.088, 0.105, 0.150, 0.0]
    rows = {1: (0.55, 0.9), 2: (0.42, 0.66, 0.92), 3: (0.42, 0.66, 0.92), 4: (0.42, 0.66, 0.92), 5: (0.42, 0.66, 0.92), 6: (0.5, 0.88)}
    for k in range(6 if MALE else 8):
        name, part = f"abdomen_{k + 1}", f"Abdomen{k + 1}"
        whole = surface(name)
        whole.faces.ensure_lookup_table()
        tree = BVHTree.FromBMesh(whole)
        back = material_of(name, "body")
        a, b = chain.source[k], chain.source[k + 1]
        axis = (b - a).normalized()
        up = Vector((0, 0, 1))
        up = (up - axis * up.dot(axis)).normalized()
        side = axis.cross(up)
        seam = KDTree(max(1, sum(1 for e in whole.edges if len({f.material_index in back for f in e.link_faces}) == 2) * 3))
        count = 0
        for e in whole.edges:
            if len({f.material_index in back for f in e.link_faces}) == 2:
                for t in (0.0, 0.5, 1.0):
                    seam.insert(e.verts[0].co.lerp(e.verts[1].co, t), count)
                    count += 1
        seam.balance()
        # The hind edge of the back plate in every direction around the axis.
        sectors = 24
        edge = [None] * sectors
        for f in whole.faces:
            if f.material_index in back:
                for v in f.verts:
                    off = v.co - a
                    s = int((math.atan2(off.dot(side), off.dot(up)) / (2 * math.pi) + 0.5) * sectors) % sectors
                    reach = off.dot(axis)
                    edge[s] = reach if edge[s] is None else max(edge[s], reach)

        plated = [e is not None for e in edge]
        while any(e is None for e in edge) and any(plated):
            edge = [e if e is not None else next((edge[(s + d) % sectors] for d in (-1, 1) if edge[(s + d) % sectors] is not None), None) for s, e in enumerate(edge)]

        def hind(angle):
            x = (angle / (2 * math.pi) + 0.5) * sectors - 0.5
            i = math.floor(x)
            return edge[i % sectors] + (edge[(i + 1) % sectors] - edge[i % sectors]) * (x - i) if any(plated) else (b - a).length

        # Both are true distances, not cut off, so that the edges come out straight between the corners of the mesh.
        def mark(p, n, k=k):
            on_back = whole.faces[tree.find_nearest(p)[2]].material_index in back
            pale = (seam.find(p)[2] / EDGE if count else 9.0) * (-1.0 if on_back else 1.0)
            if k == 0 or k == 7:
                return (-9.0, pale)
            off = p - a
            angle = math.atan2(off.dot(side), off.dot(up))
            # Widest on the midline of the back and thinning down the flanks.
            wide = (1.0 + 0.55 * math.exp(-(angle / 0.22) ** 2)) * min(1.0, max(0.1, (2.3 - abs(angle)) / 0.9))
            band = 9.0 if MALE and k in (4, 5) else (bands[k] * wide - (hind(angle) - off.dot(axis))) / EDGE
            return (band, pale)

        # The plates are thinner than the cuticle of the thorax and let the pale inside through; the male's last two are not.
        def paint(p, n, k=k):
            return (0.34, 0.18) if k == 7 else (0.0, 0.0 if MALE and k in (4, 5) else [0.30, 0.48, 0.50, 0.50, 0.46, 0.40, 0.30][k])

        bend = chain.bend(k)
        body.cover(whole, part, [700, 760, 860, 860, 860, 800, 700, 900][k], [110, 150, 170, 170, 170, 150, 120, 130][k], True, paint, mark, None, bend)
        # Fine hairs in rows across the back plates, the longest along the hind edge; a few on the belly.
        if k not in rows:
            continue
        for row in rows[k]:
            for step in range(-60, 61):
                angle = step * 0.115 + dice.uniform(-0.03, 0.03) + (0.057 if row == 0.66 else 0.0)
                if abs(angle) > math.pi:
                    continue
                out = up * math.cos(angle) + side * math.sin(angle)
                reach = hind(angle)
                below = not plated[int((angle / (2 * math.pi) + 0.5) * sectors) % sectors]
                if below and (row != 0.66 or step % 3):
                    continue
                far = reach * (row + dice.uniform(-0.03, 0.03))
                if far < 0.02:
                    continue
                hit = tree.ray_cast(a + axis * far + out * 0.9, -out)
                if hit[0] is None or hit[1].dot(out) < 0.2:
                    continue
                last = row > 0.85
                line = curve(hit[0], hit[1], (axis - hit[1] * axis.dot(hit[1])).normalized(), dice.uniform(0.085, 0.12) if last else dice.uniform(0.05, 0.068), 0.42, 4 if last else 3)
                body.near.hair([bend(p) for p in line] if bend else line, 0.0052 if last else 0.0042, part)


    if MALE:
        genital_arch(body, chain)


def genital_arch(body, chain):
    """The end of the male: a dome that closes the last plate, with the horseshoe of the genital arch, the two anal plates
    in it and the claspers under them; and the intromittent organ, which is hidden inside but in copulation."""
    last = surface("abdomen_6")
    bend = chain.bend(5)
    points = [bend(v.co) for v in last.verts]
    root, axis = chain.joints[6], (chain.joints[7] - chain.joints[6]).normalized()
    along = (chain.joints[6] - chain.joints[5]).normalized()
    up = Vector((0, 0, 1))
    up = (up - along * up.dot(along)).normalized()
    side = along.cross(up)
    reach = [(p - chain.joints[5]).dot(along) for p in points]
    rim = max(reach)
    sectors = 32
    wide = [0.0] * sectors
    for p, r in zip(points, reach):
        if r > rim * 0.55:
            off = p - root
            s = int((math.atan2(off.dot(side), off.dot(up)) / (2 * math.pi) + 0.5) * sectors) % sectors
            wide[s] = max(wide[s], (off - along * off.dot(along)).length)
    for _ in range(3):
        wide = [(wide[s - 1] + 2 * (wide[s] or max(wide[s - 1], wide[(s + 1) % sectors])) + wide[(s + 1) % sectors]) / 4 for s in range(sectors)]

    def bump(x, y, at_x, at_y, w, h, high):
        return high * math.exp(-((x - at_x) / w) ** 2 - ((y - at_y) / h) ** 2)

    made, paints = bmesh.new(), {}
    rings, around = 22, 48
    grid = []
    for i in range(rings + 1):
        t = i / rings * math.pi * 0.62
        line = []
        for j in range(around):
            a = 2 * math.pi * j / around
            s = (a / (2 * math.pi) + 0.5) * sectors - 0.5
            low = math.floor(s)
            r = wide[low % sectors] + (wide[(low + 1) % sectors] - wide[low % sectors]) * (s - low)
            x, y = math.sin(t) * math.sin(a), math.sin(t) * math.cos(a)
            m = abs(x)
            plates = bump(m, y, 0.13, 0.16, 0.115, 0.27, 0.050) - 0.035 * math.exp(-(m / 0.03) ** 2) * math.exp(-((y - 0.14) / 0.28) ** 2)
            claspers = bump(m, y, 0.20, -0.34, 0.09, 0.15, 0.055)
            arch = 0.024 * math.exp(-((math.hypot(x, y - 0.06) - 0.60) / 0.15) ** 2) * min(1.0, max(0.0, (y + 0.75) / 0.4))
            hollow = -bump(x, y, 0.0, -0.52, 0.24, 0.16, 0.030)
            lift = plates + claspers + arch + hollow
            p = root - along * 0.045 + (up * math.cos(a) + side * math.sin(a)) * (0.955 * r * math.sin(t) * (1 + lift * 0.5)) + axis * ((0.165 + lift) * math.cos(t) + 0.02)
            v = made.verts.new(p)
            plate = min(1.0, bump(m, y, 0.13, 0.16, 0.13, 0.30, 1.3))
            under = min(1.0, max(0.0, (-y - 0.42) / 0.2))
            paints[len(made.verts) - 1] = (0.62 * (1 - 0.55 * plate) * (1 - under), 0.75 * under)
            line.append(v)
            if i == 0:
                line = [v] * around
                break
        grid.append(line)
    for i in range(rings):
        for j in range(around):
            k = (j + 1) % around
            corners = [grid[i][j], grid[i + 1][j], grid[i + 1][k], grid[i][k]]
            made.faces.new(corners[:3] if i == 0 else corners)
    bmesh.ops.recalc_face_normals(made, faces=made.faces)
    made.verts.ensure_lookup_table()
    made.verts.index_update()
    made.faces.ensure_lookup_table()
    if made.verts[0].link_faces[0].normal.dot(axis) < 0:
        bmesh.ops.reverse_faces(made, faces=made.faces)
    made.normal_update()
    tree = BVHTree.FromBMesh(made)

    def paint(p, n):
        at, _, face, _ = tree.find_nearest(p)
        corners = made.faces[face].verts
        shares = poly_3d_calc([c.co for c in corners], at)
        return tuple(sum(paints[c.index][i] * w for c, w in zip(corners, shares)) for i in range(2))

    body.cover(made, "Abdomen7", 1500, 160, True, paint)
    for _ in range(90):
        a, t = dice.uniform(-2.3, 2.3), dice.uniform(0.25, 1.35)
        out = (up * math.cos(a) + side * math.sin(a)) * math.sin(t) + axis * math.cos(t)
        hit = tree.ray_cast(root + out * 0.6, -out)
        if hit[0] is not None:
            body.near.hair(curve(hit[0], hit[1], (axis - up * 0.7).normalized(), dice.uniform(0.04, 0.07), 0.5, 3), 0.0042, "Abdomen7")
    organ = [chain.joints[7] - axis * 0.10 + (axis * 0.14 * x - up * 0.045 * x * x) for x in (0.0, 0.3, 0.6, 0.85, 1.0)]
    body.near.hair(organ, 0.052, "Abdomen8", 8, 0.3)


# ---------------------------------------------------------------------------------------------------------- the wing

# The map of the wing: millimetres it covers along the wing and from the hind to the front edge, where the hinge lies in it,
# and its size in dots.
MAP = (2.8, 1.4)
HINGE = (0.08, 1.06)
DOTS = (768, 384)
FINE = 3
# How far from the edge of a vein the map can tell the distance, in dots.
REACH = 12


def filled(polygons):
    """The dots inside the polygons, on the fine grid."""
    grid = np.zeros((DOTS[1] * FINE, DOTS[0] * FINE), bool)
    for corners in polygons:
        q = np.array([((a + HINGE[0]) / MAP[0] * DOTS[0] * FINE - 0.5, (f + HINGE[1]) / MAP[1] * DOTS[1] * FINE - 0.5) for a, f in corners])
        x0, y0 = np.maximum(np.floor(q.min(0)).astype(int), 0)
        x1, y1 = np.ceil(q.max(0)).astype(int) + 1
        ys, xs = np.mgrid[y0:y1, x0:x1]
        turn = sum(q[i - 1][0] * q[i][1] - q[i][0] * q[i - 1][1] for i in range(len(q)))
        inside = np.ones(xs.shape, bool)
        for i in range(len(q)):
            (ax, ay), (bx, by) = q[i - 1], q[i]
            inside &= ((bx - ax) * (ys - ay) - (by - ay) * (xs - ax)) * (1 if turn > 0 else -1) >= -0.35 * math.hypot(bx - ax, by - ay)
        grid[y0:y1, x0:x1] |= inside
    return grid


def distance(mask, reach):
    """How far each dot is from the nearest one of the mask, up to a reach."""
    rows = np.arange(mask.shape[0])[:, None]
    above = np.maximum.accumulate(np.where(mask, rows, -10 ** 6), 0)
    below = np.minimum.accumulate(np.where(mask, rows, 10 ** 6)[::-1], 0)[::-1]
    upright = np.minimum(np.minimum(rows - above, below - rows), 4 * reach).astype(np.float32) ** 2
    best = upright.copy()
    for step in range(1, reach + 1):
        best[:, step:] = np.minimum(best[:, step:], upright[:, :-step] + step * step)
        best[:, :-step] = np.minimum(best[:, :-step], upright[:, step:] + step * step)
    return np.minimum(np.sqrt(best), reach)


def fringe(sheet):
    """The hairs of the edges: long and fine behind, short in front."""
    height, width = sheet.shape
    scale = DOTS[0] * FINE / MAP[0]
    columns = [x for x in range(width) if sheet[:, x].any()]
    hairs = []
    for front in (False, True):
        edge = [(x, (np.flatnonzero(sheet[:, x]).max() if front else np.flatnonzero(sheet[:, x]).min())) for x in columns[int(len(columns) * (0.1 if front else 0.03))::4]]
        travelled = 0.0
        spacing, length = (0.021, 0.026) if front else (0.013, 0.062)
        for (ax, ay), (bx, by) in zip(edge, edge[1:]):
            step = math.hypot(bx - ax, by - ay)
            if step > 60:
                continue
            while travelled < step:
                t = travelled / step
                x, y = ax + (bx - ax) * t, ay + (by - ay) * t
                out = np.array([by - ay, ax - bx], float) / step * (-1 if front else 1)
                way = out + np.array([bx - ax, by - ay], float) / step * (0.9 if front else 0.55)
                way /= np.linalg.norm(way)
                reach = length * scale * (0.85 + 0.3 * dice.random())
                side = np.array([-way[1], way[0]]) * 0.0032 * scale * 0.5
                root, tip = np.array([x, y]) - way * 3, np.array([x, y]) + way * reach
                hairs.append([((q[0] + 0.5) / scale - HINGE[0], (q[1] + 0.5) / scale - HINGE[1]) for q in (root - side, root + side, tip + side * 0.5, tip - side * 0.5)])
                travelled += spacing * scale
            travelled -= step
    return filled(hairs)


def coarse(fine):
    return fine.reshape(DOTS[1], FINE, DOTS[0], FINE).mean((1, 3))


def wings():
    """The two wings, each a sheet in its own frame: the hinge at the origin, +Z to the tip, +Y up, the front edge toward -X for
    the right one. The veins are in the map: red how far inside a vein a dot lies, green how thick the membrane is, blue how
    much of the dot is vein or hair, alpha how much is wing at all."""
    source, hinge = bpy.data.objects["wing_right"], joint("wing_right")
    shape = source.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    points = [source.matrix_world @ v.co for v in shape.vertices]
    flat = [(p.y - hinge.y, hinge.x - p.x) for p in points]
    brown = material_of("wing_right", "brown")
    vein = filled([[flat[i] for i in p.vertices] for p in shape.polygons if p.material_index in brown])
    sheet = filled([[flat[i] for i in p.vertices] for p in shape.polygons])
    # What lies before the hinge is inside the thorax.
    root = int((HINGE[0] - 0.012) * DOTS[0] * FINE / MAP[0])
    vein[:, :root] = sheet[:, :root] = False
    hair = fringe(sheet)
    reach = REACH * FINE
    inside = coarse(distance(~vein, reach) - distance(vein, reach)) / FINE
    ys, xs = np.mgrid[0:DOTS[1], 0:DOTS[0]]
    along, fore = (xs + 0.5) / DOTS[0] * MAP[0] - HINGE[0], (ys + 0.5) / DOTS[1] * MAP[1] - HINGE[1]
    clouds = sum(np.sin(along * a + fore * b + c) * w for a, b, c, w in ((2.1, 3.7, 0.4, 0.4), (4.6, -2.9, 2.0, 0.3), (-3.3, 7.9, 1.1, 0.2), (8.7, 5.1, 4.0, 0.1)))
    film = 0.45 + 0.22 * clouds + 0.12 * np.clip(-inside / REACH, 0, 1) - 0.09 * along
    map_ = np.stack([0.5 + inside / (2 * REACH), film, coarse((vein | hair).astype(np.float32)), coarse(sheet.astype(np.float32))], 2)
    write_map(OUT.parent / "DrosophilaWing.png", np.clip(np.round(map_ * 255), 0, 255).astype(np.uint8))

    # The sheet follows the outline with room for the hairs.
    scale = DOTS[0] * FINE / MAP[0]
    columns = np.flatnonzero(sheet.any(0))
    first, last = columns[0], columns[-1]
    steps, rows = 34, 9
    edge = []
    for i in range(steps + 1):
        x = first + (last - first) * (0.5 - 0.5 * math.cos(math.pi * (i / steps) ** 0.85))
        near = sheet[:, max(first, int(x - 26)):int(x + 26)].any(1).nonzero()[0]
        edge.append(((x + 0.5) / scale - HINGE[0] + 0.05 * (2 * i / steps - 1), (near.min() + 0.5) / scale - HINGE[1] - 0.075, (near.max() + 0.5) / scale - HINGE[1] + 0.03))
    span = edge[-1][0]
    grid = np.zeros((steps + 1, rows + 1, 3))
    uv = np.zeros((steps + 1, rows + 1, 2))
    for i, (a, low, high) in enumerate(edge):
        s = max(0.0, a / span)
        for k in range(rows + 1):
            t = k / rows
            f = low + (high - low) * t
            # A little cambered, as a wing is, and bent down toward the tip.
            arch = 0.030 * (1 - (2 * t - 1) ** 2) * math.sin(math.pi * min(1.0, s * 1.1)) - 0.018 * s * s
            grid[i, k] = (f, arch * span, a)
            uv[i, k] = ((a + HINGE[0]) / MAP[0], (f + HINGE[1]) / MAP[1])
    down, over = np.gradient(grid, axis=0), np.gradient(grid, axis=1)
    normals = np.cross(down, over)
    normals /= np.linalg.norm(normals, axis=2, keepdims=True)
    made = []
    for side in (1, -1):
        skin = Skin()
        for i in range(steps + 1):
            for k in range(rows + 1):
                x, y, z = grid[i, k]
                n = normals[i, k]
                skin.positions.append(Vector((x * side, y, z)))
                skin.normals.append(Vector((n[0] * side, n[1], n[2])))
                skin.colours.append((0.0, 0.0, 0.0, 1.0))
                skin.uvs.append(tuple(uv[i, k]))
        for i in range(steps):
            for k in range(rows):
                a, b = i * (rows + 1) + k, (i + 1) * (rows + 1) + k
                corners = [(a, b, a + 1), (a + 1, b, b + 1)]
                skin.triangles += corners if side > 0 else [(p, r, q) for p, q, r in corners]
        made.append(skin)
    return made


def write_map(path, dots):
    """A PNG as it is, with no colour management in between."""
    rows = b"".join(b"\0" + dots[y].tobytes() for y in range(dots.shape[0] - 1, -1, -1))
    chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    head_ = struct.pack(">2I5B", dots.shape[1], dots.shape[0], 8, 6, 0, 0, 0)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", head_) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b""))


def leg_frame(leg, bones):
    """The frames of the five parts of a leg in this posture: -Y along the part, X across the plane the leg folds in."""
    points = [ours(joint(b)) for b in bones]
    femur, tibia = (points[2] - points[1]).normalized(), (points[3] - points[2]).normalized()
    fold = cross(femur, tibia).normalized()
    frames = []
    for i in range(5):
        y = (points[i] - points[i + 1]).normalized()
        if i == 0:
            front = Vector((0, 0, 1))
            z = (front - y * front.dot(y)).normalized()
            x = cross(y, z)
        else:
            x = (fold - y * fold.dot(y)).normalized()
            z = cross(x, y)
        frames.append((points[i], x, y, z))
    return frames


def cross(a, b):
    return Vector((a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x))


def shouldered(piece, hip, end, trunk):
    """The source lets the front coxa run out in a point at the thorax; in the animal it is as broad there as lower down."""
    axis = (end - hip).normalized()
    length = (end - hip).length
    slices = {}
    for v in piece.verts:
        slices.setdefault(round((v.co - hip).dot(axis) / length * 12), []).append(v.co - hip - axis * (v.co - hip).dot(axis))
    middles = {k: sum(found, Vector()) / len(found) for k, found in slices.items()}
    for v in piece.verts:
        t = (v.co - hip).dot(axis) / length
        if t > 0.38:
            continue
        low = math.floor(t * 12)
        a, b = middles.get(low, middles[min(middles)]), middles.get(low + 1, middles[min(middles)])
        middle = hip + axis * (t * length) + a.lerp(b, min(1.0, max(0.0, t * 12 - low)))
        rest = max(0.0, 1.0 - t / 0.38)
        near, _, _, _ = trunk.find_nearest(middle)
        v.co = middle + (v.co - middle) * (1.0 + 1.15 * rest * rest) + (near - middle).normalized() * (0.035 * rest)
    piece.normal_update()


def legs(body):
    trunk = BVHTree.FromBMesh(surface("thorax", {"body"}))
    budget = {"Coxa": (420, 70), "Femur": (520, 90), "Tibia": (380, 60)}
    for i, (leg, side) in enumerate(LEGS):
        for part, bone in (("Coxa", "coxa"), ("Femur", "femur"), ("Tibia", "tibia")):
            piece = surface(f"{bone}_{leg}_{side}")
            if part == "Coxa" and leg == "T1":
                shouldered(piece, joint(f"coxa_{leg}_{side}"), joint(f"femur_{leg}_{side}"), trunk)
            following = {"coxa": f"femur_{leg}_{side}", "femur": f"tibia_{leg}_{side}", "tibia": f"tarsus_{leg}_1_{side}"}[bone]
            top, way = joint(f"{bone}_{leg}_{side}"), joint(following) - joint(f"{bone}_{leg}_{side}")

            # The coxa has the colour of the thorax where it joins it.
            def paint(p, n, part=part, top=top, way=way):
                down = min(1.0, max(0.0, (p - top).dot(way) / way.length_squared / 0.45))
                return {"Coxa": 0.0, "Femur": 0.02, "Tibia": 0.05}[part], 0.42 * (down * down * (3 - 2 * down) if part == "Coxa" else 1.0)

            body.cover(piece, f"{part}{i}", *budget[part], False, paint)
            if part != "Coxa":
                comb_hairs(body, piece, joint(f"{bone}_{leg}_{side}"), joint(following), f"{part}{i}", 6, 0.040 if part == "Tibia" else 0.050, 0.044 if part == "Tibia" else 0.052)
        for s in range(1, 5):
            piece = surface(f"tarsus_{leg}_{s}_{side}")
            part = f"Tarsus{i}" if s == 1 else f"Toes{i}"
            body.cover(piece, part, 170 if s == 1 else 120, 26, False, lambda p, n, d=0.08 + 0.05 * s: (d, 0.35))
            following = joint(f"tarsus_{leg}_{s + 1}_{side}") if s < 4 else joint(f"tarsal_claw_{leg}_{side}")
            comb_hairs(body, piece, joint(f"tarsus_{leg}_{s}_{side}"), following, part, 5, 0.030, 0.034)
        body.cover(surface(f"tarsal_claw_{leg}_{side}"), f"Toes{i}", 420, 40, False, lambda p, n: (0.6, 0.0))
        if MALE and leg == "T1":
            sex_comb(body, i, side)


def comb_hairs(body, mesh, start, end, part, rows, spacing, length):
    """Hairs in rows along a part of a leg, pointing to the foot."""
    tree = BVHTree.FromBMesh(mesh)
    axis = (end - start).normalized()
    x = axis.orthogonal().normalized()
    y = axis.cross(x)
    whole = (end - start).length
    turn = dice.uniform(0, 1)
    for row in range(rows):
        at = spacing * (0.8 + 0.5 * (row % 2))
        while at < whole - 0.01:
            angle = 2 * math.pi * (row + turn) / rows + dice.uniform(-0.12, 0.12)
            out = x * math.cos(angle) + y * math.sin(angle)
            middle = start + axis * at
            hit = tree.ray_cast(middle + out * 0.3, -out, 0.3)
            at += spacing * dice.uniform(0.85, 1.15)
            if hit[0] is None or (hit[0] - middle).length > 0.12:
                continue
            body.near.hair(curve(hit[0], hit[1], axis, length * dice.uniform(0.85, 1.15), 0.42, 3), 0.0036, part)


def sex_comb(body, i, side):
    """Eleven stout black teeth in a row along the first segment of the male's front foot, on the face turned to the
    other leg."""
    start, end = joint(f"tarsus_T1_1_{side}"), joint(f"tarsus_T1_2_{side}")
    tree = BVHTree.FromBMesh(surface(f"tarsus_T1_1_{side}"))
    axis = (end - start).normalized()
    inward = Vector((-0.75, -1.0 if side == "right" else 1.0, 0.0))
    inward = (inward - axis * inward.dot(axis)).normalized()
    teeth = 11
    for k in range(teeth):
        middle = start.lerp(end, 0.42 + 0.50 * k / (teeth - 1))
        out = (inward + axis.cross(inward) * (0.45 - 0.75 * k / (teeth - 1))).normalized()
        hit = tree.ray_cast(middle + out * 0.3, -out, 0.3)
        if hit[0] is None:
            continue
        across = axis.cross(hit[1]).normalized()
        line = curve(hit[0], hit[1], (axis * 0.55 + across * 0.8).normalized(), 0.046, 0.55)
        body.near.hair(line, 0.0105, f"Tarsus{i}", 5)
        body.far.hair([line[0], line[2], line[3]], 0.0105, f"Tarsus{i}")


# ---------------------------------------------------------------------------------------------------------- writing

def ours(p):
    q = p - ORIGIN
    return Vector((q.y, q.z, -q.x))


def turned(n):
    return Vector((n.y, n.z, -n.x))


def frames(chain):
    """Where every part is held in the posture of the skin: its joint, and the axes it is posed by."""
    x, y, z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
    at = {"AntennaL": joint("antenna_left"), "AntennaR": joint("antenna_right"), "Head": joint("head"), "Rostrum": joint("rostrum"),
          "Haustellum": joint("haustellum"), "LabellumL": joint("labrum_left"), "LabellumR": joint("labrum_right"), "Thorax": ORIGIN.copy(),
          "HaltereL": joint("haltere_left"), "HaltereR": joint("haltere_right")}
    at.update({f"Abdomen{k + 1}": chain.joints[k] for k in range(8)})
    for name in ("Head", "Rostrum", "Haustellum"):
        at[name].y = 0.0
    found = {name: (ours(p), x, y, z) for name, p in at.items()}
    for i, (leg, side) in enumerate(LEGS):
        bones = [f"coxa_{leg}_{side}", f"femur_{leg}_{side}", f"tibia_{leg}_{side}", f"tarsus_{leg}_1_{side}", f"tarsus_{leg}_2_{side}", f"tarsal_claw_{leg}_{side}"]
        for part, frame in zip(LEG_PARTS, leg_frame(leg, bones)):
            found[f"{part}{i}"] = frame
    return found


def write(body, chain, left, right):
    held = frames(chain)
    out = bytearray(b"SWB2")
    out += struct.pack("<I", len(PARTS))
    for name in PARTS:
        out += struct.pack("<B", len(name)) + name.encode()
        for v in held[name]:
            out += struct.pack("<3f", *v)
    skins = [("Body", body.near), ("BodyFar", body.far), ("Eyes", body.eyes), ("EyesFar", body.far_eyes), ("WingL", left), ("WingR", right)]
    out += struct.pack("<I", len(skins))
    for name, skin in skins:
        sheet = name.startswith("Wing")
        out += struct.pack("<B", len(name)) + name.encode()
        out += struct.pack("<II", len(skin.positions), len(skin.triangles))
        for p in skin.positions:
            out += struct.pack("<3f", *(p if sheet else ours(p)))
        for n in skin.normals:
            out += struct.pack("<3h", *(max(-32767, min(32767, round(c * 32767))) for c in (n if sheet else turned(n))))
        for c in skin.colours:
            out += struct.pack("<4B", *(max(0, min(255, round(x * 255))) for x in c))
        for uv in skin.uvs:
            out += struct.pack("<2f", *uv)
        # The two frames are mirror images of each other, so that the corners go round the other way.
        for a, b, c in skin.triangles:
            out += struct.pack("<3I", a, b, c) if sheet else struct.pack("<3I", a, c, b)
        print(f"{OUT.stem} {name}: {len(skin.positions)} vertices, {len(skin.triangles)} triangles")
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_bytes(out)
    print(f"{OUT} {len(out) / 1024:.0f} KB")
    for name in ("Head", "Rostrum", "Haustellum", "LabellumL", "AntennaR", "HaltereR", *(f"Abdomen{k}" for k in range(1, 9))):
        print("joint", name, ["%.3f" % c for c in held[name][0]])
    for i in range(3, 6):
        points = [held[f"{p}{i}"][0] for p in LEG_PARTS]
        bones = [ours(joint(f"tarsal_claw_{LEGS[i][0]}_{LEGS[i][1]}")), ours(joint(f"tarsus_end_{LEGS[i][0]}_{LEGS[i][1]}"))]
        chainpoints = points + bones
        print("leg", i, "hip", ["%.3f" % c for c in points[0]], "knee side", ["%.3f" % c for c in points[1]], "lengths", ["%.3f" % (chainpoints[k + 1] - chainpoints[k]).length for k in range(6)])


def preview(body, path):
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    colours = {"Body": body.near, "BodyFar": body.far, "Eyes": body.eyes, "EyesFar": body.far_eyes}
    for name, skin in colours.items():
        data = bpy.data.meshes.new(name)
        data.from_pydata([p - ORIGIN for p in skin.positions], [], skin.triangles)
        data.update()
        data.normals_split_custom_set_from_vertices([n.normalized() for n in skin.normals])
        paint = data.color_attributes.new("Paint", "FLOAT_COLOR", "POINT")
        base, dark, pale, red = Vector((0.62, 0.38, 0.16)), Vector((0.05, 0.03, 0.02)), Vector((0.86, 0.72, 0.46)), Vector((0.62, 0.05, 0.02))
        for i, (c, uv) in enumerate(zip(skin.colours, skin.uvs)):
            if name.startswith("Eyes"):
                paint.data[i].color = (*red, 1.0)
                continue
            step = lambda x: min(1.0, max(0.0, x * 0.5 + 0.5))
            p = max(c[1], step(uv[1]))
            d = max(c[0], step(uv[0]) * (1 - p))
            mixed = base.lerp(pale, p * 0.8).lerp(dark, d)
            paint.data[i].color = (*mixed, 1.0)
        made = bpy.data.objects.new(name, data)
        bpy.context.scene.collection.objects.link(made)
        if name.endswith("Far"):
            made.location = (0, 3.2, 0)
    bpy.ops.wm.save_as_mainfile(filepath=str(path))


def build():
    body, chain = Body(), Abdomen()
    thorax(body)
    head(body)
    eyes(body)
    antennae(body)
    proboscis(body)
    abdomen(body, chain)
    legs(body)
    write(body, chain, *wings())
    if PREVIEW:
        preview(body, PREVIEW)


build()
