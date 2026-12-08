"""
Shared Blender 5.2 bmesh modeling toolkit for Hadebameyi JamKit AssetPack.
All builder helpers accept Unity-space coordinates (X right, Y up, Z forward) and
automatically convert to Blender Z-up before exporting with FBX_SCALE_ALL so every
imported mesh lands in Unity at (0,0,0) rotation, (1,1,1) scale, outward normals,
clean box UVs and palette-role material slots.
"""

import math
import os
import bpy
import bmesh
from mathutils import Matrix, Vector


# Palette role material slot names mapped automatically by JamAssetPackBuilder in Unity.
ROLE_COLORS = {
    "Mat_Zemin": (0.74, 0.73, 0.65, 1.0),
    "Mat_Duvar": (0.91, 0.87, 0.79, 1.0),
    "Mat_Ikincil_Duvar": (0.82, 0.79, 0.72, 1.0),
    "Mat_Siper": (0.74, 0.41, 0.32, 1.0),
    "Mat_Metal": (0.58, 0.60, 0.64, 1.0),
    "Mat_Esya": (0.51, 0.58, 0.38, 1.0),
    "Mat_Karakter": (0.16, 0.31, 0.35, 1.0),
    "Mat_Karakter_Ikincil": (0.74, 0.41, 0.32, 1.0),
    "Mat_Koyu": (0.15, 0.22, 0.25, 1.0),
    "Mat_Vurgu": (0.85, 0.70, 0.35, 1.0),
    "Mat_Tehlike": (0.76, 0.31, 0.24, 1.0),
}


def u2b(x, y, z):
    """
    Convert Unity coordinates (X right, Y up, Z forward) to Blender Z-up coordinates
    for FBX export with axis_forward='-Z', axis_up='Y', bake_space_transform=True:
    Unity imports (bx, by, bz) as (-bx, bz, -by) with rot=(0,0,0) and scale=(1,1,1).
    Therefore bx=-x, by=-z, bz=y lands identically at Unity (x, y, z)!
    """
    return Vector((-x, -z, y))


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


class MeshBuilder:
    """Accumulates detailed multi-material bmesh geometry in Unity coordinates."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.materials = []
        self._mat_index = {}

    def mat(self, role_name):
        if role_name not in self._mat_index:
            self._mat_index[role_name] = len(self.materials)
            self.materials.append(role_name)
        return self._mat_index[role_name]

    def _tag_faces(self, faces, role):
        idx = self.mat(role)
        for f in faces:
            f.material_index = idx
            f.smooth = False

    def box_ab(self, x0, y0, z0, x1, y1, z1, role="Mat_Duvar", bevel=0.0, segments=1):
        """Axis-aligned box in Unity coordinates from (x0,y0,z0) to (x1,y1,z1) with optional chamfer."""
        cx = 0.5 * (x0 + x1)
        cy = 0.5 * (y0 + y1)
        cz = 0.5 * (z0 + z1)
        sx = abs(x1 - x0)
        sy = abs(y1 - y0)
        sz = abs(z1 - z0)
        if sx < 1e-5 or sy < 1e-5 or sz < 1e-5:
            return
        self.box(cx, cy, cz, sx, sy, sz, role=role, bevel=bevel, segments=segments)

    def box(self, cx, cy, cz, sx, sy, sz, role="Mat_Duvar", rot_euler_deg=(0.0, 0.0, 0.0), bevel=0.0, segments=1):
        """Centered box in Unity coordinates with optional Unity XYZ Euler rotation and edge bevel."""
        tmp = bmesh.new()
        bmesh.ops.create_cube(tmp, size=1.0)
        # Scale in Unity space first, rotate in Unity space, then map to Blender space
        rx, ry, rz = [math.radians(a) for a in rot_euler_deg]
        rot_u = Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X') @ Matrix.Rotation(rz, 4, 'Z')

        if bevel > 0.0:
            max_b = min(sx, sy, sz) * 0.42
            b_amt = min(bevel, max_b)
            # Apply scale before bevel so bevel width is uniform in meters!
            for v in tmp.verts:
                v.co.x *= sx
                v.co.y *= sy
                v.co.z *= sz
            bmesh.ops.bevel(
                tmp,
                geom=list(tmp.edges),
                offset=b_amt,
                offset_type='OFFSET',
                segments=segments,
                profile=0.5,
                affect='EDGES',
                clamp_overlap=True,
            )
            for v in tmp.verts:
                p = rot_u @ v.co
                v.co = u2b(p.x + cx, p.y + cy, p.z + cz)
        else:
            for v in tmp.verts:
                p = Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
                p = rot_u @ p
                v.co = u2b(p.x + cx, p.y + cy, p.z + cz)

        self._merge_temp(tmp, role)

    def tapered_box(self, cx, cy, cz, sx_bot, sz_bot, sx_top, sz_top, height, role="Mat_Karakter", rot_euler_deg=(0.0, 0.0, 0.0), bevel=0.015, segments=1):
        """
        Heroic chamfered frustum / tapered block in Unity space (centered at cx, cy, cz).
        Key anti-slop sculpting primitive for angular armor chests, pauldrons, gauntlets,
        boots, hoods, and architectural monuments (zero flat boring cubes!).
        """
        tmp = bmesh.new()
        hx0, hz0 = sx_bot * 0.5, sz_bot * 0.5
        hx1, hz1 = sx_top * 0.5, sz_top * 0.5
        hy = height * 0.5
        verts_u = [
            Vector((-hx0, -hy, -hz0)), Vector((hx0, -hy, -hz0)),
            Vector((hx0, -hy, hz0)),   Vector((-hx0, -hy, hz0)),
            Vector((-hx1, hy, -hz1)),  Vector((hx1, hy, -hz1)),
            Vector((hx1, hy, hz1)),    Vector((-hx1, hy, hz1)),
        ]
        bv = [tmp.verts.new(p) for p in verts_u]
        tmp.faces.new([bv[0], bv[1], bv[2], bv[3]])
        tmp.faces.new([bv[7], bv[6], bv[5], bv[4]])
        tmp.faces.new([bv[0], bv[4], bv[5], bv[1]])
        tmp.faces.new([bv[1], bv[5], bv[6], bv[2]])
        tmp.faces.new([bv[2], bv[6], bv[7], bv[3]])
        tmp.faces.new([bv[3], bv[7], bv[4], bv[0]])
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)

        if bevel > 0.0:
            min_dim = min(sx_bot, sz_bot, sx_top, sz_top, height)
            b_amt = min(bevel, min_dim * 0.36)
            if b_amt > 1e-4:
                bmesh.ops.bevel(
                    tmp,
                    geom=list(tmp.edges),
                    offset=b_amt,
                    offset_type='OFFSET',
                    segments=segments,
                    profile=0.5,
                    affect='EDGES',
                    clamp_overlap=True,
                )

        rx, ry, rz = [math.radians(a) for a in rot_euler_deg]
        rot_u = Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X') @ Matrix.Rotation(rz, 4, 'Z')
        for v in tmp.verts:
            p = rot_u @ v.co
            v.co = u2b(p.x + cx, p.y + cy, p.z + cz)

        self._merge_temp(tmp, role)

    def cylinder(self, cx, cy, cz, radius, height, axis='Y', segs=16, role="Mat_Metal", bevel_caps=0.0, smooth=False, radius_top=None):
        """Cylinder centered at Unity (cx, cy, cz) aligned along Unity axis ('X', 'Y', or 'Z')."""
        tmp = bmesh.new()
        r1 = radius
        r2 = radius if radius_top is None else radius_top
        bmesh.ops.create_cone(
            tmp,
            cap_ends=True,
            cap_tris=False,
            segments=segs,
            radius1=r1,
            radius2=r2,
            depth=height,
        )
        if bevel_caps > 0.0 and height > bevel_caps * 2.5 and min(r1, r2) > bevel_caps * 1.5:
            cap_edges = [e for e in tmp.edges if abs(abs(e.verts[0].co.z) - height * 0.5) < 1e-3 and abs(abs(e.verts[1].co.z) - height * 0.5) < 1e-3]
            if cap_edges:
                bmesh.ops.bevel(tmp, geom=cap_edges, offset=bevel_caps, segments=1, affect='EDGES', clamp_overlap=True)

        # In temp bmesh, cone axis is local Z. Map local Z -> requested Unity axis.
        for v in tmp.verts:
            lx, ly, lz = v.co.x, v.co.y, v.co.z
            if axis == 'Y':
                ux, uy, uz = lx, lz, ly
            elif axis == 'X':
                ux, uy, uz = lz, ly, lx
            else:  # Z
                ux, uy, uz = lx, ly, lz
            v.co = u2b(ux + cx, uy + cy, uz + cz)

        self._merge_temp(tmp, role, smooth=smooth)

    def sphere(self, cx, cy, cz, rx, ry=None, rz=None, segs=12, rings=8, role="Mat_Vurgu", smooth=False):
        """Ellipsoid / sphere in Unity space."""
        ry = rx if ry is None else ry
        rz = rx if rz is None else rz
        tmp = bmesh.new()
        bmesh.ops.create_uvsphere(tmp, u_segments=segs, v_segments=rings, radius=1.0)
        for v in tmp.verts:
            v.co = u2b(v.co.x * rx + cx, v.co.z * ry + cy, v.co.y * rz + cz)
        self._merge_temp(tmp, role, smooth=smooth)

    def icosphere(self, cx, cy, cz, rx, ry, rz, subdiv=2, role="Mat_Siper", seed=1, noise=0.14):
        """Faceted stylized rock / canopy / sandbag blob with deterministic vertex displacement."""
        tmp = bmesh.new()
        bmesh.ops.create_icosphere(tmp, subdivisions=subdiv, radius=1.0)
        for v in tmp.verts:
            p = v.co
            h = math.sin(p.x * 12.9898 + p.y * 78.233 + p.z * 37.719 + seed * 19.19) * 43758.5453
            frac = h - math.floor(h)
            scale = 1.0 + (frac * 2.0 - 1.0) * noise
            v.co = u2b(p.x * rx * scale + cx, p.z * ry * scale + cy, p.y * rz * scale + cz)
        self._merge_temp(tmp, role, smooth=False)

    def extrude_profile_x(self, x0, x1, profile_yz, role="Mat_Siper"):
        """Extrudes a 2D (y, z) polygon profile along Unity X from x0 to x1."""
        tmp = bmesh.new()
        front = [tmp.verts.new(u2b(x0, y, z)) for (y, z) in profile_yz]
        back = [tmp.verts.new(u2b(x1, y, z)) for (y, z) in profile_yz]
        n = len(profile_yz)
        tmp.faces.new(front)
        tmp.faces.new(list(reversed(back)))
        for i in range(n):
            j = (i + 1) % n
            tmp.faces.new([front[i], front[j], back[j], back[i]])
        self._merge_temp(tmp, role)

    def extrude_profile_z(self, z0, z1, profile_xy, role="Mat_Siper"):
        """Extrudes a 2D (x, y) polygon profile along Unity Z from z0 to z1."""
        tmp = bmesh.new()
        front = [tmp.verts.new(u2b(x, y, z0)) for (x, y) in profile_xy]
        back = [tmp.verts.new(u2b(x, y, z1)) for (x, y) in profile_xy]
        n = len(profile_xy)
        tmp.faces.new(front)
        tmp.faces.new(list(reversed(back)))
        for i in range(n):
            j = (i + 1) % n
            tmp.faces.new([front[i], front[j], back[j], back[i]])
        self._merge_temp(tmp, role)

    def _merge_temp(self, tmp, role, smooth=False):
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        idx = self.mat(role)
        vert_map = {}
        for v in tmp.verts:
            vert_map[v] = self.bm.verts.new(v.co)
        for f in tmp.faces:
            try:
                nf = self.bm.faces.new([vert_map[v] for v in f.verts])
                nf.material_index = idx
                nf.smooth = smooth
            except ValueError:
                pass
        tmp.free()

    def bake_stylized_vertex_colors(self, bottom_ao=0.66, top_lift=1.06, underside_ao=0.82, world_y_offset=0.0, world_y_range=None):
        """
        Bakes 'Hadebameyi Maket-Cizgi' architectural maquette vertex colors into the bmesh:
        - Ground-contact darkening near mesh min-Y (grounds every object cleanly without baked lightmaps!)
        - Subtle sunlit crown lift near mesh max-Y
        - Crisp downward-facing crevice shading + subtle upward bevel highlight
        Read natively by Jam/Matte shader via _VertexColorStrength!
        """
        if not self.bm.verts:
            return
        # Note: in Blender space, Unity Y is Blender Z (v.co.z)!
        if world_y_range is not None:
            min_y, max_y = world_y_range
        else:
            min_y = min(v.co.z + world_y_offset for v in self.bm.verts)
            max_y = max(v.co.z + world_y_offset for v in self.bm.verts)
        span_y = max(0.25, max_y - min_y)

        # Blender 5.2 byte/float color attribute on face corners (loops) exports cleanly to Unity FBX Vertex Colors!
        col_layer = self.bm.loops.layers.color.verify()

        for f in self.bm.faces:
            # Face normal in Blender space: f.normal.z == Unity normal.y
            ny = f.normal.z
            if ny < -0.25:
                normal_factor = underside_ao
            elif ny > 0.65:
                normal_factor = 1.03
            else:
                normal_factor = 0.96 + 0.05 * max(0.0, ny)

            # Slight warm-cool architectural tint variation by facing
            for loop in f.loops:
                vy = loop.vert.co.z + world_y_offset
                t = max(0.0, min(1.0, (vy - min_y) / span_y))
                # Stronger contact grounding in the lowest 25% of height, smooth lift upward
                grad = bottom_ao + (top_lift - bottom_ao) * (t ** 0.58)
                v = max(0.45, min(1.0, grad * normal_factor))
                # Subtle warm top / cool base shift (architectural maquette feel!)
                r = max(0.0, min(1.0, v * (0.98 + 0.04 * t)))
                g = max(0.0, min(1.0, v * (0.99 + 0.02 * t)))
                b = max(0.0, min(1.0, v * (1.03 - 0.04 * t)))
                loop[col_layer] = (r, g, b, 1.0)

    def to_blender_object(self, bake_ao=True, world_y_offset=0.0, world_y_range=None):
        """Finalizes UVs, normals, vertex AO and creates a Blender Mesh Object in the current scene."""
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        if bake_ao:
            self.bake_stylized_vertex_colors(world_y_offset=world_y_offset, world_y_range=world_y_range)

        uv_layer = self.bm.loops.layers.uv.verify()
        for f in self.bm.faces:
            n = f.normal
            ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
            for loop in f.loops:
                co = loop.vert.co
                if az >= ax and az >= ay:
                    u, v = -co.x, co.y
                elif ax >= ay:
                    u, v = co.y, co.z
                else:
                    u, v = -co.x, co.z
                loop[uv_layer].uv = (u, v)

        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        mesh.update()

        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        for role in self.materials:
            mat = bpy.data.materials.get(role)
            if mat is None:
                mat = bpy.data.materials.new(name=role)
                mat.use_nodes = True
                col = ROLE_COLORS.get(role, (0.7, 0.7, 0.7, 1.0))
                bsdf = mat.node_tree.nodes.get("Principled BSDF")
                if bsdf:
                    bsdf.inputs["Base Color"].default_value = col
                    bsdf.inputs["Roughness"].default_value = 0.85
            obj.data.materials.append(mat)
        return obj

    def build_and_export(self, fbx_path, bake_ao=True):
        """Finalizes UVs, normals, stylized vertex colors, materials and exports a Unity-ready FBX file."""
        reset_scene()
        obj = self.to_blender_object(bake_ao=bake_ao)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)

        os.makedirs(os.path.dirname(fbx_path), exist_ok=True)
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=True,
            global_scale=1.0,
            apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_ALL',
            axis_forward='-Z',
            axis_up='Y',
            bake_space_transform=True,
            object_types={'MESH'},
            use_mesh_modifiers=True,
            mesh_smooth_type='FACE',
            use_tspace=False,
            add_leaf_bones=False,
            bake_anim=False,
            colors_type='SRGB',
        )
        print(f"EXPORTED: {fbx_path} (verts={len(obj.data.vertices)}, polys={len(obj.data.polygons)}, mats={self.materials})")


def export_multipart_fbx(fbx_path, parts_with_world_y, world_y_range=(0.0, 1.82)):
    """
    Exports a multi-part articulated rig (character or animated mechanism) as ONE FBX file
    where every part mesh sits cleanly at its OWN joint pivot (0,0,0), with guaranteed
    (0,0,0) rotation, (1,1,1) scale, shared whole-character Maket-Cizgi vertex color AO,
    and clean Mat_* multi-material slots.
    parts_with_world_y: list of (MeshBuilder, world_y_offset)
    """
    reset_scene()
    objs = []
    total_v = 0
    total_p = 0
    for mb, wy in parts_with_world_y:
        obj = mb.to_blender_object(bake_ao=True, world_y_offset=wy, world_y_range=world_y_range)
        obj.select_set(True)
        objs.append(obj)
        total_v += len(obj.data.vertices)
        total_p += len(obj.data.polygons)
    if objs:
        bpy.context.view_layer.objects.active = objs[0]
    os.makedirs(os.path.dirname(fbx_path), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        bake_space_transform=True,
        object_types={'MESH'},
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        use_tspace=False,
        add_leaf_bones=False,
        bake_anim=False,
        colors_type='SRGB',
    )
    print(f"EXPORTED MULTIPART: {fbx_path} (parts={len(objs)}, verts={total_v}, polys={total_p})")
