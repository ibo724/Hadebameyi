"""
Pack 15a (Claude Istek Listesi P2): Breakable Heavy Enemy Armor Plates & Grenadier Bomb Belt
Exports to Assets/_JamKit/AssetPack/Models/07_Karakterler/:
  1. SM_EQP_ZirhGogus    (0.46 x 0.50 x 0.38 m wrap-around heavy tactical chest armor shell)
  2. SM_EQP_ZirhKask     (0.34 x 0.31 x 0.35 m heavy ballistic visor blast helmet shell)
  3. SM_EQP_BombaKemeri  (diagonal chest bandolier strap with 4 detailed frag grenades across +Z)
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "07_Karakterler")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


def make_chest_armor():
    """
    SM_EQP_ZirhGogus: Exact 0.46 x 0.50 x 0.38 m wrap-around heavy tactical chestplate.
    Bottom-center pivot (0, 0, 0), front +Z, hollow core so it hugs a character torso & breaks off cleanly!
    """
    mb = MeshBuilder("SM_EQP_ZirhGogus")
    # Heavy angled front ballistic sternum plate (+Z: 0.11..0.19)
    mb.tapered_box(0.0, 0.24, 0.145, 0.40, 0.08, 0.45, 0.09, 0.40, role="Mat_Metal", bevel=0.018)
    # Bolted lower abdominal blast flap (+Z)
    mb.box_ab(-0.17, 0.00, 0.125, 0.17, 0.11, 0.185, role="Mat_Koyu", bevel=0.012)
    # High-visibility chest danger chevron stripe + bolt lugs (+Z)
    mb.box_ab(-0.15, 0.30, 0.175, 0.15, 0.36, 0.195, role="Mat_Vurgu", bevel=0.006)
    mb.box_ab(-0.10, 0.17, 0.178, 0.10, 0.26, 0.195, role="Mat_Koyu", bevel=0.008)
    # Heavy rear spine/back armor plate (-Z: -0.19..-0.11)
    mb.tapered_box(0.0, 0.25, -0.145, 0.38, 0.08, 0.44, 0.09, 0.42, role="Mat_Metal", bevel=0.016)
    mb.box_ab(-0.14, 0.16, -0.192, 0.14, 0.36, -0.165, role="Mat_Koyu", bevel=0.010)
    # Armored side cummerbund flank ribs + quick-release latches (X: +-0.19..+-0.23)
    for sx in (-1.0, 1.0):
        mb.box(sx * 0.205, 0.19, 0.0, 0.05, 0.24, 0.28, role="Mat_Koyu", bevel=0.010)
        mb.box(sx * 0.220, 0.19, 0.0, 0.025, 0.09, 0.16, role="Mat_Metal", bevel=0.005)
        # Heavy over-shoulder ballistic yoke straps touching exact Y=0.50!
        mb.box(sx * 0.16, 0.465, 0.0, 0.11, 0.07, 0.32, role="Mat_Siper", bevel=0.012)
    # Raised armored blast collar at rear/sides of neck
    mb.box_ab(-0.17, 0.43, -0.17, 0.17, 0.50, -0.10, role="Mat_Koyu", bevel=0.010)
    mb.build_and_export(p("SM_EQP_ZirhGogus"))


def make_helmet_armor():
    """
    SM_EQP_ZirhKask: Exact 0.34 x 0.31 x 0.35 m heavy ballistic visor blast helmet.
    Bottom-center pivot (0, 0, 0), front +Z, hollow bottom crown so it fits cleanly over a head!
    """
    mb = MeshBuilder("SM_EQP_ZirhKask")
    # Faceted domed crown shell (Y: 0.14..0.31, X: -0.165..0.165, Z: -0.17..0.17)
    mb.tapered_box(0.0, 0.235, -0.005, 0.33, 0.34, 0.25, 0.27, 0.15, role="Mat_Metal", bevel=0.025)
    # Rear neck-guard armored skirt (-Z)
    mb.tapered_box(0.0, 0.095, -0.140, 0.32, 0.06, 0.31, 0.06, 0.18, role="Mat_Koyu", bevel=0.012)
    # Left & right armored ear cheek guards (leaves underside open!)
    for sx in (-1.0, 1.0):
        mb.box(sx * 0.148, 0.10, -0.01, 0.045, 0.18, 0.24, role="Mat_Metal", bevel=0.012)
        mb.cylinder(sx * 0.166, 0.14, 0.02, 0.035, 0.022, axis="X", segs=8, role="Mat_Vurgu")
    # Iconic bolted heavy blast-visor brow shield (+Z front!)
    mb.tapered_box(0.0, 0.135, 0.138, 0.29, 0.075, 0.31, 0.065, 0.16, role="Mat_Koyu", bevel=0.014)
    # Recessed glowing narrow ballistic eye slit (+Z)
    mb.box(0.0, 0.145, 0.172, 0.21, 0.034, 0.018, role="Mat_Tehlike", bevel=0.004)
    # Heavy top welded reinforcement crest fin
    mb.box(0.0, 0.300, -0.01, 0.085, 0.030, 0.24, role="Mat_Siper", bevel=0.008)
    mb.build_and_export(p("SM_EQP_ZirhKask"))


def make_bomb_belt():
    """
    SM_EQP_BombaKemeri: Diagonal grenadier chest bandolier strap with 4 distinct red/metal frag grenades.
    Bottom-center pivot (0, 0, 0), front +Z. Fits cleanly across a character's front chest!
    """
    mb = MeshBuilder("SM_EQP_BombaKemeri")
    # Diagonal heavy leather/kevlar bandolier sash (Y: 0.02..0.38, X: -0.22..+0.22, angled ~34 deg!)
    mb.box(0.0, 0.20, 0.0, 0.52, 0.075, 0.032, role="Mat_Koyu", rot_euler_deg=(0, 0, 34.0), bevel=0.008)
    # Brass shoulder & hip cinch buckles on strap ends
    mb.box(-0.18, 0.075, 0.012, 0.05, 0.085, 0.038, role="Mat_Metal", rot_euler_deg=(0, 0, 34.0), bevel=0.005)
    mb.box(0.18, 0.325, 0.012, 0.05, 0.085, 0.038, role="Mat_Metal", rot_euler_deg=(0, 0, 34.0), bevel=0.005)

    # 4 crisp faceted frag grenades clipped diagonally along the +Z front of the bandolier!
    for i in range(4):
        t = -0.15 + i * 0.10
        gx = t * 1.05
        gy = 0.20 + t * 0.72
        gz = 0.048
        # Metal belt clip bracket
        mb.box(gx, gy + 0.02, 0.022, 0.030, 0.055, 0.032, role="Mat_Metal", bevel=0.004)
        # Grenade pineapple body (crimson `Mat_Tehlike`)
        mb.cylinder(gx, gy, gz, 0.034, 0.078, axis="Y", segs=10, role="Mat_Tehlike", radius_top=0.032, bevel_caps=0.012)
        mb.cylinder(gx, gy, gz, 0.037, 0.014, axis="Y", segs=10, role="Mat_Koyu")
        # Fuse cap + yellow pull-pin ring!
        mb.cylinder(gx, gy + 0.046, gz, 0.015, 0.020, axis="Y", segs=8, role="Mat_Metal")
        mb.cylinder(gx - 0.024, gy + 0.052, gz + 0.008, 0.013, 0.005, axis="Z", segs=8, role="Mat_Vurgu")

    mb.build_and_export(p("SM_EQP_BombaKemeri"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_chest_armor()
    make_helmet_armor()
    make_bomb_belt()
    print("PACK 15a (P2 ARMOR) COMPLETE: 3 breakable armor & grenadier belt FBXs exported.")


if __name__ == "__main__":
    main()
