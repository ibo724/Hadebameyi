"""
Pack 8: 8 Articulated Maket-Cizgi Animated Hero Props (multi-part joint-pivoted FBXs)
Exports to Assets/_JamKit/AssetPack/Models/08_Hareketli_Nesneler/

Each FBX exports clean named sub-parts (e.g. Base + Rotor, Base + Dish, Base + Lid)
at their exact animation pivot origins so Unity AnimationClips drive smooth, snappy,
zero-distortion mechanical and atmospheric motion out of the box!
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder, export_multipart_fbx

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "08_Hareketli_Nesneler")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


def make_ceiling_fan():
    """SM_ANM_TavanFani: Industrial overhead turbine fan (ceiling mount Y=0, Rotor at Y=-0.42)."""
    base = MeshBuilder("Base")
    # Ceiling flange + armored downrod + motor bell
    base.cylinder(0.0, -0.04, 0.0, 0.24, 0.08, axis="Y", segs=8, role="Mat_Koyu", bevel_caps=0.012)
    base.cylinder(0.0, -0.22, 0.0, 0.055, 0.32, axis="Y", segs=8, role="Mat_Metal")
    base.cylinder(0.0, -0.38, 0.0, 0.20, 0.14, axis="Y", segs=10, role="Mat_Koyu", bevel_caps=0.018)
    base.cylinder(0.0, -0.46, 0.0, 0.14, 0.04, axis="Y", segs=10, role="Mat_Vurgu")

    rotor = MeshBuilder("Rotor")
    # Hub centered at (0,0,0) -> placed at Y=-0.42 under Base
    rotor.cylinder(0.0, 0.0, 0.0, 0.16, 0.09, axis="Y", segs=10, role="Mat_Metal", bevel_caps=0.012)
    for i in range(4):
        ang = i * 90.0
        rad = math.radians(ang)
        bx, bz = math.cos(rad) * 0.62, math.sin(rad) * 0.62
        # Angled pitched industrial fan blade with yellow warning tip
        rotor.box(bx, 0.0, bz, 1.02, 0.028, 0.22, role="Mat_Metal", rot_euler_deg=(12.0, -ang, 0.0), bevel=0.008)
        tx, tz = math.cos(rad) * 1.06, math.sin(rad) * 1.06
        rotor.box(tx, 0.0, tz, 0.14, 0.032, 0.23, role="Mat_Vurgu", rot_euler_deg=(12.0, -ang, 0.0), bevel=0.006)
    export_multipart_fbx(p("SM_ANM_TavanFani"), [(base, 0.0), (rotor, -0.42)], world_y_range=(-0.6, 0.0))


def make_radar_antenna():
    """SM_ANM_RadarAnteni: Rooftop rotating tactical radar landmark (3.4m tall, Dish pivot at Y=2.15)."""
    base = MeshBuilder("Base")
    # Stepped octagonal armored bunker plinth + heavy tower mast
    base.tapered_box(0.0, 0.22, 0.0, 1.40, 1.40, 1.15, 1.15, 0.44, role="Mat_Koyu", bevel=0.025)
    base.tapered_box(0.0, 0.95, 0.0, 0.85, 0.85, 0.58, 0.58, 1.08, role="Mat_Metal", bevel=0.022)
    base.cylinder(0.0, 1.80, 0.0, 0.24, 0.66, axis="Y", segs=10, role="Mat_Koyu", bevel_caps=0.015)
    base.box(0.0, 0.92, -0.42, 0.44, 0.52, 0.14, role="Mat_Koyu", bevel=0.012)
    base.box(0.0, 1.04, -0.49, 0.30, 0.10, 0.03, role="Mat_Vurgu")

    dish = MeshBuilder("Dish")
    # Rotating azimuth yoke + faceted parabolic radar dish + glowing feed horn
    dish.cylinder(0.0, 0.10, 0.0, 0.28, 0.22, axis="Y", segs=10, role="Mat_Metal", bevel_caps=0.015)
    dish.box(0.0, 0.44, -0.14, 0.34, 0.56, 0.24, role="Mat_Koyu", bevel=0.018)
    # Wide tilted faceted dish array facing +Z
    dish.tapered_box(0.0, 0.58, 0.12, 1.90, 0.18, 1.65, 0.18, 1.05, role="Mat_Duvar", rot_euler_deg=(-18.0, 0.0, 0.0), bevel=0.025)
    # Dark structural back ribs + bold side wing frames
    for sx in (-0.82, 0.82):
        dish.box(sx, 0.58, 0.16, 0.12, 1.02, 0.24, role="Mat_Koyu", rot_euler_deg=(-18.0, 0.0, 0.0), bevel=0.012)
    # Feed horn boom sticking forward (+Z) with red beacon tip
    dish.cylinder(0.0, 0.66, 0.54, 0.045, 0.72, axis="Z", segs=8, role="Mat_Metal")
    dish.sphere(0.0, 0.68, 0.92, 0.09, 0.09, 0.09, segs=10, rings=6, role="Mat_Tehlike")
    dish.box(0.0, 1.18, 0.0, 0.08, 0.24, 0.08, role="Mat_Vurgu", bevel=0.01)
    export_multipart_fbx(p("SM_ANM_RadarAnteni"), [(base, 0.0), (dish, 2.12)], world_y_range=(0.0, 3.5))


def make_animated_chest():
    """SM_ANM_HazineSandigi_Hareketli: Articulated loot/supply chest (Lid hinges at (0, 0.48, 0.32))."""
    base = MeshBuilder("Base")
    base.tapered_box(0.0, 0.25, 0.0, 1.04, 0.62, 1.12, 0.66, 0.46, role="Mat_Siper", bevel=0.018)
    for sx in (-0.48, 0.48):
        base.box(sx, 0.24, 0.0, 0.09, 0.48, 0.68, role="Mat_Koyu", bevel=0.01)
    # Glowing inner treasure/supply glow tray inside open top!
    base.box_ab(-0.44, 0.36, -0.24, 0.44, 0.45, 0.24, role="Mat_Vurgu")
    base.box(0.0, 0.38, -0.34, 0.18, 0.14, 0.05, role="Mat_Metal", bevel=0.008)

    lid = MeshBuilder("Lid")
    # Lid centered relative to rear hinge (0, 0, 0) extending forward along -Z (0 -> -0.66)!
    lid.tapered_box(0.0, 0.12, -0.33, 1.14, 0.68, 0.96, 0.48, 0.24, role="Mat_Siper", bevel=0.02)
    for sx in (-0.48, 0.0, 0.48):
        lid.tapered_box(sx, 0.13, -0.33, 0.095, 0.70, 0.095, 0.50, 0.26, role="Mat_Koyu", bevel=0.01)
    # Front golden clasp hanging down at Z=-0.66
    lid.box(0.0, 0.02, -0.67, 0.14, 0.14, 0.04, role="Mat_Vurgu", bevel=0.008)
    export_multipart_fbx(p("SM_ANM_HazineSandigi_Hareketli"), [(base, 0.0), (lid, 0.48)], world_y_range=(0.0, 0.76))


def make_laser_gate():
    """SM_ANM_LazerKapi_Bariyer: 2.4m wide sci-fi security laser barrier (Base pylons + retractable Beams)."""
    base = MeshBuilder("Base")
    for sx in (-1.15, 1.15):
        base.tapered_box(sx, 0.12, 0.0, 0.44, 0.44, 0.34, 0.34, 0.24, role="Mat_Koyu", bevel=0.018)
        base.tapered_box(sx, 1.32, 0.0, 0.30, 0.32, 0.24, 0.26, 2.20, role="Mat_Metal", bevel=0.02)
        base.box(sx, 2.48, 0.0, 0.32, 0.16, 0.32, role="Mat_Koyu", bevel=0.015)
        for ey in (0.45, 1.00, 1.55, 2.10):
            base.cylinder(sx * 0.85, ey, 0.0, 0.055, 0.08, axis="X", segs=10, role="Mat_Tehlike")
    # Overhead arch header
    base.box_ab(-1.26, 2.52, -0.16, 1.26, 2.74, 0.16, role="Mat_Koyu", bevel=0.018)
    base.box_ab(-0.55, 2.56, -0.18, 0.55, 2.68, 0.18, role="Mat_Vurgu", bevel=0.006)

    beams = MeshBuilder("Beams")
    # 4 crisp glowing laser barrier bars across X=-1.0..+1.0 (scaled X->0 when disabled!)
    for ey in (0.45, 1.00, 1.55, 2.10):
        beams.cylinder(0.0, ey, 0.0, 0.032, 2.02, axis="X", segs=8, role="Mat_Tehlike")
    export_multipart_fbx(p("SM_ANM_LazerKapi_Bariyer"), [(base, 0.0), (beams, 0.0)], world_y_range=(0.0, 2.74))


def make_piston_press():
    """SM_ANM_PistonPres: Industrial hydraulic crusher hazard (gantry Base + slamming Hammer)."""
    base = MeshBuilder("Base")
    # Floor impact anvil pad
    base.tapered_box(0.0, 0.08, 0.0, 1.80, 1.80, 1.60, 1.60, 0.16, role="Mat_Koyu", bevel=0.02)
    base.box_ab(-0.72, 0.15, -0.72, 0.72, 0.18, 0.72, role="Mat_Vurgu")
    # Twin side armored gantry towers + overhead crosshead
    for sx in (-0.98, 0.98):
        base.tapered_box(sx, 1.75, 0.0, 0.34, 0.52, 0.28, 0.44, 3.50, role="Mat_Metal", bevel=0.02)
    base.box_ab(-1.18, 3.30, -0.32, 1.18, 3.68, 0.32, role="Mat_Koyu", bevel=0.025)

    hammer = MeshBuilder("Hammer")
    # Massive crusher block + hydraulic rod centered at Hammer local (0,0,0) -> placed at Y=2.40!
    hammer.cylinder(0.0, 0.85, 0.0, 0.14, 1.50, axis="Y", segs=12, role="Mat_Metal")
    hammer.tapered_box(0.0, 0.0, 0.0, 1.48, 1.48, 1.32, 1.32, 0.56, role="Mat_Siper", bevel=0.025)
    hammer.box_ab(-0.75, -0.26, -0.75, 0.75, -0.14, 0.75, role="Mat_Tehlike", bevel=0.012)
    hammer.box_ab(-0.75, -0.12, -0.75, 0.75, -0.04, 0.75, role="Mat_Vurgu")
    export_multipart_fbx(p("SM_ANM_PistonPres"), [(base, 0.0), (hammer, 2.40)], world_y_range=(0.0, 3.70))


def make_swinging_lantern():
    """SM_ANM_SallananFener: Hanging gothic/industrial chain lantern (top pivot Y=0)."""
    base = MeshBuilder("Base")
    base.cylinder(0.0, -0.03, 0.0, 0.14, 0.06, axis="Y", segs=8, role="Mat_Koyu", bevel_caps=0.008)

    lantern = MeshBuilder("Lantern")
    # Chain shaft + lantern hood + glowing amber core hanging down from pivot (0,0,0)
    for cy in (-0.14, -0.30, -0.46, -0.62):
        lantern.box(0.0, cy, 0.0, 0.055 if int(abs(cy * 10)) % 2 else 0.022, 0.14, 0.022 if int(abs(cy * 10)) % 2 else 0.055, role="Mat_Metal", bevel=0.004)
    lantern.cylinder(0.0, -0.76, 0.0, 0.22, 0.12, axis="Y", segs=6, role="Mat_Koyu", radius_top=0.06, bevel_caps=0.01)
    lantern.cylinder(0.0, -0.98, 0.0, 0.13, 0.34, axis="Y", segs=6, role="Mat_Vurgu", radius_top=0.17)
    lantern.cylinder(0.0, -1.18, 0.0, 0.07, 0.09, axis="Y", segs=6, role="Mat_Koyu", radius_top=0.14)
    # 6 vertical cage ribs
    for i in range(6):
        a = math.radians(i * 60.0)
        lantern.cylinder(math.cos(a) * 0.17, -0.98, math.sin(a) * 0.17, 0.012, 0.36, axis="Y", segs=5, role="Mat_Koyu")
    export_multipart_fbx(p("SM_ANM_SallananFener"), [(base, 0.0), (lantern, 0.0)], world_y_range=(-1.25, 0.0))


def make_stylized_turret():
    """SM_ANM_GuvenlikTaret_Stilize: Articulated twin-barrel security turret (Base + Head + Barrels)."""
    base = MeshBuilder("Base")
    # Heavy 3-leg armored tripod + central turret ring
    base.cylinder(0.0, 0.72, 0.0, 0.20, 0.42, axis="Y", segs=10, role="Mat_Koyu", bevel_caps=0.015)
    for i in range(3):
        ang = i * 120.0 + 30.0
        rad = math.radians(ang)
        lx, lz = math.cos(rad) * 0.38, math.sin(rad) * 0.38
        base.box(lx, 0.34, lz, 0.14, 0.76, 0.14, role="Mat_Metal", rot_euler_deg=(0, -ang, 28.0), bevel=0.014)
        fx, fz = math.cos(rad) * 0.56, math.sin(rad) * 0.56
        base.tapered_box(fx, 0.05, fz, 0.26, 0.26, 0.18, 0.18, 0.10, role="Mat_Koyu", bevel=0.01)

    head = MeshBuilder("Head")
    # Rotating armored turret pod pivoted at Y=1.08
    head.tapered_box(0.0, 0.14, -0.04, 0.54, 0.66, 0.44, 0.54, 0.36, role="Mat_Karakter", bevel=0.025)
    head.box(0.0, 0.28, -0.14, 0.42, 0.12, 0.32, role="Mat_Koyu", bevel=0.012)
    # Glowing crimson targeting optic eye (+Z front!)
    head.cylinder(0.0, 0.18, 0.30, 0.085, 0.06, axis="Z", segs=12, role="Mat_Koyu", bevel_caps=0.008)
    head.cylinder(0.0, 0.18, 0.335, 0.058, 0.02, axis="Z", segs=12, role="Mat_Tehlike")
    # Side ammo drums
    for sx in (-0.34, 0.34):
        head.cylinder(sx, 0.08, -0.02, 0.13, 0.14, axis="X", segs=10, role="Mat_Vurgu", bevel_caps=0.012)

    barrels = MeshBuilder("Barrels")
    # Twin heavy autocannon barrels extending +Z from local (0,0,0) -> child of Head at (0, 0.06, 0.28)
    for bx in (-0.12, 0.12):
        barrels.cylinder(bx, 0.0, 0.28, 0.042, 0.62, axis="Z", segs=10, role="Mat_Metal")
        barrels.cylinder(bx, 0.0, 0.58, 0.056, 0.10, axis="Z", segs=8, role="Mat_Koyu", bevel_caps=0.008)
    barrels.box(0.0, 0.0, 0.18, 0.32, 0.09, 0.12, role="Mat_Koyu", bevel=0.01)
    export_multipart_fbx(p("SM_ANM_GuvenlikTaret_Stilize"), [(base, 0.0), (head, 0.96), (barrels, 1.02)], world_y_range=(0.0, 1.40))


def make_cargo_lift():
    """SM_ANM_Asansor_Platform: 4x4m industrial hydraulic elevator platform (Base pit + moving Platform)."""
    base = MeshBuilder("Base")
    # Ground anchor frame (4x4m centered at (0,0,0) so it snaps cleanly to grid!)
    base.box_ab(-2.0, 0.0, -2.0, 2.0, 0.10, 2.0, role="Mat_Koyu", bevel=0.015)
    base.cylinder(0.0, 0.18, 0.0, 0.42, 0.26, axis="Y", segs=12, role="Mat_Metal", bevel_caps=0.02)

    plat = MeshBuilder("Platform")
    # 4x4m grated deck slab (top flush at local Y=0.25) with hazard corner posts & rear safety railing
    plat.box_ab(-2.0, 0.0, -2.0, 2.0, 0.25, 2.0, role="Mat_Metal", bevel=0.02)
    plat.box_ab(-1.86, 0.23, -1.86, 1.86, 0.265, 1.86, role="Mat_Koyu")
    # Hazard yellow perimeter bumper strips
    for sz in (-1.96, 1.96):
        plat.box_ab(-1.90, 0.06, sz - 0.05, 1.90, 0.19, sz + 0.05, role="Mat_Vurgu")
    # 4 Corner guardrail posts + left/right safety rails (leaving front/back open for walk-on!)
    for sx in (-1.90, 1.90):
        for sz in (-1.90, 1.90):
            plat.box_ab(sx - 0.06, 0.25, sz - 0.06, sx + 0.06, 1.25, sz + 0.06, role="Mat_Koyu", bevel=0.01)
            plat.box_ab(sx - 0.07, 1.18, sz - 0.07, sx + 0.07, 1.26, sz + 0.07, role="Mat_Vurgu")
        for ry in (0.72, 1.16):
            plat.box_ab(sx - 0.03, ry - 0.03, -1.88, sx + 0.03, ry + 0.03, 1.88, role="Mat_Metal")
    export_multipart_fbx(p("SM_ANM_Asansor_Platform"), [(base, 0.0), (plat, 0.10)], world_y_range=(0.0, 1.40))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_ceiling_fan()
    make_radar_antenna()
    make_animated_chest()
    make_laser_gate()
    make_piston_press()
    make_swinging_lantern()
    make_stylized_turret()
    make_cargo_lift()
    print("PACK 8 COMPLETE: 8 articulated Maket-Cizgi animated hero props exported.")


if __name__ == "__main__":
    main()
