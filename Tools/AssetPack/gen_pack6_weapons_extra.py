"""
Pack 6: extra stylized FPS weapons for the combat core (Magnum, Sniper, Knife).
Exports to Assets/_JamKit/AssetPack/Models/04_DisMekan_Silah/ next to the Pack 4 weapons.

Same contract as Pack 4 (SM_WPN_*): grip pivot at (0, 0, 0), aiming along +Z, +Y up,
palette role material slots (Mat_Koyu, Mat_Metal, Mat_Vurgu, Mat_Siper, Mat_Tehlike).
Run: blender -b -P Tools/AssetPack/gen_pack6_weapons_extra.py
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "04_DisMekan_Silah")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


def make_magnum():
    """SM_WPN_Magnum: heavy six-shot revolver with a long ribbed barrel and wooden grip."""
    mb = MeshBuilder("SM_WPN_Magnum")
    # Wooden grip with a steel butt cap
    mb.box(0.0, -0.046, -0.022, 0.034, 0.122, 0.050, role="Mat_Siper", rot_euler_deg=(18.0, 0, 0), bevel=0.009)
    mb.box(0.0, -0.107, -0.040, 0.036, 0.016, 0.054, role="Mat_Metal", rot_euler_deg=(18.0, 0, 0), bevel=0.003)
    # Frame
    mb.box_ab(-0.016, 0.010, -0.045, 0.016, 0.074, 0.092, role="Mat_Metal", bevel=0.006)
    # Trigger guard and trigger
    mb.box_ab(-0.010, -0.020, 0.008, 0.010, -0.010, 0.078, role="Mat_Metal")
    mb.box_ab(-0.010, -0.020, 0.068, 0.010, 0.012, 0.078, role="Mat_Metal")
    mb.box(0.0, -0.003, 0.040, 0.007, 0.026, 0.009, role="Mat_Vurgu", rot_euler_deg=(-15.0, 0, 0))
    # Cylinder drum with six chamber mouths
    mb.cylinder(0.0, 0.050, 0.050, 0.031, 0.062, axis="Z", segs=12, role="Mat_Koyu", bevel_caps=0.004)
    for i in range(6):
        a = math.radians(30.0 + i * 60.0)
        mb.cylinder(math.cos(a) * 0.020, 0.050 + math.sin(a) * 0.020, 0.050, 0.0065, 0.064, axis="Z", segs=8, role="Mat_Metal")
    # Hammer spur
    mb.box(0.0, 0.084, -0.038, 0.010, 0.028, 0.018, role="Mat_Koyu", rot_euler_deg=(-32.0, 0, 0), bevel=0.002)
    # Long heavy barrel, ventilated top rib, full underlug and crisp Maket-Cizgi muzzle crown (muzzle tip z = 0.265!)
    mb.cylinder(0.0, 0.055, 0.176, 0.0135, 0.172, axis="Z", segs=12, role="Mat_Metal", bevel_caps=0.0025)
    mb.cylinder(0.0, 0.055, 0.261, 0.0155, 0.008, axis="Z", segs=12, role="Mat_Koyu", bevel_caps=0.002)
    mb.box_ab(-0.0085, 0.066, 0.086, 0.0085, 0.078, 0.264, role="Mat_Koyu", bevel=0.0025)
    mb.box_ab(-0.0115, 0.028, 0.086, 0.0115, 0.047, 0.258, role="Mat_Metal", bevel=0.0035)
    # Ejector rod housing accent
    mb.box_ab(-0.0045, 0.030, 0.086, 0.0045, 0.036, 0.205, role="Mat_Vurgu", bevel=0.001)
    # Crisp beveled sights
    mb.box_ab(-0.0045, 0.078, 0.240, 0.0045, 0.095, 0.260, role="Mat_Vurgu", bevel=0.0015)
    mb.box_ab(-0.0115, 0.074, -0.040, 0.0115, 0.087, -0.024, role="Mat_Koyu", bevel=0.002)
    mb.build_and_export(p("SM_WPN_Magnum"))


def make_sniper():
    """SM_WPN_Sniper: bolt-action marksman rifle with a large scope, cheek rest and folded bipod."""
    mb = MeshBuilder("SM_WPN_Sniper")
    # Pistol grip
    mb.box(0.0, -0.050, -0.020, 0.036, 0.124, 0.052, role="Mat_Koyu", rot_euler_deg=(16.0, 0, 0), bevel=0.006)
    # Long stock with raised cheek rest and butt pad
    mb.box_ab(-0.024, -0.034, -0.430, 0.024, 0.080, -0.060, role="Mat_Siper", bevel=0.010)
    mb.box_ab(-0.026, 0.080, -0.350, 0.026, 0.112, -0.130, role="Mat_Siper", bevel=0.008)
    mb.box_ab(-0.028, -0.055, -0.460, 0.028, 0.096, -0.425, role="Mat_Koyu", bevel=0.006)
    # Receiver
    mb.box_ab(-0.024, 0.020, -0.075, 0.024, 0.092, 0.205, role="Mat_Metal", bevel=0.007)
    # Bolt handle on the right
    mb.cylinder(0.046, 0.072, -0.020, 0.0065, 0.050, axis="X", segs=8, role="Mat_Metal")
    mb.sphere(0.074, 0.072, -0.020, 0.013, role="Mat_Koyu", segs=10, rings=6)
    # Box magazine and trigger guard
    mb.box_ab(-0.018, -0.048, 0.055, 0.018, 0.022, 0.140, role="Mat_Koyu", bevel=0.004)
    mb.box_ab(-0.011, -0.024, -0.005, 0.011, -0.014, 0.060, role="Mat_Koyu")
    # Handguard
    mb.box_ab(-0.027, 0.015, 0.205, 0.027, 0.082, 0.560, role="Mat_Siper", bevel=0.010)
    for rz in (0.27, 0.33, 0.39, 0.45, 0.51):
        mb.box_ab(-0.029, 0.040, rz - 0.010, 0.029, 0.060, rz + 0.010, role="Mat_Koyu")
    # Long barrel and chamfered muzzle brake (exact muzzle tip z = 1.110!)
    mb.cylinder(0.0, 0.056, 0.790, 0.0115, 0.520, axis="Z", segs=12, role="Mat_Metal", bevel_caps=0.002)
    mb.box_ab(-0.022, 0.039, 1.030, 0.022, 0.074, 1.110, role="Mat_Koyu", bevel=0.005)
    for sx in (-0.023, 0.023):
        mb.box_ab(sx - 0.0025, 0.048, 1.045, sx + 0.0025, 0.065, 1.095, role="Mat_Vurgu", bevel=0.001)
    # Scope rings, tube, chamfered bells, turrets and a lens glint
    for rz in (-0.025, 0.165):
        mb.box_ab(-0.0155, 0.092, rz - 0.013, 0.0155, 0.128, rz + 0.013, role="Mat_Koyu", bevel=0.003)
    mb.cylinder(0.0, 0.148, 0.070, 0.020, 0.300, axis="Z", segs=14, role="Mat_Koyu", bevel_caps=0.003)
    mb.cylinder(0.0, 0.148, 0.255, 0.031, 0.075, axis="Z", segs=14, role="Mat_Koyu", radius_top=0.024, bevel_caps=0.004)
    mb.cylinder(0.0, 0.148, -0.105, 0.027, 0.055, axis="Z", segs=14, role="Mat_Koyu", radius_top=0.021, bevel_caps=0.004)
    mb.cylinder(0.0, 0.148, 0.294, 0.028, 0.006, axis="Z", segs=14, role="Mat_Vurgu")
    mb.cylinder(0.0, 0.176, 0.070, 0.0115, 0.022, axis="Y", segs=10, role="Mat_Metal", bevel_caps=0.002)
    mb.cylinder(0.026, 0.148, 0.070, 0.0115, 0.020, axis="X", segs=10, role="Mat_Metal", bevel_caps=0.002)
    # Folded bipod under the handguard
    for sx in (-0.012, 0.012):
        mb.box_ab(sx - 0.0045, 0.004, 0.400, sx + 0.0045, 0.014, 0.640, role="Mat_Koyu", bevel=0.002)
    mb.build_and_export(p("SM_WPN_Sniper"))


def make_knife():
    """SM_WPN_Bicak: tactical combat knife; grip at the origin, blade along +Z."""
    mb = MeshBuilder("SM_WPN_Bicak")
    # Handle with wrap rings and a steel pommel
    mb.box_ab(-0.014, -0.016, -0.105, 0.014, 0.016, 0.006, role="Mat_Koyu", bevel=0.006)
    for rz in (-0.080, -0.055, -0.030):
        mb.box_ab(-0.0155, -0.0175, rz - 0.004, 0.0155, 0.0175, rz + 0.004, role="Mat_Siper")
    mb.box_ab(-0.016, -0.018, -0.120, 0.016, 0.018, -0.104, role="Mat_Metal", bevel=0.004)
    # Cross guard & grip rings with crisp Maket-Cizgi chamfers
    mb.box_ab(-0.019, -0.033, 0.006, 0.019, 0.027, 0.018, role="Mat_Metal", bevel=0.004)
    # Clip-point blade (profile in y, z) and a dark fuller
    blade = [(-0.014, 0.018), (0.013, 0.018), (0.015, 0.125), (0.007, 0.192), (-0.003, 0.212), (-0.014, 0.150)]
    mb.extrude_profile_x(-0.0030, 0.0030, blade, role="Mat_Metal")
    mb.box_ab(-0.0035, 0.000, 0.030, 0.0035, 0.0045, 0.132, role="Mat_Koyu", bevel=0.001)
    # Bright edge accent along the cutting side
    mb.box_ab(-0.0032, -0.0145, 0.030, 0.0032, -0.0105, 0.142, role="Mat_Vurgu")
    mb.build_and_export(p("SM_WPN_Bicak"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_magnum()
    make_sniper()
    make_knife()
    print("PACK 6 COMPLETE: 3 extra weapon FBX models exported.")


if __name__ == "__main__":
    main()
