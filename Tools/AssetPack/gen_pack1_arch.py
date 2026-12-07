"""
Pack 1: Modular Architectural & Level Design Core Kit (16 FBX models).
Strictly matches SeviyeKutuphanesi & LDRules metrics and pivot rules:
  - Interior wall height: 3.5 m, thickness: 0.25 m (pivot: bottom-start-center, extends +X)
  - Floor slab: top at Y=0, thickness 0.25 m below (pivot: top-corner, extends +X, +Z)
  - Doorways: 1.5 m x 2.5 m opening; door leaf pivot at hinge (0,0,0), extends +X
  - Stairs: 32 deg slope (< 35 deg LD comfort rule), pivot at bottom-front-center, rises +Z
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder

OUT_DIR = os.path.normpath(os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "01_Mimari"))


def add_wall_segment(mb, x0, x1, y0, y1, half_t=0.125, baseboards=True, cornice=True, panels=True):
    """Builds a detailed architectural interior wall span from x0..x1, y0..y1."""
    if x1 - x0 < 0.02 or y1 - y0 < 0.02:
        return
    mb.box_ab(x0, y0, -half_t, x1, y1, half_t, role="Mat_Duvar")
    span = x1 - x0

    # Baseboard molding at floor level
    if baseboards and y0 <= 0.01:
        mb.box_ab(x0, 0.0, -half_t - 0.02, x1, 0.16, half_t + 0.02, role="Mat_Koyu", bevel=0.012)
        mb.box_ab(x0, 0.16, -half_t - 0.012, x1, 0.22, half_t + 0.012, role="Mat_Ikincil_Duvar", bevel=0.008)

    # Crown cornice at 3.5m ceiling level
    if cornice and y1 >= 3.45:
        mb.box_ab(x0, y1 - 0.18, -half_t - 0.025, x1, y1, half_t + 0.025, role="Mat_Ikincil_Duvar", bevel=0.015)

    # Raised decorative wall wainscot & vertical pilaster strips on wider spans
    if panels and span >= 0.9 and y0 <= 0.01 and y1 >= 3.45:
        # Dado rail at 1.05m (matches low cover / eye-friendly visual horizon!)
        mb.box_ab(x0 + 0.02, 1.02, -half_t - 0.018, x1 - 0.02, 1.10, half_t + 0.018, role="Mat_Ikincil_Duvar", bevel=0.01)
        # Vertical panel frame dividers every ~2m
        n_bays = max(1, int(round(span / 2.0)))
        bay_w = span / n_bays
        for i in range(n_bays):
            bx0 = x0 + i * bay_w + 0.12
            bx1 = x0 + (i + 1) * bay_w - 0.12
            if bx1 - bx0 > 0.35:
                # Subtle framed relief strip above dado rail (both sides)
                for side in (-1.0, 1.0):
                    z_in = side * half_t
                    z_out = side * (half_t + 0.016)
                    za, zb = min(z_in, z_out), max(z_in, z_out)
                    mb.box_ab(bx0, 1.28, za, bx1, 1.34, zb, role="Mat_Ikincil_Duvar")
                    mb.box_ab(bx0, 3.06, za, bx1, 3.12, zb, role="Mat_Ikincil_Duvar")
                    mb.box_ab(bx0, 1.28, za, bx0 + 0.06, 3.12, zb, role="Mat_Ikincil_Duvar")
                    mb.box_ab(bx1 - 0.06, 1.28, za, bx1, 3.12, zb, role="Mat_Ikincil_Duvar")


def make_floor_4x4():
    mb = MeshBuilder("SM_ZMN_4x4_Karo")
    # Structural slab below y=0 (-0.25..-0.02)
    mb.box_ab(0.0, -0.25, 0.0, 4.0, -0.02, 4.0, role="Mat_Koyu")
    # 4x4 beveled architectural tiles sitting cleanly flush at y=0
    gap = 0.014
    for ix in range(4):
        for iz in range(4):
            role = "Mat_Zemin" if (ix + iz) % 2 == 0 else "Mat_Zemin"
            mb.box_ab(ix + gap, -0.02, iz + gap, ix + 1.0 - gap, 0.0, iz + 1.0 - gap, role=role, bevel=0.008)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_ZMN_4x4_Karo.fbx"))


def make_wall_straight(length, name):
    mb = MeshBuilder(name)
    add_wall_segment(mb, 0.0, length, 0.0, 3.5)
    mb.build_and_export(os.path.join(OUT_DIR, f"{name}.fbx"))


def make_wall_door_4m():
    mb = MeshBuilder("SM_DVR_Ic_KapiTek_4m")
    # Opening: x in [1.25, 2.75], y in [0, 2.5]
    add_wall_segment(mb, 0.0, 1.25, 0.0, 3.5)
    add_wall_segment(mb, 2.75, 4.0, 0.0, 3.5)
    add_wall_segment(mb, 1.25, 2.75, 2.5, 3.5, baseboards=False, panels=False)

    # Heavy beveled steel door frame wrapping the 0.25m wall
    mb.box_ab(1.16, 0.0, -0.17, 1.26, 2.58, 0.17, role="Mat_Metal", bevel=0.015)
    mb.box_ab(2.74, 0.0, -0.17, 2.84, 2.58, 0.17, role="Mat_Metal", bevel=0.015)
    mb.box_ab(1.16, 2.49, -0.17, 2.84, 2.61, 0.17, role="Mat_Metal", bevel=0.015)
    # Overhead status accent light strip above lintel
    mb.box_ab(1.75, 2.64, -0.15, 2.25, 2.72, 0.15, role="Mat_Vurgu", bevel=0.01)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_DVR_Ic_KapiTek_4m.fbx"))


def make_wall_window_4m():
    mb = MeshBuilder("SM_DVR_Ic_Pencere_4m")
    # Opening: x in [1.0, 3.0], y in [1.0, 2.2]
    add_wall_segment(mb, 0.0, 1.0, 0.0, 3.5)
    add_wall_segment(mb, 3.0, 4.0, 0.0, 3.5)
    add_wall_segment(mb, 1.0, 3.0, 0.0, 1.0, cornice=False, panels=False)
    add_wall_segment(mb, 1.0, 3.0, 2.2, 3.5, baseboards=False, panels=False)

    # Window sill, surround frame and center mullion
    mb.box_ab(0.92, 0.96, -0.19, 3.08, 1.04, 0.19, role="Mat_Metal", bevel=0.015)
    mb.box_ab(0.92, 2.18, -0.17, 3.08, 2.26, 0.17, role="Mat_Metal", bevel=0.012)
    mb.box_ab(0.94, 1.02, -0.16, 1.04, 2.20, 0.16, role="Mat_Metal", bevel=0.01)
    mb.box_ab(2.96, 1.02, -0.16, 3.06, 2.20, 0.16, role="Mat_Metal", bevel=0.01)
    mb.box_ab(1.97, 1.04, -0.05, 2.03, 2.18, 0.05, role="Mat_Koyu", bevel=0.008)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_DVR_Ic_Pencere_4m.fbx"))


def make_wall_vent_4m():
    mb = MeshBuilder("SM_DVR_Ic_KanalAgzi_4m")
    # Opening: x in [1.25, 2.75], y in [0.0, 1.5]
    add_wall_segment(mb, 0.0, 1.25, 0.0, 3.5)
    add_wall_segment(mb, 2.75, 4.0, 0.0, 3.5)
    add_wall_segment(mb, 1.25, 2.75, 1.5, 3.5, baseboards=False, panels=False)
    # Bolted steel duct collar frame
    mb.box_ab(1.18, 0.0, -0.18, 1.28, 1.58, 0.18, role="Mat_Metal", bevel=0.012)
    mb.box_ab(2.72, 0.0, -0.18, 2.82, 1.58, 0.18, role="Mat_Metal", bevel=0.012)
    mb.box_ab(1.18, 1.48, -0.18, 2.82, 1.58, 0.18, role="Mat_Metal", bevel=0.012)
    mb.box_ab(1.28, 1.58, -0.16, 2.72, 1.66, 0.16, role="Mat_Vurgu", bevel=0.01)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_DVR_Ic_KanalAgzi_4m.fbx"))


def make_corner_column():
    mb = MeshBuilder("SM_DVR_KoseKolonu_Y3.5")
    mb.box_ab(-0.135, 0.0, -0.135, 0.135, 0.18, 0.135, role="Mat_Koyu", bevel=0.015)
    mb.box_ab(-0.125, 0.18, -0.125, 0.125, 3.32, 0.125, role="Mat_Ikincil_Duvar", bevel=0.015)
    mb.box_ab(-0.14, 3.32, -0.14, 0.14, 3.5, 0.14, role="Mat_Metal", bevel=0.015)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_DVR_KoseKolonu_Y3.5.fbx"))


def make_column_square():
    mb = MeshBuilder("SM_SUT_Kare_0.5_Y3.5")
    # Heavy plinth base
    mb.box_ab(-0.30, 0.0, -0.30, 0.30, 0.35, 0.30, role="Mat_Koyu", bevel=0.025)
    mb.box_ab(-0.27, 0.35, -0.27, 0.27, 0.45, 0.27, role="Mat_Metal", bevel=0.015)
    # Main beveled concrete shaft
    mb.box_ab(-0.25, 0.45, -0.25, 0.25, 3.10, 0.25, role="Mat_Duvar", bevel=0.03)
    # Structural corner steel angle guards
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            mb.box(sx * 0.23, 1.75, sz * 0.23, 0.06, 2.55, 0.06, role="Mat_Metal", bevel=0.01)
    # Warning band at chest height
    mb.box_ab(-0.26, 1.15, -0.26, 0.26, 1.28, 0.26, role="Mat_Vurgu", bevel=0.01)
    # Capital collar
    mb.box_ab(-0.31, 3.10, -0.31, 0.31, 3.50, 0.31, role="Mat_Ikincil_Duvar", bevel=0.025)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_SUT_Kare_0.5_Y3.5.fbx"))


def make_column_round():
    mb = MeshBuilder("SM_SUT_Yuvarlak_D0.5_Y3.5")
    # Bolted octagonal base plate
    mb.cylinder(0.0, 0.06, 0.0, 0.34, 0.12, segs=8, role="Mat_Koyu", bevel_caps=0.015)
    mb.cylinder(0.0, 0.22, 0.0, 0.29, 0.20, segs=16, role="Mat_Metal", bevel_caps=0.015)
    # Main cylindrical shaft
    mb.cylinder(0.0, 1.75, 0.0, 0.25, 2.90, segs=16, role="Mat_Duvar")
    # Structural flange rings
    for y in (0.95, 2.55):
        mb.cylinder(0.0, y, 0.0, 0.285, 0.09, segs=16, role="Mat_Metal", bevel_caps=0.012)
    mb.cylinder(0.0, 1.15, 0.0, 0.262, 0.14, segs=16, role="Mat_Vurgu")
    # Top capital flange
    mb.cylinder(0.0, 3.35, 0.0, 0.33, 0.30, segs=12, role="Mat_Metal", bevel_caps=0.02)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_SUT_Yuvarlak_D0.5_Y3.5.fbx"))


def make_door_hinged():
    """Hinge at (0,0,0), leaf extends X: 0..1.5, Y: 0..2.5, Z: -0.04..0.04."""
    mb = MeshBuilder("SM_KPI_Kanat_Tek_1.5x2.5")
    # Outer door frame leaf
    mb.box_ab(0.01, 0.0, -0.04, 1.49, 2.49, 0.04, role="Mat_Metal", bevel=0.012)
    # Kickplate at bottom
    mb.box_ab(0.06, 0.04, -0.052, 1.44, 0.32, 0.052, role="Mat_Koyu", bevel=0.008)
    # Lower armored recessed panel border
    mb.box_ab(0.14, 0.42, -0.05, 1.36, 1.24, 0.05, role="Mat_Ikincil_Duvar", bevel=0.012)
    # Upper vision-slit armored window bezel + glass inset
    mb.box_ab(0.28, 1.48, -0.055, 1.22, 2.22, 0.055, role="Mat_Koyu", bevel=0.012)
    mb.box_ab(0.36, 1.56, -0.06, 1.14, 2.14, 0.06, role="Mat_Vurgu", bevel=0.006)
    # 3 hinge barrels on X=0 edge
    for hy in (0.35, 1.25, 2.15):
        mb.cylinder(0.01, hy, 0.0, 0.032, 0.16, axis='Y', segs=10, role="Mat_Koyu")
    # Lever handle on both sides near X=1.35, Y=1.05
    for side in (-1.0, 1.0):
        mb.box(1.36, 1.05, side * 0.06, 0.07, 0.18, 0.025, role="Mat_Koyu", bevel=0.006)
        mb.box(1.27, 1.05, side * 0.11, 0.18, 0.035, 0.03, role="Mat_Vurgu", bevel=0.006)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_KPI_Kanat_Tek_1.5x2.5.fbx"))


def make_door_sliding():
    """Sliding industrial blast door leaf X: 0..1.5, Y: 0..2.5."""
    mb = MeshBuilder("SM_KPI_Surgulu_1.5x2.5")
    mb.box_ab(0.0, 0.0, -0.055, 1.50, 2.50, 0.055, role="Mat_Metal", bevel=0.015)
    # Heavy horizontal ribs
    for ry in (0.28, 1.25, 2.22):
        mb.box_ab(0.05, ry - 0.07, -0.072, 1.45, ry + 0.07, 0.072, role="Mat_Koyu", bevel=0.012)
    # Recessed hazard stripe strip
    mb.box_ab(0.08, 0.85, -0.068, 1.42, 0.99, 0.068, role="Mat_Vurgu", bevel=0.008)
    # Recessed industrial grip bar
    mb.box_ab(0.18, 1.05, -0.085, 0.25, 1.45, 0.085, role="Mat_Tehlike", bevel=0.008)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_KPI_Surgulu_1.5x2.5.fbx"))


def make_staircase(width, height, name):
    """
    Modular staircase: pivot at bottom-front-center (0,0,0), rises toward +Z.
    Uses 0.25m rise / 0.40m run = 32.0 deg slope (strictly passes LDRules <= 35 deg!).
    """
    mb = MeshBuilder(name)
    steps = int(round(height / 0.25))
    tread_d = 0.40
    total_run = steps * tread_d
    hw = width * 0.5

    # Stepped treads with subtle overhang nosing + solid concrete core underneath
    for i in range(steps):
        y_top = (i + 1) * 0.25
        z0 = i * tread_d
        z1 = (i + 1) * tread_d
        # Solid riser body underneath
        mb.box_ab(-hw + 0.06, 0.0, z0, hw - 0.06, y_top - 0.04, z1, role="Mat_Ikincil_Duvar")
        # Beveled anti-slip tread cap with nosing
        mb.box_ab(-hw + 0.04, y_top - 0.045, z0 - 0.02, hw - 0.04, y_top, z1, role="Mat_Zemin", bevel=0.008)
        # Yellow safety nosing strip on step lip
        mb.box_ab(-hw + 0.10, y_top - 0.012, z0 - 0.022, hw - 0.10, y_top + 0.002, z0 + 0.03, role="Mat_Vurgu")

    # Side steel stringer beams (flush y=0..height, keeping bounding height == stair height so LDRules Rule 18 measures exact 32 deg slope!)
    for side in (-1.0, 1.0):
        sx = side * (hw - 0.04)
        sx0, sx1 = sx - 0.04, sx + 0.04
        stringer_profile = [
            (0.0, 0.0),
            (0.32, 0.0),
            (height, total_run - 0.30),
            (height, total_run),
            (max(0.0, height - 0.30), total_run),
            (0.0, 0.38),
        ]
        mb.extrude_profile_x(sx0, sx1, stringer_profile, role="Mat_Metal")
        # Raised curb accent strip flush with step rise
        curb_profile = [
            (0.28, 0.0),
            (0.36, 0.0),
            (height, total_run - 0.25),
            (height, total_run - 0.32),
        ]
        mb.extrude_profile_x(sx0 - 0.008, sx1 + 0.008, curb_profile, role="Mat_Koyu")

    mb.build_and_export(os.path.join(OUT_DIR, f"{name}.fbx"))


def make_railing_2m():
    """Modular safety railing X: 0..2.0, Y: 0..1.05, centered Z."""
    mb = MeshBuilder("SM_KRK_Korkuluk_2m")
    # Toe kick plate
    mb.box_ab(0.0, 0.0, -0.025, 2.0, 0.12, 0.025, role="Mat_Vurgu", bevel=0.006)
    # Posts
    for px in (0.04, 1.0, 1.96):
        mb.box(px, 0.52, 0.0, 0.055, 1.04, 0.055, role="Mat_Koyu", bevel=0.008)
        mb.box(px, 0.02, 0.0, 0.12, 0.04, 0.12, role="Mat_Metal", bevel=0.006)
    # Top handrail + 2 mid rails
    mb.box_ab(0.0, 0.99, -0.032, 2.0, 1.05, 0.032, role="Mat_Metal", bevel=0.01)
    mb.box_ab(0.0, 0.62, -0.018, 2.0, 0.66, 0.018, role="Mat_Metal", bevel=0.005)
    mb.box_ab(0.0, 0.34, -0.018, 2.0, 0.38, 0.018, role="Mat_Metal", bevel=0.005)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_KRK_Korkuluk_2m.fbx"))


def make_vent_duct_3m():
    """Crouchable ventilation tunnel: X: 0..3.0, outer 1.5x1.5m (Y: 0..1.5, Z: -0.75..0.75), inner 1.25x1.25m."""
    mb = MeshBuilder("SM_HVL_Kanal_Duz_3m")
    t = 0.125
    # Floor, roof, left, right duct walls
    mb.box_ab(0.0, 0.0, -0.75, 3.0, t, 0.75, role="Mat_Metal")
    mb.box_ab(0.0, 1.5 - t, -0.75, 3.0, 1.5, 0.75, role="Mat_Metal")
    mb.box_ab(0.0, t, -0.75, 3.0, 1.5 - t, -0.75 + t, role="Mat_Metal")
    mb.box_ab(0.0, t, 0.75 - t, 3.0, 1.5 - t, 0.75, role="Mat_Metal")
    # External stiffening flange collars at start, mid, end
    for fx in (0.04, 1.5, 2.96):
        mb.box_ab(fx - 0.04, -0.03, -0.79, fx + 0.04, 0.04, 0.79, role="Mat_Koyu", bevel=0.008)
        mb.box_ab(fx - 0.04, 1.46, -0.79, fx + 0.04, 1.53, 0.79, role="Mat_Koyu", bevel=0.008)
        mb.box_ab(fx - 0.04, -0.03, -0.79, fx + 0.04, 1.53, -0.72, role="Mat_Koyu", bevel=0.008)
        mb.box_ab(fx - 0.04, -0.03, 0.72, fx + 0.04, 1.53, 0.79, role="Mat_Koyu", bevel=0.008)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_HVL_Kanal_Duz_3m.fbx"))


def make_ceiling_beam_4m():
    """Exposed structural steel I-beam X: 0..4.0, Y: -0.55..0.0, Z: -0.16..0.16."""
    mb = MeshBuilder("SM_TVN_Kiris_4m")
    # Top & bottom flanges + center web
    mb.box_ab(0.0, -0.07, -0.16, 4.0, 0.0, 0.16, role="Mat_Metal", bevel=0.01)
    mb.box_ab(0.0, -0.55, -0.16, 4.0, -0.48, 0.16, role="Mat_Metal", bevel=0.01)
    mb.box_ab(0.0, -0.48, -0.04, 4.0, -0.07, 0.04, role="Mat_Koyu")
    # Vertical web stiffener ribs
    for rx in (0.04, 1.0, 2.0, 3.0, 3.96):
        mb.box_ab(rx - 0.03, -0.48, -0.14, rx + 0.03, -0.07, 0.14, role="Mat_Metal", bevel=0.006)
    mb.build_and_export(os.path.join(OUT_DIR, "SM_TVN_Kiris_4m.fbx"))


def main():
    make_floor_4x4()
    make_wall_straight(4.0, "SM_DVR_Ic_Duz_4m")
    make_wall_straight(2.0, "SM_DVR_Ic_Duz_2m")
    make_wall_door_4m()
    make_wall_window_4m()
    make_wall_vent_4m()
    make_corner_column()
    make_column_square()
    make_column_round()
    make_door_hinged()
    make_door_sliding()
    make_staircase(2.0, 2.0, "SM_MRD_Duz_G2_Y2")
    make_staircase(2.0, 4.0, "SM_MRD_Duz_G2_Y4")
    make_railing_2m()
    make_vent_duct_3m()
    make_ceiling_beam_4m()
    print("PACK 1 COMPLETE: 16 modular architectural FBX models exported.")


if __name__ == "__main__":
    main()
