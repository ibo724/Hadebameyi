"""
Pack 12: 2 Additional Iconic Maket-Cizgi Rigged Characters + 2 Articulated Animated Hero Props
- Characters (exported to Assets/_JamKit/AssetPack/Models/07_Karakterler/):
    1. CHR_AP_KeskinNisanci  (Hooded Recon Sniper Scout — asymmetric cloak, triple optic goggles, rangefinder pack)
    2. CHR_AP_PatlayiciMinyon (Volatile Bomb-Carrier Rusher — high-visibility crimson fuel-bomb backpack & blast mask)
  Both share the EXACT 12-bone joint-pivot layout of Pack 7 so all 22 ANM_CHR_* clips work interchangeably!
- Articulated Animated Props (exported to Assets/_JamKit/AssetPack/Models/08_Hareketli_Nesneler/):
    3. SM_ANM_Bariyer_Kollu  (Base + pivoted Arm at (0, 0.92, 0.24) for animated security checkpoint gate)
    4. SM_ANM_Siren_Donen    (Base + spinning Beacon at (0, 0.16, 0) for rotating red industrial alarm strobe)
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder, export_multipart_fbx

CHAR_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "07_Karakterler")
)
PROP_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "08_Hareketli_Nesneler")
)


def build_recon_sniper():
    """CHR_AP_KeskinNisanci: Sleek angular hooded recon sniper with asymmetric mantle & triple-optic visor (1.84m)."""
    parts = []

    # Hips (wy=0.96) — slim waist + angled tactical drop-skirt tail & cartridge belt
    hips = MeshBuilder("Hips")
    hips.tapered_box(0.0, 0.0, 0.0, 0.30, 0.20, 0.33, 0.22, 0.18, role="Mat_Koyu", bevel=0.02)
    # Rear angular recon trench coat flap (-Z)
    hips.tapered_box(0.0, -0.14, -0.12, 0.34, 0.06, 0.28, 0.05, 0.32, role="Mat_Siper", rot_euler_deg=(10.0, 0, 0), bevel=0.014)
    # Utility belt + brass pouches
    hips.box_ab(-0.18, 0.03, -0.12, 0.18, 0.09, 0.12, role="Mat_Metal", bevel=0.008)
    for sx in (-0.17, 0.17):
        hips.box(sx, 0.02, 0.04, 0.06, 0.10, 0.09, role="Mat_Esya", bevel=0.008)
    parts.append((hips, 0.96))

    # Spine (wy=1.10)
    spine = MeshBuilder("Spine")
    spine.tapered_box(0.0, 0.11, 0.0, 0.27, 0.19, 0.33, 0.22, 0.24, role="Mat_Koyu", bevel=0.02)
    # Diagonal ammo bandolier strap across torso
    spine.box(0.0, 0.12, 0.115, 0.26, 0.055, 0.03, role="Mat_Siper", rot_euler_deg=(0, 0, 28.0), bevel=0.006)
    parts.append((spine, 1.10))

    # Chest (wy=1.34) — iconic asymmetric sniper cloak poncho + tall laser-rangefinder antenna pack!
    chest = MeshBuilder("Chest")
    chest.tapered_box(0.0, 0.11, 0.0, 0.32, 0.22, 0.43, 0.26, 0.28, role="Mat_Koyu", bevel=0.025)
    # Asymmetric draped sniper poncho cape over left shoulder & upper chest!
    chest.tapered_box(-0.04, 0.18, 0.0, 0.50, 0.30, 0.38, 0.24, 0.16, role="Mat_Siper", rot_euler_deg=(0, 0, 6.0), bevel=0.022)
    chest.tapered_box(-0.14, 0.04, 0.11, 0.24, 0.05, 0.20, 0.05, 0.22, role="Mat_Siper", rot_euler_deg=(-6.0, 0, 4.0), bevel=0.012)
    # Slim ballistic chest plate + glowing laser telemetry strip
    chest.box(0.06, 0.11, 0.135, 0.18, 0.18, 0.04, role="Mat_Metal", bevel=0.01)
    chest.box(0.06, 0.17, 0.16, 0.10, 0.025, 0.015, role="Mat_Vurgu")
    # Compact rear radio/spotting pack + tall angled whip antenna
    chest.tapered_box(0.0, 0.10, -0.18, 0.24, 0.10, 0.26, 0.12, 0.28, role="Mat_Metal", bevel=0.016)
    chest.cylinder(0.10, 0.42, -0.19, 0.010, 0.48, axis="Y", segs=6, role="Mat_Metal")
    chest.sphere(0.10, 0.66, -0.19, 0.024, 0.024, 0.024, segs=6, rings=4, role="Mat_Vurgu")
    parts.append((chest, 1.34))

    # Head (wy=1.60) — faceted angular sniper cowl + iconic TRIPLE glowing tactical optics!
    head = MeshBuilder("Head")
    head.cylinder(0.0, 0.02, 0.0, 0.062, 0.08, axis="Y", segs=8, role="Mat_Koyu")
    # Angular cowl hood wrapping head
    head.tapered_box(0.0, 0.15, -0.02, 0.26, 0.28, 0.23, 0.25, 0.26, role="Mat_Siper", bevel=0.026)
    # Dark stealth respirator mask front
    head.tapered_box(0.0, 0.12, 0.10, 0.14, 0.07, 0.19, 0.08, 0.18, role="Mat_Koyu", bevel=0.015)
    # Iconic triple glowing optic night-vision pods (+Z front!)
    for ox, oy, rad in ((-0.055, 0.165, 0.032), (0.055, 0.165, 0.032), (0.0, 0.215, 0.028)):
        head.cylinder(ox, oy, 0.135, rad + 0.010, 0.055, axis="Z", segs=10, role="Mat_Metal", bevel_caps=0.006)
        head.cylinder(ox, oy, 0.166, rad * 0.72, 0.015, axis="Z", segs=10, role="Mat_Vurgu")
    parts.append((head, 1.60))

    # Arms (Left has poncho shoulder flap; Right has streamlined shooting pad)
    for side, name_u, name_l in ((-1, "UpperArm_L", "LowerArm_L"), (1, "UpperArm_R", "LowerArm_R")):
        ua = MeshBuilder(name_u)
        if side == -1:
            ua.tapered_box(-0.02, 0.02, 0.0, 0.17, 0.18, 0.19, 0.19, 0.16, role="Mat_Siper", rot_euler_deg=(0, 0, 14.0), bevel=0.02)
        else:
            ua.tapered_box(0.02, 0.01, 0.0, 0.13, 0.14, 0.15, 0.15, 0.12, role="Mat_Metal", rot_euler_deg=(0, 0, -10.0), bevel=0.016)
        ua.tapered_box(0.0, -0.15, 0.0, 0.095, 0.095, 0.12, 0.12, 0.26, role="Mat_Koyu", bevel=0.014)
        parts.append((ua, 1.50))

        la = MeshBuilder(name_l)
        la.tapered_box(0.0, -0.13, 0.0, 0.09, 0.09, 0.11, 0.11, 0.24, role="Mat_Koyu", bevel=0.014)
        la.box(0.0, -0.15, 0.025, 0.10, 0.10, 0.06, role="Mat_Esya", bevel=0.008)
        la.tapered_box(0.0, -0.29, 0.015, 0.085, 0.10, 0.095, 0.095, 0.10, role="Mat_Koyu", bevel=0.014)
        parts.append((la, 1.20))

    # Legs — sleek agile recon boots & knee pads
    for side, name_t, name_s in ((-1, "Thigh_L", "Shin_L"), (1, "Thigh_R", "Shin_R")):
        th = MeshBuilder(name_t)
        th.tapered_box(0.0, -0.21, 0.0, 0.125, 0.135, 0.16, 0.165, 0.42, role="Mat_Koyu", bevel=0.018)
        th.box(0.0, -0.41, 0.075, 0.115, 0.11, 0.05, role="Mat_Metal", bevel=0.01)
        parts.append((th, 0.90))

        sh = MeshBuilder(name_s)
        sh.tapered_box(0.0, -0.19, 0.0, 0.11, 0.115, 0.135, 0.14, 0.36, role="Mat_Siper", bevel=0.016)
        sh.tapered_box(0.0, -0.405, 0.045, 0.14, 0.27, 0.12, 0.21, 0.11, role="Mat_Koyu", bevel=0.015)
        parts.append((sh, 0.46))

    export_multipart_fbx(os.path.join(CHAR_DIR, "CHR_AP_KeskinNisanci.fbx"), parts, world_y_range=(0.0, 2.00))


def build_bomb_rusher():
    """CHR_AP_PatlayiciMinyon: Unmistakable high-urgency demolition rusher with glowing crimson bomb pack (1.80m)."""
    parts = []

    # Hips (wy=0.96)
    hips = MeshBuilder("Hips")
    hips.tapered_box(0.0, 0.0, 0.0, 0.35, 0.24, 0.37, 0.26, 0.19, role="Mat_Koyu", bevel=0.02)
    hips.box_ab(-0.20, 0.02, -0.14, 0.20, 0.10, 0.14, role="Mat_Vurgu", bevel=0.008)
    parts.append((hips, 0.96))

    # Spine (wy=1.10)
    spine = MeshBuilder("Spine")
    spine.tapered_box(0.0, 0.11, 0.0, 0.32, 0.23, 0.38, 0.26, 0.24, role="Mat_Koyu", bevel=0.022)
    parts.append((spine, 1.10))

    # Chest (wy=1.34) — armored bomb vest + MASSIVE volatile crimson fuel-bomb canister pack on back!
    chest = MeshBuilder("Chest")
    chest.tapered_box(0.0, 0.11, 0.0, 0.38, 0.26, 0.48, 0.30, 0.29, role="Mat_Koyu", bevel=0.026)
    # High-contrast chest blast bib + glowing warning core
    chest.tapered_box(0.0, 0.12, 0.14, 0.32, 0.09, 0.38, 0.10, 0.24, role="Mat_Tehlike", bevel=0.016)
    chest.box(0.0, 0.12, 0.195, 0.22, 0.06, 0.03, role="Mat_Vurgu", bevel=0.006)
    # MASSIVE rear volatile bomb barrel strapped diagonally high so players see the silhouette immediately!
    chest.cylinder(0.0, 0.22, -0.26, 0.18, 0.56, axis="Y", segs=12, role="Mat_Tehlike", bevel_caps=0.02)
    for ry in (0.04, 0.22, 0.40):
        chest.cylinder(0.0, ry, -0.26, 0.195, 0.045, axis="Y", segs=12, role="Mat_Koyu", bevel_caps=0.008)
    # Glowing amber warning beacon dome on top of the bomb tank (peaks above shoulders!)
    chest.cylinder(0.0, 0.54, -0.26, 0.085, 0.12, axis="Y", segs=10, role="Mat_Vurgu", radius_top=0.06, bevel_caps=0.012)
    parts.append((chest, 1.34))

    # Head (wy=1.60) — welded brutalist blast-shield visor helmet with fierce glowing slit!
    head = MeshBuilder("Head")
    head.cylinder(0.0, 0.02, 0.0, 0.070, 0.08, axis="Y", segs=8, role="Mat_Koyu")
    head.tapered_box(0.0, 0.14, -0.01, 0.22, 0.24, 0.24, 0.25, 0.23, role="Mat_Koyu", bevel=0.026)
    # Bolted angular front blast faceplate
    head.tapered_box(0.0, 0.14, 0.125, 0.20, 0.06, 0.24, 0.07, 0.22, role="Mat_Metal", bevel=0.016)
    head.box(0.0, 0.16, 0.165, 0.17, 0.036, 0.02, role="Mat_Tehlike")
    # Warning stripe crest on helmet top
    head.box(0.0, 0.265, 0.0, 0.08, 0.045, 0.22, role="Mat_Vurgu", bevel=0.008)
    parts.append((head, 1.60))

    # Arms — chunky insulated demolition gauntlets with red warning cuffs
    for side, name_u, name_l in ((-1, "UpperArm_L", "LowerArm_L"), (1, "UpperArm_R", "LowerArm_R")):
        ua = MeshBuilder(name_u)
        ua.tapered_box(side * 0.02, 0.01, 0.0, 0.17, 0.17, 0.18, 0.18, 0.14, role="Mat_Tehlike", rot_euler_deg=(0, 0, -side * 12.0), bevel=0.018)
        ua.tapered_box(0.0, -0.15, 0.0, 0.115, 0.115, 0.14, 0.14, 0.26, role="Mat_Koyu", bevel=0.016)
        parts.append((ua, 1.50))

        la = MeshBuilder(name_l)
        la.tapered_box(0.0, -0.13, 0.0, 0.12, 0.12, 0.13, 0.13, 0.24, role="Mat_Metal", bevel=0.016)
        la.box(0.0, -0.22, 0.0, 0.135, 0.05, 0.135, role="Mat_Vurgu", bevel=0.006)
        la.tapered_box(0.0, -0.29, 0.015, 0.105, 0.12, 0.115, 0.115, 0.10, role="Mat_Koyu", bevel=0.016)
        parts.append((la, 1.20))

    # Legs — heavy grounded hazard boots
    for side, name_t, name_s in ((-1, "Thigh_L", "Shin_L"), (1, "Thigh_R", "Shin_R")):
        th = MeshBuilder(name_t)
        th.tapered_box(0.0, -0.21, 0.0, 0.15, 0.16, 0.19, 0.19, 0.42, role="Mat_Koyu", bevel=0.02)
        th.box(0.0, -0.41, 0.085, 0.135, 0.12, 0.055, role="Mat_Vurgu", bevel=0.01)
        parts.append((th, 0.90))

        sh = MeshBuilder(name_s)
        sh.tapered_box(0.0, -0.19, 0.0, 0.135, 0.14, 0.155, 0.16, 0.36, role="Mat_Koyu", bevel=0.018)
        sh.tapered_box(0.0, -0.405, 0.045, 0.165, 0.29, 0.145, 0.23, 0.11, role="Mat_Tehlike", bevel=0.016)
        parts.append((sh, 0.46))

    export_multipart_fbx(os.path.join(CHAR_DIR, "CHR_AP_PatlayiciMinyon.fbx"), parts, world_y_range=(0.0, 1.96))


def build_animated_boom_gate():
    """SM_ANM_Bariyer_Kollu: Articulated checkpoint boom gate (Base + pivoted Arm at (0, 0.92, 0.24))."""
    base = MeshBuilder("Base")
    base.tapered_box(0.0, 0.56, 0.0, 0.56, 0.56, 0.44, 0.44, 1.12, role="Mat_Vurgu", bevel=0.02)
    base.box_ab(-0.30, 0.0, -0.30, 0.30, 0.14, 0.30, role="Mat_Koyu", bevel=0.012)
    base.box_ab(-0.25, 1.10, -0.25, 0.25, 1.24, 0.25, role="Mat_Koyu", bevel=0.012)
    # Far catch post at X=3.25
    base.cylinder(3.25, 0.44, 0.24, 0.045, 0.88, axis="Y", segs=8, role="Mat_Metal")
    base.box_ab(3.15, 0.0, 0.14, 3.35, 0.08, 0.34, role="Mat_Koyu")

    # Arm local pivot at (0, 0.92, 0.24) — rotates around local Z (+82 deg to lift up!)
    arm = MeshBuilder("Arm")
    arm.cylinder(0.0, 0.0, 0.0, 0.11, 0.12, axis="Z", segs=10, role="Mat_Koyu", bevel_caps=0.01)
    # Counterweight tail (-X)
    arm.box_ab(-0.42, -0.07, -0.05, 0.0, 0.07, 0.05, role="Mat_Koyu", bevel=0.01)
    # Long red/white alternating gate arm (+X: 0..3.25)
    for i in range(6):
        role = "Mat_Tehlike" if i % 2 == 0 else "Mat_Duvar"
        x0 = 0.04 + i * 0.54
        arm.box_ab(x0, -0.06, -0.04, x0 + 0.54, 0.06, 0.04, role=role, bevel=0.008)

    export_multipart_fbx(
        os.path.join(PROP_DIR, "SM_ANM_Bariyer_Kollu.fbx"),
        [(base, 0.0), (arm, 0.92)],
        world_y_range=(0.0, 1.40),
    )


def build_animated_alarm_siren():
    """SM_ANM_Siren_Donen: Articulated industrial rotating alarm strobe beacon (Base + spinning Beacon at Y=0.16)."""
    base = MeshBuilder("Base")
    base.cylinder(0.0, 0.05, 0.0, 0.24, 0.10, axis="Y", segs=10, role="Mat_Koyu", bevel_caps=0.015)
    base.cylinder(0.0, 0.12, 0.0, 0.18, 0.08, axis="Y", segs=10, role="Mat_Metal", bevel_caps=0.01)
    # 4 protective vertical steel cage ribs arching around the beacon
    for i in range(4):
        a = math.radians(i * 90.0 + 45.0)
        base.cylinder(math.cos(a) * 0.17, 0.28, math.sin(a) * 0.17, 0.014, 0.34, axis="Y", segs=6, role="Mat_Koyu")
    base.cylinder(0.0, 0.45, 0.0, 0.18, 0.035, axis="Y", segs=10, role="Mat_Koyu", bevel_caps=0.008)

    # Beacon local pivot at (0, 0.16, 0) — spins 360 around Y!
    beacon = MeshBuilder("Beacon")
    beacon.cylinder(0.0, 0.12, 0.0, 0.12, 0.24, axis="Y", segs=12, role="Mat_Tehlike", radius_top=0.095, bevel_caps=0.018)
    # Asymmetric dual-reflector lens core sticking slightly out along +Z/-Z so rotation reads unmistakably!
    beacon.box(0.0, 0.12, 0.10, 0.09, 0.16, 0.06, role="Mat_Vurgu", bevel=0.008)
    beacon.box(0.0, 0.12, -0.10, 0.09, 0.16, 0.06, role="Mat_Koyu", bevel=0.008)

    export_multipart_fbx(
        os.path.join(PROP_DIR, "SM_ANM_Siren_Donen.fbx"),
        [(base, 0.0), (beacon, 0.16)],
        world_y_range=(0.0, 0.48),
    )


def main():
    os.makedirs(CHAR_DIR, exist_ok=True)
    os.makedirs(PROP_DIR, exist_ok=True)
    build_recon_sniper()
    build_bomb_rusher()
    build_animated_boom_gate()
    build_animated_alarm_siren()
    print("PACK 12 COMPLETE: 2 new rigged characters + 2 new articulated animated props exported.")


if __name__ == "__main__":
    main()
