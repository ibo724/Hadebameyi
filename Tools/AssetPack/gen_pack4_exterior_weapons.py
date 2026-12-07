"""
Pack 4: Exterior Props, Cover Nature, Perimeter Fence & Stylized FPS Weapons (12 FBX assets).
Exports to Assets/_JamKit/AssetPack/Models/04_DisMekan_Silah/

Conventions:
- Ground props: bottom-center (0, 0, 0).
- Modular fence SM_DIS_TelCit_4m: bottom-start-center (0, 0, 0), extends +X to 4.0m (matches DVR_* wall pivot).
- Weapons (SM_WPN_*): grip pivot at (0, 0, 0), aiming along +Z forward, +Y up.
- Cover heights: Kaya_Buyuk = 1.08m & CopKonteyneri = 1.14m (LD Rule 1 AlcakSiper: 0.90-1.20m).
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


def make_pine_tree():
    """SM_DIS_Agac_Cam: ~4.6m stylized low-poly pine tree."""
    mb = MeshBuilder("SM_DIS_Agac_Cam")
    # Trunk
    mb.cylinder(0.0, 0.70, 0.0, 0.22, 1.40, axis="Y", segs=7, role="Mat_Siper", radius_top=0.14)
    # 4 tiered stylized foliage cones
    tiers = [
        (1.65, 1.30, 1.25, 0.25),
        (2.50, 1.05, 1.15, 0.18),
        (3.30, 0.78, 1.05, 0.12),
        (4.05, 0.50, 0.95, 0.02),
    ]
    for cy, r_bot, h, r_top in tiers:
        mb.cylinder(0.0, cy, 0.0, r_bot, h, axis="Y", segs=7, role="Mat_Esya", radius_top=r_top)
    mb.build_and_export(p("SM_DIS_Agac_Cam"))


def make_broadleaf_tree():
    """SM_DIS_Agac_Genis: ~4.2m stylized low-poly broadleaf tree."""
    mb = MeshBuilder("SM_DIS_Agac_Genis")
    # Tapered trunk + 2 fork limbs
    mb.cylinder(0.0, 0.95, 0.0, 0.25, 1.90, axis="Y", segs=7, role="Mat_Siper", radius_top=0.16)
    mb.box(-0.28, 1.95, 0.05, 0.16, 0.85, 0.16, role="Mat_Siper", rot_euler_deg=(0, 0, 26.0))
    mb.box(0.28, 1.90, -0.08, 0.15, 0.80, 0.15, role="Mat_Siper", rot_euler_deg=(12.0, 0, -24.0))
    # Faceted stylized canopy clusters
    mb.icosphere(0.0, 3.10, 0.0, 1.15, 0.95, 1.10, subdiv=2, role="Mat_Esya", seed=11, noise=0.12)
    mb.icosphere(-0.72, 2.55, 0.28, 0.78, 0.68, 0.76, subdiv=1, role="Mat_Esya", seed=23, noise=0.12)
    mb.icosphere(0.75, 2.65, -0.25, 0.80, 0.70, 0.78, subdiv=1, role="Mat_Esya", seed=37, noise=0.12)
    mb.icosphere(0.05, 2.65, 0.72, 0.70, 0.60, 0.68, subdiv=1, role="Mat_Esya", seed=41, noise=0.10)
    mb.build_and_export(p("SM_DIS_Agac_Genis"))


def make_large_rock():
    """SM_DIS_Kaya_Buyuk: ~1.90m x 1.08m x 1.25m boulder cover (strictly AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_DIS_Kaya_Buyuk")
    # Main faceted boulder silhouette built with controlled profile + sub-rocks so max Y stays strictly ~1.08m!
    # Base flat at Y=0, crown at Y=1.08
    mb.icosphere(0.0, 0.50, 0.0, 0.86, 0.50, 0.56, subdiv=2, role="Mat_Ikincil_Duvar", seed=7, noise=0.09)
    mb.icosphere(-0.52, 0.42, 0.12, 0.44, 0.40, 0.42, subdiv=1, role="Mat_Ikincil_Duvar", seed=19, noise=0.08)
    mb.icosphere(0.55, 0.36, -0.10, 0.42, 0.34, 0.40, subdiv=1, role="Mat_Zemin", seed=31, noise=0.08)
    # Clamp any vertices below Y=0 or above Y=1.12 cleanly in Blender Z (which is Unity Y!)
    for v in mb.bm.verts:
        if v.co.z < 0.0:
            v.co.z = 0.0
        elif v.co.z > 1.10:
            v.co.z = 1.10
    mb.build_and_export(p("SM_DIS_Kaya_Buyuk"))


def make_small_rock():
    """SM_DIS_Kaya_Kucuk: ~0.90m x 0.48m x 0.78m decorative rock cluster."""
    mb = MeshBuilder("SM_DIS_Kaya_Kucuk")
    mb.icosphere(-0.08, 0.22, 0.0, 0.38, 0.23, 0.34, subdiv=1, role="Mat_Ikincil_Duvar", seed=53, noise=0.11)
    mb.icosphere(0.28, 0.15, 0.14, 0.22, 0.16, 0.20, subdiv=1, role="Mat_Zemin", seed=61, noise=0.10)
    mb.icosphere(0.18, 0.12, -0.22, 0.18, 0.13, 0.17, subdiv=1, role="Mat_Ikincil_Duvar", seed=71, noise=0.10)
    for v in mb.bm.verts:
        if v.co.z < 0.0:
            v.co.z = 0.0
    mb.build_and_export(p("SM_DIS_Kaya_Kucuk"))


def make_park_bench():
    """SM_DIS_Bank: 1.80m x 0.82m x 0.62m stylized courtyard bench."""
    mb = MeshBuilder("SM_DIS_Bank")
    # 3 wooden seat planks
    for sz in (-0.18, -0.02, 0.14):
        mb.box_ab(-0.90, 0.42, sz - 0.06, 0.90, 0.46, sz + 0.06, role="Mat_Siper", bevel=0.008)
    # 2 angled backrest planks
    for by, bz in ((0.60, 0.24), (0.76, 0.28)):
        mb.box(0.0, by, bz, 1.80, 0.11, 0.036, role="Mat_Siper", rot_euler_deg=(-14.0, 0, 0), bevel=0.008)
    # Side metal leg frames + armrests
    for lx in (-0.72, 0.72):
        mb.box_ab(lx - 0.03, 0.0, -0.22, lx + 0.03, 0.42, -0.15, role="Mat_Koyu", bevel=0.006)
        mb.box_ab(lx - 0.03, 0.0, 0.14, lx + 0.03, 0.42, 0.21, role="Mat_Koyu", bevel=0.006)
        mb.box_ab(lx - 0.03, 0.36, -0.24, lx + 0.03, 0.42, 0.24, role="Mat_Koyu", bevel=0.006)
        mb.box(lx, 0.64, 0.24, 0.05, 0.46, 0.05, role="Mat_Koyu", rot_euler_deg=(-14.0, 0, 0), bevel=0.006)
        # Armrest
        mb.box_ab(lx - 0.032, 0.42, -0.20, lx + 0.032, 0.60, -0.15, role="Mat_Koyu", bevel=0.005)
        mb.box_ab(lx - 0.035, 0.58, -0.22, lx + 0.035, 0.63, 0.22, role="Mat_Koyu", bevel=0.008)
    mb.build_and_export(p("SM_DIS_Bank"))


def make_dumpster():
    """SM_DIS_CopKonteyneri: 2.00m x 1.14m x 1.18m industrial dumpster (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_DIS_CopKonteyneri")
    # 4 heavy caster wheels
    for wx in (-0.76, 0.76):
        for wz in (-0.42, 0.42):
            mb.cylinder(wx, 0.07, wz, 0.07, 0.06, axis="X", segs=10, role="Mat_Koyu")
            mb.box_ab(wx - 0.04, 0.08, wz - 0.05, wx + 0.04, 0.14, wz + 0.05, role="Mat_Metal")
    # Tapered trapezoid steel bin body (Y: 0.14 -> 1.06)
    profile = [(0.14, -0.50), (0.14, 0.50), (1.06, 0.56), (1.06, -0.56)]
    mb.extrude_profile_x(-0.96, 0.96, profile, role="Mat_Esya")
    # Top rim lip
    mb.box_ab(-1.00, 1.02, -0.59, 1.00, 1.08, 0.59, role="Mat_Koyu", bevel=0.01)
    # Structural vertical side ribs
    for rx in (-0.64, 0.0, 0.64):
        mb.box_ab(rx - 0.04, 0.18, -0.58, rx + 0.04, 1.02, 0.58, role="Mat_Esya", bevel=0.008)
    # Forklift side pockets
    for sx in (-1.00, 0.94):
        mb.box_ab(sx - 0.04, 0.56, -0.34, sx + 0.10, 0.74, 0.34, role="Mat_Koyu", bevel=0.008)
    # Twin dark hinged plastic lids (max Y = 1.14m strictly!)
    for lx in (-0.48, 0.48):
        mb.box_ab(lx - 0.46, 1.08, -0.56, lx + 0.46, 1.14, 0.56, role="Mat_Koyu", bevel=0.014)
        mb.box_ab(lx - 0.36, 1.13, -0.44, lx + 0.36, 1.155, -0.36, role="Mat_Metal")
    # Hazard stripe on front
    mb.box_ab(-0.84, 0.86, -0.575, 0.84, 0.95, -0.54, role="Mat_Vurgu")
    mb.build_and_export(p("SM_DIS_CopKonteyneri"))


def make_perimeter_fence():
    """SM_DIS_TelCit_4m: 4.0m x 2.40m modular security fence (pivot at bottom-start-center (0,0,0), extends +X)."""
    mb = MeshBuilder("SM_DIS_TelCit_4m")
    # Concrete curb footing
    mb.box_ab(0.0, 0.0, -0.10, 4.0, 0.14, 0.10, role="Mat_Ikincil_Duvar", bevel=0.015)
    # Vertical steel posts at X = 0.05, 2.00, 3.95
    for px in (0.05, 2.00, 3.95):
        mb.cylinder(px, 1.24, 0.0, 0.045, 2.24, axis="Y", segs=8, role="Mat_Koyu")
        # Angled security top bracket (+Z overhang)
        mb.box(px, 2.44, 0.12, 0.05, 0.34, 0.05, role="Mat_Koyu", rot_euler_deg=(36.0, 0, 0))
    # Horizontal top, mid, bottom rails
    for ry in (0.20, 1.25, 2.26):
        mb.cylinder(2.0, ry, 0.0, 0.025, 3.96, axis="X", segs=8, role="Mat_Metal")
    # Top security barbed wire rails along angled brackets
    for wy, wz in ((2.40, 0.10), (2.53, 0.20)):
        mb.cylinder(2.0, wy, wz, 0.012, 3.96, axis="X", segs=6, role="Mat_Vurgu")
    # Stylized geometric vertical & diagonal mesh lattice bars (readable silhouette, low poly!)
    for i in range(1, 16):
        bx = i * 0.25
        if abs(bx - 2.0) < 0.08:
            continue
        mb.box_ab(bx - 0.012, 0.20, -0.012, bx + 0.012, 2.26, 0.012, role="Mat_Metal")
    for ry in (0.72, 1.76):
        mb.box_ab(0.06, ry - 0.012, -0.012, 3.94, ry + 0.012, 0.012, role="Mat_Metal")
    mb.build_and_export(p("SM_DIS_TelCit_4m"))


def make_guard_booth():
    """SM_DIS_Kulube: 2.40m x 2.90m x 2.40m security checkpoint kiosk (YuksekSiper / Landmark)."""
    mb = MeshBuilder("SM_DIS_Kulube")
    # Floor platform
    mb.box_ab(-1.20, 0.0, -1.20, 1.20, 0.16, 1.20, role="Mat_Koyu", bevel=0.015)
    # 4 corner structural columns
    for cx in (-1.08, 1.08):
        for cz in (-1.08, 1.08):
            mb.box_ab(cx - 0.10, 0.16, cz - 0.10, cx + 0.10, 2.60, cz + 0.10, role="Mat_Metal", bevel=0.012)
    # Lower half walls (Y=0.16..1.15) on front (-Z), left (-X), right (+X); full back wall (+Z) with doorway gap on right side?
    # Keep front (-Z), left (-X), right (+X) waist walls with panoramic windows; solid back (+Z)
    mb.box_ab(-1.00, 0.16, -1.12, 1.00, 1.12, -0.98, role="Mat_Duvar", bevel=0.01)
    mb.box_ab(-1.12, 0.16, -1.00, -0.98, 1.12, 1.00, role="Mat_Duvar", bevel=0.01)
    mb.box_ab(0.98, 0.16, -1.00, 1.12, 1.12, 1.00, role="Mat_Duvar", bevel=0.01)
    # Solid back wall (+Z) with accent stripe
    mb.box_ab(-1.00, 0.16, 0.98, 1.00, 2.60, 1.12, role="Mat_Duvar", bevel=0.01)
    # Window sills & upper headers
    mb.box_ab(-1.16, 1.10, -1.16, 1.16, 1.17, -0.94, role="Mat_Koyu", bevel=0.008)
    mb.box_ab(-1.16, 1.10, -1.16, -0.94, 1.17, 1.16, role="Mat_Koyu", bevel=0.008)
    mb.box_ab(0.94, 1.10, -1.16, 1.16, 1.17, 1.16, role="Mat_Koyu", bevel=0.008)
    # Upper window lintels
    mb.box_ab(-1.12, 2.25, -1.12, 1.12, 2.60, -0.98, role="Mat_Ikincil_Duvar")
    mb.box_ab(-1.12, 2.25, -1.12, -0.98, 2.60, 1.12, role="Mat_Ikincil_Duvar")
    mb.box_ab(0.98, 2.25, -1.12, 1.12, 2.60, 1.12, role="Mat_Ikincil_Duvar")
    # Overhanging sloped/beveled roof + warning stripe fascia
    mb.box_ab(-1.42, 2.60, -1.42, 1.42, 2.82, 1.42, role="Mat_Koyu", bevel=0.025)
    mb.box_ab(-1.44, 2.64, -1.44, 1.44, 2.72, 1.44, role="Mat_Vurgu")
    # Roof AC box
    mb.box_ab(-0.45, 2.82, -0.35, 0.45, 3.06, 0.40, role="Mat_Metal", bevel=0.015)
    # Interior security counter
    mb.box_ab(-0.96, 1.02, -0.96, 0.96, 1.09, -0.52, role="Mat_Esya", bevel=0.01)
    mb.build_and_export(p("SM_DIS_Kulube"))


def make_pistol():
    """SM_WPN_Tabanca: stylized FPS tactical pistol (grip pivot (0,0,0), aiming +Z)."""
    mb = MeshBuilder("SM_WPN_Tabanca")
    # Angled ergonomic grip
    mb.box(0.0, -0.04, -0.015, 0.036, 0.13, 0.056, role="Mat_Koyu", rot_euler_deg=(14.0, 0, 0), bevel=0.006)
    mb.box(0.0, -0.105, -0.032, 0.040, 0.018, 0.064, role="Mat_Metal", rot_euler_deg=(14.0, 0, 0), bevel=0.003)
    # Lower frame & rail
    mb.box_ab(-0.018, 0.018, -0.055, 0.018, 0.052, 0.165, role="Mat_Koyu", bevel=0.005)
    # Trigger guard & trigger
    mb.box_ab(-0.011, -0.016, 0.015, 0.011, -0.006, 0.088, role="Mat_Koyu")
    mb.box_ab(-0.011, -0.016, 0.078, 0.011, 0.022, 0.088, role="Mat_Koyu")
    mb.box(0.0, 0.004, 0.045, 0.008, 0.026, 0.010, role="Mat_Vurgu", rot_euler_deg=(-18.0, 0, 0))
    # Upper slide (chunky metallic stylized)
    mb.box_ab(-0.021, 0.046, -0.060, 0.021, 0.088, 0.175, role="Mat_Metal", bevel=0.007)
    # Barrel muzzle tip
    mb.cylinder(0.0, 0.067, 0.185, 0.011, 0.035, axis="Z", segs=12, role="Mat_Koyu")
    # Glowing front & rear iron sights
    mb.box_ab(-0.005, 0.088, 0.152, 0.005, 0.100, 0.168, role="Mat_Vurgu")
    for sx in (-0.013, 0.013):
        mb.box_ab(sx - 0.005, 0.088, -0.052, sx + 0.005, 0.098, -0.038, role="Mat_Vurgu")
    mb.build_and_export(p("SM_WPN_Tabanca"))


def make_rifle():
    """SM_WPN_Tufek: stylized tactical assault carbine (grip pivot (0,0,0), aiming +Z)."""
    mb = MeshBuilder("SM_WPN_Tufek")
    # Pistol grip
    mb.box(0.0, -0.05, -0.015, 0.038, 0.13, 0.054, role="Mat_Koyu", rot_euler_deg=(16.0, 0, 0), bevel=0.006)
    # Trigger guard
    mb.box_ab(-0.012, -0.022, 0.012, 0.012, -0.012, 0.092, role="Mat_Koyu")
    mb.box_ab(-0.012, -0.022, 0.082, 0.012, 0.018, 0.092, role="Mat_Koyu")
    # Main upper + lower receiver
    mb.box_ab(-0.026, 0.015, -0.085, 0.026, 0.098, 0.245, role="Mat_Metal", bevel=0.008)
    # Top Picatinny rail + holographic reflex sight
    mb.box_ab(-0.016, 0.098, -0.065, 0.016, 0.112, 0.440, role="Mat_Koyu", bevel=0.003)
    mb.box_ab(-0.024, 0.112, 0.015, 0.024, 0.162, 0.115, role="Mat_Koyu", bevel=0.006)
    mb.box_ab(-0.016, 0.122, 0.060, 0.016, 0.152, 0.072, role="Mat_Vurgu")
    # Handguard shroud
    mb.box_ab(-0.028, 0.028, 0.240, 0.028, 0.094, 0.510, role="Mat_Koyu", bevel=0.009)
    # Accent side cooling strips
    for sx in (-0.030, 0.030):
        mb.box_ab(sx - 0.003, 0.050, 0.28, sx + 0.003, 0.072, 0.47, role="Mat_Vurgu")
    # Barrel + compensator muzzle brake
    mb.cylinder(0.0, 0.062, 0.575, 0.014, 0.15, axis="Z", segs=12, role="Mat_Metal")
    mb.cylinder(0.0, 0.062, 0.665, 0.020, 0.055, axis="Z", segs=8, role="Mat_Koyu", bevel_caps=0.004)
    # Angled curved magazine
    mb.box(0.0, -0.070, 0.155, 0.032, 0.185, 0.068, role="Mat_Koyu", rot_euler_deg=(-14.0, 0, 0), bevel=0.006)
    mb.box(0.0, -0.152, 0.175, 0.036, 0.022, 0.074, role="Mat_Vurgu", rot_euler_deg=(-14.0, 0, 0))
    # Tactical buttstock
    mb.box_ab(-0.020, 0.036, -0.290, 0.020, 0.088, -0.080, role="Mat_Koyu", bevel=0.006)
    mb.box_ab(-0.024, -0.030, -0.325, 0.024, 0.092, -0.265, role="Mat_Koyu", bevel=0.008)
    mb.box_ab(-0.022, -0.025, -0.338, 0.022, 0.086, -0.320, role="Mat_Metal", bevel=0.005)
    mb.build_and_export(p("SM_WPN_Tufek"))


def make_shotgun():
    """SM_WPN_Pompali: stylized heavy pump-action tactical shotgun (grip pivot (0,0,0), aiming +Z)."""
    mb = MeshBuilder("SM_WPN_Pompali")
    # Angled heavy grip & stock
    mb.box(0.0, -0.045, -0.02, 0.040, 0.125, 0.056, role="Mat_Koyu", rot_euler_deg=(20.0, 0, 0), bevel=0.006)
    mb.box_ab(-0.024, -0.035, -0.30, 0.024, 0.082, -0.07, role="Mat_Siper", bevel=0.01)
    mb.box_ab(-0.026, -0.038, -0.325, 0.026, 0.084, -0.295, role="Mat_Koyu", bevel=0.006)
    # Heavy blocky receiver
    mb.box_ab(-0.030, 0.015, -0.075, 0.030, 0.102, 0.225, role="Mat_Metal", bevel=0.009)
    # Side shell holder with 4 red shotgun shells!
    for i in range(4):
        sz = 0.01 + i * 0.042
        mb.cylinder(-0.035, 0.058, sz, 0.011, 0.052, axis="Y", segs=8, role="Mat_Tehlike")
        mb.cylinder(-0.035, 0.034, sz, 0.0115, 0.014, axis="Y", segs=8, role="Mat_Vurgu")
    # Upper thick barrel + underbarrel tube magazine
    mb.cylinder(0.0, 0.078, 0.45, 0.019, 0.48, axis="Z", segs=12, role="Mat_Koyu")
    mb.cylinder(0.0, 0.038, 0.42, 0.017, 0.42, axis="Z", segs=12, role="Mat_Metal")
    # Chunky ribbed pump forend grip
    mb.box_ab(-0.034, 0.014, 0.28, 0.034, 0.068, 0.49, role="Mat_Siper", bevel=0.012)
    for rz in (0.31, 0.36, 0.41, 0.46):
        mb.box_ab(-0.037, 0.016, rz - 0.008, 0.037, 0.066, rz + 0.008, role="Mat_Koyu")
    # Front sight bead
    mb.box_ab(-0.007, 0.095, 0.655, 0.007, 0.114, 0.680, role="Mat_Vurgu")
    mb.build_and_export(p("SM_WPN_Pompali"))


def make_rocket_launcher():
    """SM_WPN_Roketatar: stylized shoulder-mounted rocket launcher (grip pivot (0,0,0), aiming +Z)."""
    mb = MeshBuilder("SM_WPN_Roketatar")
    # Primary grip + front foregrip
    mb.box(0.0, -0.055, 0.0, 0.044, 0.14, 0.060, role="Mat_Koyu", rot_euler_deg=(12.0, 0, 0), bevel=0.006)
    mb.box(0.0, -0.055, 0.28, 0.042, 0.13, 0.054, role="Mat_Koyu", rot_euler_deg=(-10.0, 0, 0), bevel=0.006)
    # Trigger housing rail
    mb.box_ab(-0.032, 0.008, -0.04, 0.032, 0.056, 0.33, role="Mat_Metal", bevel=0.008)
    # Main cylindrical launch tube
    mb.cylinder(0.0, 0.125, 0.08, 0.076, 1.05, axis="Z", segs=14, role="Mat_Esya")
    # Front & rear reinforced blast collars
    mb.cylinder(0.0, 0.125, 0.58, 0.094, 0.09, axis="Z", segs=12, role="Mat_Koyu", bevel_caps=0.01)
    mb.cylinder(0.0, 0.125, -0.44, 0.096, 0.12, axis="Z", segs=12, role="Mat_Koyu", radius_top=0.080, bevel_caps=0.01)
    # Warning stripe bands
    mb.cylinder(0.0, 0.125, 0.45, 0.079, 0.07, axis="Z", segs=14, role="Mat_Vurgu")
    mb.cylinder(0.0, 0.125, -0.25, 0.079, 0.06, axis="Z", segs=14, role="Mat_Tehlike")
    # Visible protruding rocket warhead nose
    mb.cylinder(0.0, 0.125, 0.67, 0.058, 0.14, axis="Z", segs=12, role="Mat_Tehlike", radius_top=0.014)
    # Side mounted optic scope
    mb.box_ab(-0.115, 0.115, 0.04, -0.065, 0.155, 0.14, role="Mat_Metal")
    mb.cylinder(-0.125, 0.135, 0.09, 0.032, 0.24, axis="Z", segs=12, role="Mat_Koyu", bevel_caps=0.005)
    mb.cylinder(-0.125, 0.135, 0.215, 0.024, 0.012, axis="Z", segs=12, role="Mat_Vurgu")
    mb.build_and_export(p("SM_WPN_Roketatar"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_pine_tree()
    make_broadleaf_tree()
    make_large_rock()
    make_small_rock()
    make_park_bench()
    make_dumpster()
    make_perimeter_fence()
    make_guard_booth()
    make_pistol()
    make_rifle()
    make_shotgun()
    make_rocket_launcher()
    print("PACK 4 COMPLETE: 12 exterior & weapon FBX models exported.")


if __name__ == "__main__":
    main()
