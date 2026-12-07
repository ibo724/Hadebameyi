"""
Pack 2: Tactical Cover, Crates, Barrels, Industrial Props & Vehicles (16 FBX models).
All pivots strictly bottom-center (0, 0, 0) matching SeviyeKutuphanesi & LDRules:
  - Low Cover (AlcakSiper): strictly 0.92 m .. 1.15 m tall (LD Rule 1)
  - High Cover (YuksekSiper): strictly 1.95 m .. 3.50 m tall (LD Rule 2)
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder

OUT_DIR = os.path.normpath(os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "02_Siper_Endustriyel"))


def make_concrete_barrier_3m():
    """Jersey concrete barrier: 3.0m x 1.05m x 0.62m (LDRole.AlcakSiper)."""
    mb = MeshBuilder("SM_SPR_BetonBariyer_3m")
    # Classic Jersey sloped profile in (Y, Z) extruded along X: -1.5..+1.5
    profile = [
        (0.0, -0.31),
        (0.18, -0.31),
        (0.36, -0.19),
        (1.00, -0.12),
        (1.05, -0.08),
        (1.05, 0.08),
        (1.00, 0.12),
        (0.36, 0.19),
        (0.18, 0.31),
        (0.0, 0.31),
    ]
    mb.extrude_profile_x(-1.5, 1.5, profile, role="Mat_Siper")
    # End concrete bumper ribs (proud of profile ends so zero coplanar clipping)
    for ex in (-1.50, 1.50):
        mb.box(ex, 0.50, 0.0, 0.06, 0.94, 0.16, role="Mat_Ikincil_Duvar", bevel=0.012)
    # Recessed yellow reflective safety blocks along top face
    for rx in (-0.95, 0.0, 0.95):
        mb.box(rx, 0.86, 0.0, 0.42, 0.10, 0.27, role="Mat_Vurgu", bevel=0.01)
    # Base forklift slot dark indents
    for fx in (-0.75, 0.75):
        mb.box(fx, 0.08, 0.0, 0.28, 0.14, 0.63, role="Mat_Koyu", bevel=0.008)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_SPR_BetonBariyer_3m.fbx"))


def make_sandbag_wall_2m():
    """Sculpted overlapping 3-course tactical sandbag wall: 2.0m x 1.06m x 0.74m (LDRole.AlcakSiper)."""
    mb = MeshBuilder("SM_SPR_KumTorbasi_2m")
    # 3 staggered courses of pillowed sandbags (each ~0.35m tall, ~0.58m wide, ~0.36m deep)
    courses = [
        (0.17, 4, 2.00, 0.20, 0.21),  # bottom double row
        (0.51, 4, 1.88, 0.16, 0.19),  # middle row
        (0.84, 3, 1.66, 0.11, 0.18),  # top crown row
    ]
    seed = 1
    for cy, count, span, z_off, ry in courses:
        bag_w = span / count
        for row_sign in (-1.0, 1.0):
            if z_off < 0.12 and row_sign > 0:
                continue  # single centered crown row
            cz = row_sign * z_off if z_off >= 0.12 else 0.0
            for i in range(count):
                cx = -span * 0.5 + (i + 0.5) * bag_w
                # Slight organic stagger
                cx += 0.03 if (seed % 2 == 0) else -0.03
                mb.icosphere(cx, cy, cz, bag_w * 0.54, ry, 0.20, subdiv=2, role="Mat_Esya", seed=seed, noise=0.08)
                seed += 1
    # Wooden stakes anchoring ends
    for sx in (-0.98, 0.98):
        mb.cylinder(sx, 0.48, 0.0, 0.035, 0.96, segs=8, role="Mat_Koyu")
    mb.build_and_export(os.path.join(OUT_DIR, "SM_SPR_KumTorbasi_2m.fbx"))


def make_tactical_steel_cover_2m():
    """Angled ballistic tactical shield wall: 2.0m x 1.08m x 0.54m (LDRole.AlcakSiper)."""
    mb = MeshBuilder("SM_SPR_TaktikSiper_2m")
    # Heavy steel base skids
    mb.box_ab(-1.0, 0.0, -0.26, 1.0, 0.08, 0.26, role="Mat_Koyu", bevel=0.012)
    # Main beveled armor shield plate leaning slightly back
    mb.box(0.0, 0.56, 0.02, 1.98, 0.98, 0.12, role="Mat_Siper", rot_euler_deg=(8.0, 0.0, 0.0), bevel=0.02)
    # Reinforced vertical armor ribs + bolt bosses
    for rx in (-0.75, 0.0, 0.75):
        mb.box(rx, 0.56, -0.03, 0.10, 0.94, 0.16, role="Mat_Metal", rot_euler_deg=(8.0, 0.0, 0.0), bevel=0.012)
        # Rear diagonal A-frame support strut
        mb.box(rx, 0.42, 0.14, 0.07, 0.78, 0.07, role="Mat_Koyu", rot_euler_deg=(-24.0, 0.0, 0.0), bevel=0.008)
    # Top padded/angled firing rest rail & hazard strip
    mb.box_ab(-0.98, 1.00, -0.09, 0.98, 1.08, 0.09, role="Mat_Metal", bevel=0.015)
    mb.box_ab(-0.88, 0.84, -0.09, 0.88, 0.93, -0.03, role="Mat_Vurgu", bevel=0.006)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_SPR_TaktikSiper_2m.fbx"))


def make_high_cover_bulkhead_2m():
    """Tall reinforced bulkhead cover: 2.0m x 2.15m x 0.50m (LDRole.YuksekSiper)."""
    mb = MeshBuilder("SM_SPR_YuksekBariyer_2m")
    # Heavy concrete plinth + steel top header
    mb.box_ab(-1.0, 0.0, -0.25, 1.0, 0.24, 0.25, role="Mat_Koyu", bevel=0.02)
    mb.box_ab(-1.0, 1.92, -0.25, 1.0, 2.15, 0.25, role="Mat_Metal", bevel=0.02)
    # Center recessed armored panel
    mb.box_ab(-0.92, 0.24, -0.18, 0.92, 1.92, 0.18, role="Mat_Siper", bevel=0.015)
    # Vertical side pillars & center rib
    for px in (-0.94, 0.0, 0.94):
        mb.box(px, 1.08, 0.0, 0.14, 1.72, 0.46, role="Mat_Metal", bevel=0.015)
    # Accent chevron band at chest height
    mb.box_ab(-0.86, 1.02, -0.21, 0.86, 1.16, 0.21, role="Mat_Vurgu", bevel=0.008)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_SPR_YuksekBariyer_2m.fbx"))


def make_low_cover_l_2x2():
    """L-shaped corner low cover matching SPR_Alcak_L_2x2: height 1.05m (LDRole.AlcakSiper)."""
    mb = MeshBuilder("SM_SPR_Alcak_L_2x2")
    # Arm X: -1..1, Z: -0.25..0.25
    mb.box_ab(-1.0, 0.0, -0.25, 1.0, 0.16, 0.25, role="Mat_Koyu", bevel=0.015)
    mb.box_ab(-0.98, 0.16, -0.23, 0.98, 0.96, 0.23, role="Mat_Siper", bevel=0.02)
    mb.box_ab(-1.0, 0.96, -0.26, 1.0, 1.05, 0.26, role="Mat_Metal", bevel=0.015)
    # Arm Z: X: -1..-0.5, Z: 0.25..1.75
    mb.box_ab(-1.0, 0.0, 0.25, -0.5, 0.16, 1.75, role="Mat_Koyu", bevel=0.015)
    mb.box_ab(-0.98, 0.16, 0.23, -0.52, 0.96, 1.73, role="Mat_Siper", bevel=0.02)
    mb.box_ab(-1.0, 0.96, 0.24, -0.5, 1.05, 1.75, role="Mat_Metal", bevel=0.015)
    # Corner accent post
    mb.box_ab(-1.02, 0.0, -0.27, -0.48, 1.06, 0.27, role="Mat_Vurgu", bevel=0.015)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_SPR_Alcak_L_2x2.fbx"))


def make_cargo_crate_1m():
    """Detailed military/industrial 1x1x1m crate with recessed faces, framing & clasps (LDRole.AlcakSiper)."""
    mb = MeshBuilder("SM_KSA_Kasa_1m")
    # Recessed inner wooden/composite core
    mb.box_ab(-0.44, 0.04, -0.44, 0.44, 0.96, 0.44, role="Mat_Esya")
    # 12 outer chamfered frame rails forming a true 1.0m cube with crisp recessed panels
    t = 0.09
    for sy in (t * 0.5, 1.0 - t * 0.5):
        for sz in (-0.5 + t * 0.5, 0.5 - t * 0.5):
            mb.box(0.0, sy, sz, 1.0, t, t, role="Mat_Metal", bevel=0.012)
        for sx in (-0.5 + t * 0.5, 0.5 - t * 0.5):
            mb.box(sx, sy, 0.0, t, t, 1.0, role="Mat_Metal", bevel=0.012)
    for sx in (-0.5 + t * 0.5, 0.5 - t * 0.5):
        for sz in (-0.5 + t * 0.5, 0.5 - t * 0.5):
            mb.box(sx, 0.5, sz, t, 1.0, t, role="Mat_Metal", bevel=0.012)
    # Diagonal cross-braces on all 4 vertical sides
    for sz in (-0.455, 0.455):
        mb.box(0.0, 0.5, sz, 0.96, 0.07, 0.03, role="Mat_Koyu", rot_euler_deg=(0.0, 0.0, 45.0), bevel=0.005)
    for sx in (-0.455, 0.455):
        mb.box(sx, 0.5, 0.0, 0.03, 0.07, 0.96, role="Mat_Koyu", rot_euler_deg=(45.0, 0.0, 0.0), bevel=0.005)
    # Yellow stencil cargo tag on front & back
    for sz in (-0.46, 0.46):
        mb.box(0.0, 0.72, sz, 0.28, 0.12, 0.02, role="Mat_Vurgu", bevel=0.004)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_KSA_Kasa_1m.fbx"))


def make_long_case_2x1x1():
    """Heavy tactical weapon/supply case: 2.0m x 1.0m x 1.0m (LDRole.AlcakSiper)."""
    mb = MeshBuilder("SM_KSA_Uzun_2x1x1")
    mb.box_ab(-0.96, 0.06, -0.46, 0.96, 0.78, 0.46, role="Mat_Esya", bevel=0.025)
    # Hinged armored lid
    mb.box_ab(-0.99, 0.76, -0.49, 0.99, 1.00, 0.49, role="Mat_Metal", bevel=0.025)
    # Base skids
    for sx in (-0.75, 0.0, 0.75):
        mb.box(sx, 0.03, 0.0, 0.16, 0.06, 0.96, role="Mat_Koyu", bevel=0.008)
    # Vertical structural ribs & latch clasps
    for sx in (-0.65, 0.0, 0.65):
        mb.box(sx, 0.50, 0.0, 0.10, 0.92, 0.98, role="Mat_Koyu", bevel=0.01)
    for sx in (-0.42, 0.42):
        for sz in (-0.49, 0.49):
            mb.box(sx, 0.76, sz, 0.09, 0.18, 0.04, role="Mat_Vurgu", bevel=0.006)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_KSA_Uzun_2x1x1.fbx"))


def make_steel_barrel():
    """200L rolled steel drum: dia 0.60m x height 0.94m (passes LDRole.AlcakSiper >= 0.90m!)."""
    mb = MeshBuilder("SM_VRL_Varil")
    # Main drum body
    mb.cylinder(0.0, 0.47, 0.0, 0.285, 0.92, segs=18, role="Mat_Tehlike", bevel_caps=0.015)
    # 3 raised rolling hoops (bottom, mid-low, mid-high, top rim)
    for hy in (0.04, 0.32, 0.62, 0.90):
        mb.cylinder(0.0, hy, 0.0, 0.305, 0.045, segs=18, role="Mat_Koyu", bevel_caps=0.008)
    # Center hazard warning stripe band
    mb.cylinder(0.0, 0.47, 0.0, 0.292, 0.16, segs=18, role="Mat_Vurgu")
    # Recessed top lip & two bung caps
    mb.cylinder(0.11, 0.935, 0.05, 0.04, 0.03, segs=10, role="Mat_Metal")
    mb.cylinder(-0.12, 0.935, -0.05, 0.025, 0.025, segs=8, role="Mat_Metal")
    mb.build_and_export(os.path.join(OUT_DIR, "SM_VRL_Varil.fbx"))


def make_loaded_pallet():
    """Slatted wooden EUR pallet with strapped cargo boxes: 1.2m x 1.08m x 1.0m (LDRole.AlcakSiper)."""
    mb = MeshBuilder("SM_PLT_Palet_Yuklu")
    # Pallet runners & deck slats
    for sz in (-0.42, 0.0, 0.42):
        mb.box(0.0, 0.055, sz, 1.20, 0.11, 0.11, role="Mat_Koyu", bevel=0.008)
    for i in range(5):
        sx = -0.50 + i * 0.25
        mb.box(sx, 0.13, 0.0, 0.18, 0.04, 1.00, role="Mat_Esya", bevel=0.006)
    # Stacked cargo cartons with slight natural offsets
    mb.box_ab(-0.54, 0.15, -0.44, 0.02, 0.65, 0.44, role="Mat_Siper", bevel=0.015)
    mb.box_ab(0.05, 0.15, -0.44, 0.55, 0.60, 0.42, role="Mat_Duvar", bevel=0.015)
    mb.box_ab(-0.50, 0.65, -0.40, 0.48, 1.08, 0.38, role="Mat_Esya", bevel=0.018)
    # Tension cargo straps
    for sx in (-0.28, 0.26):
        mb.box(sx, 0.61, 0.0, 0.04, 0.96, 0.92, role="Mat_Vurgu")
    mb.build_and_export(os.path.join(OUT_DIR, "SM_PLT_Palet_Yuklu.fbx"))


def make_shipping_container_6m():
    """Corrugated 20ft ISO shipping container: 6.0m x 2.6m x 2.5m (LDRole.YuksekSiper)."""
    mb = MeshBuilder("SM_KNT_Konteyner_6m")
    # Inner structural shell
    mb.box_ab(-2.96, 0.10, -1.20, 2.96, 2.52, 1.20, role="Mat_Siper")
    # Heavy perimeter structural beams & corner ISO castings
    mb.box_ab(-3.0, 0.0, -1.25, 3.0, 0.14, 1.25, role="Mat_Koyu", bevel=0.015)
    mb.box_ab(-3.0, 2.48, -1.25, 3.0, 2.60, 1.25, role="Mat_Koyu", bevel=0.015)
    for sx in (-2.91, 2.91):
        for sz in (-1.16, 1.16):
            mb.box(sx, 1.30, sz, 0.18, 2.60, 0.18, role="Mat_Metal", bevel=0.015)
    # Side wall vertical corrugation ribs (clean bold silhouettes!)
    for i in range(14):
        rx = -2.62 + i * 0.403
        mb.box(rx, 1.31, -1.23, 0.16, 2.28, 0.08, role="Mat_Siper", bevel=0.012)
        mb.box(rx, 1.31, 1.23, 0.16, 2.28, 0.08, role="Mat_Siper", bevel=0.012)
    # Front twin cargo doors with vertical steel locking rods at +X end
    for sz in (-0.58, 0.58):
        mb.box(2.97, 1.31, sz, 0.08, 2.24, 1.06, role="Mat_Metal", bevel=0.012)
    for sz in (-0.82, -0.34, 0.34, 0.82):
        mb.cylinder(3.01, 1.31, sz, 0.022, 2.28, segs=8, role="Mat_Koyu")
    # Company accent stripe along both long sides
    for sz in (-1.275, 1.275):
        mb.box(0.0, 1.85, sz, 5.4, 0.22, 0.02, role="Mat_Vurgu")
    mb.build_and_export(os.path.join(OUT_DIR, "SM_KNT_Konteyner_6m.fbx"))


def make_warehouse_rack_3m():
    """Loaded warehouse pallet rack: 3.0m x 3.5m x 1.2m (LDRole.YuksekSiper)."""
    mb = MeshBuilder("SM_RAF_Depo_3m_Y3.5")
    # 4 heavy steel uprights with footplates
    for sx in (-1.45, 1.45):
        for sz in (-0.55, 0.55):
            mb.box(sx, 1.75, sz, 0.10, 3.50, 0.10, role="Mat_Metal", bevel=0.01)
            mb.box(sx, 0.02, sz, 0.18, 0.04, 0.18, role="Mat_Koyu")
        # Side cross bracing
        for y in (0.7, 1.8, 2.9):
            mb.box(sx, y, 0.0, 0.05, 0.06, 1.06, role="Mat_Metal")
    # 3 shelf deck levels (orange/accent load beams + decking)
    for y in (0.20, 1.45, 2.65):
        for sz in (-0.54, 0.54):
            mb.box(0.0, y, sz, 2.94, 0.10, 0.08, role="Mat_Vurgu", bevel=0.008)
        mb.box_ab(-1.40, y - 0.03, -0.50, 1.40, y + 0.04, 0.50, role="Mat_Koyu")
    # Loaded crates on bottom & middle shelves
    boxes = [
        (-1.25, 0.24, -0.44, -0.25, 1.15, 0.44, "Mat_Esya"),
        (-0.10, 0.24, -0.44, 0.65, 0.98, 0.42, "Mat_Siper"),
        (0.75, 0.24, -0.42, 1.32, 1.10, 0.44, "Mat_Duvar"),
        (-1.22, 1.49, -0.42, -0.40, 2.28, 0.42, "Mat_Duvar"),
        (-0.28, 1.49, -0.44, 0.55, 2.38, 0.44, "Mat_Esya"),
        (0.68, 1.49, -0.40, 1.30, 2.15, 0.40, "Mat_Siper"),
        (-0.85, 2.69, -0.42, 0.25, 3.38, 0.42, "Mat_Esya"),
    ]
    for x0, y0, z0, x1, y1, z1, role in boxes:
        mb.box_ab(x0, y0, z0, x1, y1, z1, role=role, bevel=0.018)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_RAF_Depo_3m_Y3.5.fbx"))


def make_generator():
    """Heavy industrial power generator: 2.6m x 1.98m x 1.3m (LDRole.YuksekSiper)."""
    mb = MeshBuilder("SM_MKN_Jenerator")
    # Heavy steel skid base
    mb.box_ab(-1.30, 0.0, -0.65, 1.30, 0.24, 0.65, role="Mat_Koyu", bevel=0.02)
    # Main engine enclosure housing
    mb.box_ab(-1.18, 0.24, -0.56, 1.18, 1.62, 0.56, role="Mat_Vurgu", bevel=0.03)
    # Beveled roof cap
    mb.box_ab(-1.22, 1.60, -0.60, 1.22, 1.72, 0.60, role="Mat_Metal", bevel=0.02)
    # Side cooling louver grilles
    for side in (-1.0, 1.0):
        for lx in (-0.65, 0.15):
            mb.box(lx, 0.96, side * 0.575, 0.62, 0.72, 0.05, role="Mat_Koyu", bevel=0.008)
            for ly in (0.72, 0.88, 1.04, 1.20):
                mb.box(lx, ly, side * 0.595, 0.54, 0.04, 0.03, role="Mat_Metal")
    # Control gauge cabinet on +X end
    mb.box_ab(1.16, 0.65, -0.42, 1.26, 1.42, 0.42, role="Mat_Koyu", bevel=0.012)
    mb.box_ab(1.25, 1.05, -0.28, 1.29, 1.32, 0.12, role="Mat_Duvar", bevel=0.006)
    mb.box_ab(1.25, 0.80, 0.16, 1.29, 0.94, 0.30, role="Mat_Tehlike", bevel=0.006)
    # Overhead muffler & exhaust stack reaching 1.98m
    mb.cylinder(-0.55, 1.84, 0.0, 0.14, 0.85, axis='X', segs=12, role="Mat_Koyu", bevel_caps=0.015)
    mb.cylinder(-0.92, 1.84, 0.0, 0.075, 0.28, axis='Y', segs=10, role="Mat_Metal")
    mb.build_and_export(os.path.join(OUT_DIR, "SM_MKN_Jenerator.fbx"))


def make_horizontal_tank():
    """Pressurized horizontal industrial tank on dual saddles: 3.4m x 2.02m x 1.5m (LDRole.YuksekSiper)."""
    mb = MeshBuilder("SM_TNK_Yatay_Tank")
    # Dual concrete/steel saddle supports
    for sx in (-1.05, 1.05):
        mb.box_ab(sx - 0.18, 0.0, -0.68, sx + 0.18, 0.82, 0.68, role="Mat_Koyu", bevel=0.02)
    # Main pressurized horizontal tank barrel (radius 0.72m centered at Y=1.22m -> top 1.94m)
    mb.cylinder(0.0, 1.22, 0.0, 0.72, 2.75, axis='X', segs=18, role="Mat_Metal", bevel_caps=0.06)
    # End hemispherical caps
    mb.sphere(-1.38, 1.22, 0.0, 0.32, 0.70, 0.70, segs=14, rings=8, role="Mat_Metal")
    mb.sphere(1.38, 1.22, 0.0, 0.32, 0.70, 0.70, segs=14, rings=8, role="Mat_Metal")
    # Strapping bands & warning stripe
    for sx in (-1.05, 1.05):
        mb.cylinder(sx, 1.22, 0.0, 0.75, 0.12, axis='X', segs=18, role="Mat_Koyu")
    mb.cylinder(0.0, 1.22, 0.0, 0.735, 0.38, axis='X', segs=18, role="Mat_Tehlike")
    # Top pressure dome & red valve wheel reaching 2.02m
    mb.cylinder(0.0, 1.92, 0.0, 0.22, 0.20, axis='Y', segs=12, role="Mat_Koyu", bevel_caps=0.012)
    mb.cylinder(0.45, 1.94, 0.0, 0.04, 0.16, axis='Y', segs=8, role="Mat_Metal")
    mb.cylinder(0.45, 2.02, 0.0, 0.16, 0.035, axis='Y', segs=12, role="Mat_Tehlike")
    mb.build_and_export(os.path.join(OUT_DIR, "SM_TNK_Yatay_Tank.fbx"))


def make_forklift():
    """Stylized industrial forklift: 3.1m x 2.22m x 1.25m (LDRole.YuksekSiper)."""
    mb = MeshBuilder("SM_FRK_Forklift")
    # Sculpted rear counterweight & main chassis
    mb.box_ab(-1.15, 0.24, -0.58, 0.82, 0.96, 0.58, role="Mat_Vurgu", bevel=0.04)
    mb.box_ab(-1.20, 0.28, -0.54, -0.78, 1.18, 0.54, role="Mat_Koyu", bevel=0.06)
    # Floorboard & operator seat + steering column
    mb.box_ab(-0.55, 0.96, -0.26, -0.10, 1.08, 0.26, role="Mat_Koyu", bevel=0.02)
    mb.box_ab(-0.62, 1.06, -0.26, -0.48, 1.56, 0.26, role="Mat_Koyu", bevel=0.02)
    mb.box(0.32, 1.18, 0.0, 0.08, 0.55, 0.08, role="Mat_Koyu", rot_euler_deg=(0.0, 0.0, 22.0))
    mb.cylinder(0.22, 1.42, 0.0, 0.16, 0.04, axis='Y', segs=12, role="Mat_Metal")
    # Overhead ROPS roll cage (4 posts + slatted guard roof at Y=2.20m)
    for rx in (-0.88, 0.42):
        for rz in (-0.52, 0.52):
            mb.box(rx, 1.58, rz, 0.06, 1.24, 0.06, role="Mat_Koyu", bevel=0.008)
    mb.box_ab(-0.94, 2.14, -0.56, 0.48, 2.22, 0.56, role="Mat_Koyu", bevel=0.015)
    # Twin vertical lift mast channels + carriage + steel forks (+X front)
    for mz in (-0.36, 0.36):
        mb.box_ab(0.82, 0.18, mz - 0.06, 0.96, 2.18, mz + 0.06, role="Mat_Metal", bevel=0.01)
    mb.box_ab(0.94, 0.22, -0.42, 1.02, 0.85, 0.42, role="Mat_Koyu", bevel=0.01)
    for fz in (-0.28, 0.28):
        mb.box_ab(1.00, 0.08, fz - 0.065, 2.02, 0.14, fz + 0.065, role="Mat_Metal", bevel=0.008)
    # 4 chunky industrial wheels (front larger, rear smaller)
    for wx, rad in ((-0.80, 0.26), (0.56, 0.32)):
        for wz in (-0.56, 0.56):
            mb.cylinder(wx, rad, wz, rad, 0.22, axis='Z', segs=14, role="Mat_Koyu", bevel_caps=0.025)
            mb.cylinder(wx, rad, wz, rad * 0.52, 0.24, axis='Z', segs=10, role="Mat_Metal")
    mb.build_and_export(os.path.join(OUT_DIR, "SM_FRK_Forklift.fbx"))


def make_utility_van():
    """Stylized tactical utility van: 4.8m x 2.12m x 2.0m (LDRole.YuksekSiper)."""
    mb = MeshBuilder("SM_ARC_Kamyonet")
    # Lower armored bumper & rocker sill
    mb.box_ab(-2.40, 0.34, -0.96, 2.40, 0.54, 0.96, role="Mat_Koyu", bevel=0.03)
    # Main cargo van body (-2.36..+1.35)
    mb.box_ab(-2.36, 0.50, -0.95, 1.35, 2.05, 0.95, role="Mat_Karakter", bevel=0.05)
    # Sloped engine hood (+1.30..+2.36)
    hood_profile = [
        (1.25, 0.50),
        (2.36, 0.50),
        (2.36, 1.12),
        (2.24, 1.24),
        (1.48, 1.32),
        (1.25, 2.02),
    ]
    mb.extrude_profile_z(-0.92, 0.92, hood_profile, role="Mat_Karakter")
    # Sloped dark windshield & side cab windows
    mb.box(1.42, 1.62, 0.0, 0.08, 0.62, 1.66, role="Mat_Koyu", rot_euler_deg=(0.0, 0.0, 22.0), bevel=0.01)
    for sz in (-0.955, 0.955):
        mb.box(0.88, 1.60, sz, 0.85, 0.54, 0.04, role="Mat_Koyu", bevel=0.008)
    # Front grille, bumper guard & headlights (+X nose)
    mb.box_ab(2.34, 0.66, -0.62, 2.40, 1.04, 0.62, role="Mat_Koyu", bevel=0.01)
    for hz in (-0.72, 0.72):
        mb.box(2.37, 0.92, hz, 0.06, 0.16, 0.24, role="Mat_Vurgu", bevel=0.008)
        mb.box(-2.37, 0.88, hz, 0.06, 0.26, 0.16, role="Mat_Tehlike", bevel=0.008)
    # Roof utility rack
    mb.box_ab(-2.15, 2.05, -0.82, 1.05, 2.12, 0.82, role="Mat_Metal", bevel=0.01)
    # Side stripe
    for sz in (-0.965, 0.965):
        mb.box(-0.55, 1.02, sz, 3.40, 0.14, 0.02, role="Mat_Vurgu")
    # 4 heavy wheels
    for wx in (-1.45, 1.48):
        for wz in (-0.88, 0.88):
            mb.cylinder(wx, 0.38, wz, 0.38, 0.28, axis='Z', segs=16, role="Mat_Koyu", bevel_caps=0.03)
            mb.cylinder(wx, 0.38, wz, 0.20, 0.30, axis='Z', segs=10, role="Mat_Metal")
    mb.build_and_export(os.path.join(OUT_DIR, "SM_ARC_Kamyonet.fbx"))


def make_flanged_pipe_4m():
    """Flanged industrial pipeline: X: 0..4.0, dia 0.44m, raised on floor saddle clamps."""
    mb = MeshBuilder("SM_BRU_Boru_4m")
    # Main pipe barrel along X
    mb.cylinder(2.0, 0.36, 0.0, 0.20, 4.0, axis='X', segs=16, role="Mat_Metal")
    # Bolted flange coupling rings
    for fx in (0.05, 2.0, 3.95):
        mb.cylinder(fx, 0.36, 0.0, 0.28, 0.09, axis='X', segs=12, role="Mat_Koyu", bevel_caps=0.01)
    # Floor support cradles
    for sx in (0.75, 3.25):
        mb.box_ab(sx - 0.12, 0.0, -0.26, sx + 0.12, 0.24, 0.26, role="Mat_Koyu", bevel=0.012)
        mb.cylinder(sx, 0.36, 0.0, 0.23, 0.10, axis='X', segs=16, role="Mat_Vurgu")
    mb.build_and_export(os.path.join(OUT_DIR, "SM_BRU_Boru_4m.fbx"))


def main():
    make_concrete_barrier_3m()
    make_sandbag_wall_2m()
    make_tactical_steel_cover_2m()
    make_high_cover_bulkhead_2m()
    make_low_cover_l_2x2()
    make_cargo_crate_1m()
    make_long_case_2x1x1()
    make_steel_barrel()
    make_loaded_pallet()
    make_shipping_container_6m()
    make_warehouse_rack_3m()
    make_generator()
    make_horizontal_tank()
    make_forklift()
    make_utility_van()
    make_flanged_pipe_4m()
    print("PACK 2 COMPLETE: 16 cover, industrial & vehicle FBX models exported.")


if __name__ == "__main__":
    main()
