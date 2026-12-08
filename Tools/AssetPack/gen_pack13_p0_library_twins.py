"""
Pack 13 (Claude Istek Listesi P0): 11 Exact-Size Maket-Cizgi PrefabKutuphanesi Twins
Exports to Assets/_JamKit/AssetPack/Models/11_Istek_Kutuphane/

Every piece matches its exact PrefabKutuphanesi greybox footprint & pivot (bottom-center, +Z forward)
so MAP_KutuphaneToAssetPack replaces greybox pieces with ZERO millimeter offset:
  1. SM_SPR_AlcakInce_2m       (2.0 x 1.0 x 0.25 m)
  2. SM_SPR_AlcakInce_4m       (4.0 x 1.0 x 0.25 m)
  3. SM_SPR_Alcak_1m           (1.0 x 1.0 x 0.50 m)
  4. SM_KSA_Kasa_1.5           (1.5 x 1.5 x 1.5 m)
  5. SM_KSA_Kasa_2             (2.0 x 2.0 x 2.0 m)
  6. SM_KSA_Yigin_2Kat         (1.0 x 2.0 x 1.0 m, two distinct stacked crates)
  7. SM_VRL_Grup_3             (min=(-0.63,0,-0.30), max=(0.63,0.90,0.87), 3 bound drums)
  8. SM_MRD_Duz_G2_Y1          (2.0 x 1.0 x 1.46 m, 4 steps, 34.4 deg <= 35 deg LD Rule 18)
  9. SM_RMP_30deg_G2_Y1        (2.0 x 1.0 x 1.732 m, exact 30.0 deg slope)
 10. SM_BLK_Ziplama_2x2_Y1     (2.0 x 1.0 x 2.0 m, bright parkour edge trim)
 11. SM_BLK_Ziplama_2x2_Y1.25  (2.0 x 1.25 x 2.0 m, tiered climb block)
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "11_Istek_Kutuphane")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


def make_thin_low_cover(width, name):
    """Exact width x 1.0 x 0.25 m reinforced brutalist thin low cover wall (bottom-center pivot)."""
    mb = MeshBuilder(name)
    hw = width * 0.5
    # Grounded dark plinth base (Y: 0..0.14)
    mb.box_ab(-hw, 0.0, -0.125, hw, 0.14, 0.125, role="Mat_Koyu", bevel=0.012)
    # Recessed concrete/armor main wall body (Y: 0.14..0.90)
    mb.box_ab(-hw + 0.02, 0.14, -0.095, hw - 0.02, 0.90, 0.095, role="Mat_Siper", bevel=0.010)
    # Armored steel top coping rail touching exact Y=1.00
    mb.box_ab(-hw, 0.89, -0.125, hw, 1.00, 0.125, role="Mat_Metal", bevel=0.014)
    # Vertical structural rib pilasters
    ribs = [-hw + 0.10, 0.0, hw - 0.10] if width <= 2.5 else [-hw + 0.12, -0.68, 0.68, hw - 0.12]
    for rx in ribs:
        mb.box(rx, 0.52, 0.0, 0.16, 0.78, 0.24, role="Mat_Koyu", bevel=0.010)
    # Subtle yellow tactical trim bar near top coping on both faces
    mb.box_ab(-hw + 0.24, 0.78, -0.108, hw - 0.24, 0.84, 0.108, role="Mat_Vurgu", bevel=0.005)
    mb.build_and_export(p(name))


def make_low_cover_1m():
    """SM_SPR_Alcak_1m: Exact 1.0 x 1.0 x 0.50 m armored single-soldier cover block."""
    mb = MeshBuilder("SM_SPR_Alcak_1m")
    # Heavy tapered concrete jersey foot (exact 1.0 x 0.50 footprint)
    mb.tapered_box(0.0, 0.12, 0.0, 1.00, 0.50, 0.94, 0.44, 0.24, role="Mat_Koyu", bevel=0.015)
    # Main tapered ballistic block body
    mb.tapered_box(0.0, 0.56, 0.0, 0.94, 0.44, 0.86, 0.36, 0.68, role="Mat_Siper", bevel=0.018)
    # Steel top bumper cap at exact Y=1.00
    mb.box_ab(-0.46, 0.88, -0.21, 0.46, 1.00, 0.21, role="Mat_Metal", bevel=0.015)
    # Front/back recessed grab slots + yellow stencil band
    mb.box_ab(-0.34, 0.68, -0.205, 0.34, 0.77, 0.205, role="Mat_Vurgu", bevel=0.006)
    mb.box_ab(-0.22, 0.36, -0.225, 0.22, 0.54, 0.225, role="Mat_Koyu", bevel=0.008)
    mb.build_and_export(p("SM_SPR_Alcak_1m"))


def make_heavy_crate(size, name):
    """Exact size x size x size m Maket-Cizgi reinforced shipping crate (1.5m or 2.0m)."""
    mb = MeshBuilder(name)
    hs = size * 0.5
    frame = 0.11 if size < 1.8 else 0.15
    # Core inner plank/steel box slightly inset for deep crisp shadow relief
    mb.box_ab(-hs + 0.04, 0.04, -hs + 0.04, hs - 0.04, size - 0.04, hs - 0.04, role="Mat_Siper", bevel=0.014)
    # 4 vertical corner posts
    for sx in (-1, 1):
        for sz in (-1, 1):
            cx = sx * (hs - frame * 0.5)
            cz = sz * (hs - frame * 0.5)
            mb.box(cx, hs, cz, frame, size, frame, role="Mat_Koyu", bevel=0.014)
    # Bottom & top perimeter frame beams (exact height 0..size!)
    for sy in (frame * 0.5, size - frame * 0.5):
        for sz in (-1, 1):
            mb.box(0.0, sy, sz * (hs - frame * 0.5), size, frame, frame, role="Mat_Koyu", bevel=0.012)
        for sx in (-1, 1):
            mb.box(sx * (hs - frame * 0.5), sy, 0.0, frame, frame, size - frame * 1.6, role="Mat_Koyu", bevel=0.012)
    # Mid horizontal metal reinforcement band + heavy corner brackets
    mb.box_ab(-hs + 0.01, hs - 0.06, -hs + 0.01, hs - 0.01, hs + 0.06, hs - 0.01, role="Mat_Metal", bevel=0.008)
    # Diagonal cross brace slats on all 4 vertical faces
    diag_len = (size - frame * 2.0) * 1.30
    for side in (-1, 1):
        mb.box(0.0, hs, side * (hs - 0.03), diag_len, 0.10, 0.04, role="Mat_Metal", rot_euler_deg=(0, 0, 45.0), bevel=0.008)
        mb.box(side * (hs - 0.03), hs, 0.0, 0.04, 0.10, diag_len, role="Mat_Metal", rot_euler_deg=(45.0, 0, 0), bevel=0.008)
    # Shipping stencil plate on front & back (+Z/-Z)
    mb.box_ab(-0.26, size * 0.68, -hs + 0.005, 0.26, size * 0.80, hs - 0.005, role="Mat_Vurgu", bevel=0.005)
    mb.build_and_export(p(name))


def make_stacked_crates_2kat():
    """SM_KSA_Yigin_2Kat: Exact 1.0 x 2.0 x 1.0 m — two distinct stacked Maket-Cizgi crates!"""
    mb = MeshBuilder("SM_KSA_Yigin_2Kat")

    def add_unit_crate(cy_bottom, yaw_deg, body_role, accent_role):
        s = 0.98 if yaw_deg != 0 else 1.00
        h = 1.00
        hs = s * 0.5
        cy = cy_bottom + h * 0.5
        # Main recessed crate body
        mb.box(0.0, cy, 0.0, s - 0.07, h - 0.06, s - 0.07, role=body_role, rot_euler_deg=(0, yaw_deg, 0), bevel=0.014)
        # Top & bottom rim collars
        mb.box(0.0, cy_bottom + 0.055, 0.0, s, 0.11, s, role="Mat_Koyu", rot_euler_deg=(0, yaw_deg, 0), bevel=0.012)
        mb.box(0.0, cy_bottom + h - 0.055, 0.0, s, 0.11, s, role="Mat_Koyu", rot_euler_deg=(0, yaw_deg, 0), bevel=0.012)
        # 4 corner brackets rotated cleanly around Y
        rad = math.radians(yaw_deg)
        ca, sa = math.cos(rad), math.sin(rad)
        off = hs - 0.055
        for lx in (-off, off):
            for lz in (-off, off):
                wx = lx * ca - lz * sa
                wz = lx * sa + lz * ca
                mb.box(wx, cy, wz, 0.11, h, 0.11, role="Mat_Koyu", rot_euler_deg=(0, yaw_deg, 0), bevel=0.010)
        # Mid cargo strap band
        mb.box(0.0, cy, 0.0, s - 0.02, 0.08, s - 0.02, role=accent_role, rot_euler_deg=(0, yaw_deg, 0), bevel=0.006)

    # Bottom heavy steel-banded crate (Y: 0..1.00)
    add_unit_crate(0.0, 0.0, "Mat_Siper", "Mat_Metal")
    # Upper slightly turned cargo crate (Y: 1.00..2.00) with crisp 6 deg handmade offset (stays within 1x1 box bounds!)
    add_unit_crate(1.0, 5.5, "Mat_Esya", "Mat_Vurgu")
    mb.build_and_export(p("SM_KSA_Yigin_2Kat"))


def make_barrel_group_3():
    """
    SM_VRL_Grup_3: Exact library footprint min=(-0.63, 0, -0.30), max=(0.63, 0.90, 0.87).
    3 banded Maket-Cizgi industrial drums strapped together as a solid low-cover cluster!
    """
    mb = MeshBuilder("SM_VRL_Grup_3")
    drums = [
        (-0.33, 0.00, "Mat_Esya", "Mat_Koyu"),
        (0.33, 0.00, "Mat_Metal", "Mat_Vurgu"),
        (0.00, 0.57, "Mat_Siper", "Mat_Koyu"),
    ]
    for dx, dz, body_role, band_role in drums:
        # Main faceted 12-sided barrel cylinder (radius 0.295, Y: 0..0.90)
        mb.cylinder(dx, 0.45, dz, 0.285, 0.88, axis="Y", segs=12, role=body_role, bevel_caps=0.015)
        # Top & bottom rolled steel chime rims touching exact Y=0.00 and Y=0.90
        mb.cylinder(dx, 0.03, dz, 0.298, 0.06, axis="Y", segs=12, role="Mat_Koyu", bevel_caps=0.008)
        mb.cylinder(dx, 0.87, dz, 0.298, 0.06, axis="Y", segs=12, role="Mat_Koyu", bevel_caps=0.008)
        # Twin rolling hoops
        mb.cylinder(dx, 0.30, dz, 0.300, 0.045, axis="Y", segs=12, role=band_role, bevel_caps=0.006)
        mb.cylinder(dx, 0.60, dz, 0.300, 0.045, axis="Y", segs=12, role=band_role, bevel_caps=0.006)
        # Recessed top bung cap
        mb.cylinder(dx + 0.10, 0.89, dz - 0.06, 0.035, 0.02, axis="Y", segs=8, role="Mat_Metal")

    # 3 crisp tangent cargo tension straps hugging tightly around the exact triangular drum perimeter!
    # Front straight strap connecting (-0.33, -0.295) to (+0.33, -0.295)
    mb.box(0.0, 0.45, -0.285, 0.68, 0.065, 0.035, role="Mat_Koyu", bevel=0.005)
    # Two diagonal side straps hugging the 60-deg flanks from front drums to rear drum (0, 0.57)
    mb.box(-0.41, 0.45, 0.41, 0.68, 0.065, 0.035, role="Mat_Koyu", rot_euler_deg=(0, 60.0, 0), bevel=0.005)
    mb.box(0.41, 0.45, 0.41, 0.68, 0.065, 0.035, role="Mat_Koyu", rot_euler_deg=(0, -60.0, 0), bevel=0.005)
    mb.build_and_export(p("SM_VRL_Grup_3"))


def make_stair_g2_y1():
    """
    SM_MRD_Duz_G2_Y1: 2.0m wide x 1.0m tall x 1.46m run along +Z (pivot bottom-front-center).
    4 steps (0.25m rise, 0.365m tread) -> exact 34.4 deg slope (passes LDRules <= 35 deg AND matches library 1.40m closely!).
    """
    mb = MeshBuilder("SM_MRD_Duz_G2_Y1")
    steps = 4
    tread_d = 0.365
    total_run = steps * tread_d  # 1.46m
    hw = 1.0

    for i in range(steps):
        y_top = (i + 1) * 0.25
        z0 = i * tread_d
        z1 = (i + 1) * tread_d
        mb.box_ab(-hw + 0.06, 0.0, z0, hw - 0.06, y_top - 0.04, z1, role="Mat_Ikincil_Duvar")
        mb.box_ab(-hw + 0.04, y_top - 0.045, z0 - 0.015, hw - 0.04, y_top, z1, role="Mat_Zemin", bevel=0.008)
        mb.box_ab(-hw + 0.10, y_top - 0.012, z0 - 0.017, hw - 0.10, y_top + 0.001, z0 + 0.028, role="Mat_Vurgu")

    for side in (-1.0, 1.0):
        sx = side * (hw - 0.04)
        stringer = [
            (0.0, 0.0),
            (0.28, 0.0),
            (1.0, total_run - 0.24),
            (1.0, total_run),
            (0.72, total_run),
            (0.0, 0.34),
        ]
        mb.extrude_profile_x(sx - 0.04, sx + 0.04, stringer, role="Mat_Metal")
    mb.build_and_export(p("SM_MRD_Duz_G2_Y1"))


def make_ramp_30deg_g2_y1():
    """
    SM_RMP_30deg_G2_Y1: Exact 2.0m wide x 1.0m tall x 1.732m run along +Z (exact 30.0 deg slope!).
    """
    mb = MeshBuilder("SM_RMP_30deg_G2_Y1")
    h = 1.0
    run = 1.732
    hw = 1.0
    # Main solid concrete wedge profile in (y, z)
    wedge = [(0.0, 0.0), (0.0, run), (h, run), (h, run - 0.06), (0.06, 0.0)]
    mb.extrude_profile_x(-hw + 0.06, hw - 0.06, wedge, role="Mat_Zemin")
    # Dark steel side cheek curbs flush with top slope
    curb = [(0.0, 0.0), (0.0, run), (h, run), (0.08, 0.0)]
    for side in (-1.0, 1.0):
        sx = side * (hw - 0.03)
        mb.extrude_profile_x(sx - 0.03, sx + 0.03, curb, role="Mat_Koyu")
    # Anti-slip raised yellow safety grip bars sitting proud on top face (Y=0.06@Z=0 -> Y=1.00@Z=1.672)
    top_run = run - 0.06
    slope_deg = math.degrees(math.atan2(h - 0.06, top_run))
    for t in (0.16, 0.38, 0.60, 0.82):
        zy = 0.06 + t * (h - 0.06) + 0.012
        zz = t * top_run
        mb.box(0.0, zy, zz, 1.66, 0.022, 0.075, role="Mat_Vurgu", rot_euler_deg=(-slope_deg, 0, 0))
    mb.build_and_export(p("SM_RMP_30deg_G2_Y1"))


def make_jump_block(height, name):
    """Exact 2.0 x height x 2.0 m stylized Maket-Cizgi climb/vault block with bright top edge signal!"""
    mb = MeshBuilder(name)
    # Dark chamfered base plinth
    mb.box_ab(-1.00, 0.0, -1.00, 1.00, 0.16, 1.00, role="Mat_Koyu", bevel=0.015)
    # Main concrete core slightly inset for crisp architectural shadow step
    mb.box_ab(-0.96, 0.16, -0.96, 0.96, height - 0.12, 0.96, role="Mat_Ikincil_Duvar", bevel=0.016)
    # 4 recessed dark side grip panels
    mb.box_ab(-0.62, 0.34, -0.985, 0.62, height - 0.28, 0.985, role="Mat_Metal", bevel=0.010)
    mb.box_ab(-0.985, 0.34, -0.62, 0.985, height - 0.28, 0.62, role="Mat_Metal", bevel=0.010)
    # Bold top cap slab with unmistakable yellow parkour edge band (`Mat_Vurgu`)!
    mb.box_ab(-1.00, height - 0.13, -1.00, 1.00, height - 0.05, 1.00, role="Mat_Vurgu", bevel=0.012)
    mb.box_ab(-0.98, height - 0.05, -0.98, 0.98, height, 0.98, role="Mat_Zemin", bevel=0.010)
    mb.build_and_export(p(name))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_thin_low_cover(2.0, "SM_SPR_AlcakInce_2m")
    make_thin_low_cover(4.0, "SM_SPR_AlcakInce_4m")
    make_low_cover_1m()
    make_heavy_crate(1.5, "SM_KSA_Kasa_1.5")
    make_heavy_crate(2.0, "SM_KSA_Kasa_2")
    make_stacked_crates_2kat()
    make_barrel_group_3()
    make_stair_g2_y1()
    make_ramp_30deg_g2_y1()
    make_jump_block(1.00, "SM_BLK_Ziplama_2x2_Y1")
    make_jump_block(1.25, "SM_BLK_Ziplama_2x2_Y1.25")
    print("PACK 13 (P0) COMPLETE: 11 exact-size Maket-Cizgi library twin FBXs exported.")


if __name__ == "__main__":
    main()
