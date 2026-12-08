"""
Pack 16 (Claude Istek Listesi P3 + Bonus FPS Arms):
- 3 Articulated Animated Hazard/Mechanism Hero Props -> Assets/_JamKit/AssetPack/Models/08_Hareketli_Nesneler/:
    1. SM_ANM_LazerTuzak  (Base + rotating Rotor + retracting/sweeping crimson Beams, Bool 'Acik')
    2. SM_ANM_CokenKopru  (4.0 x 2.0 m Base frame + hinged Kanat_Sol & Kanat_Sag trapdoor deck halves, Trigger 'Coktu')
    3. SM_ANM_KepenkKapi  (3.2 x 3.0 m shutter housing Base + vertically sliding ribbed Kepenk panel, Bool 'Acik')
- 1 Stylized Maket-Cizgi FPS Viewmodel Arms Rig -> Assets/_JamKit/AssetPack/Models/07_Karakterler/:
    4. CHR_AP_FPS_Kollar  (UpperArm_L, LowerArm_L, Hand_L, UpperArm_R, LowerArm_R, Hand_R around grip (0,0,0), +Z forward)
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder, export_multipart_fbx

PROP_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "08_Hareketli_Nesneler")
)
CHAR_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "07_Karakterler")
)


def build_spinning_laser_trap():
    """
    SM_ANM_LazerTuzak: Brutalist rotating dual-beam security laser trap!
      - Base  (Y: 0..0.95): heavy octagonal armored pedestal with warning collar
      - Rotor (pivot at (0, 0.95, 0)): rotating twin-nozzle emitter head
      - Beams (child of Rotor at (0, 0.14, 0)): glowing crimson 2.6m dual laser rods extending +-X (scales X to 0 when Acik=false!)
    """
    base = MeshBuilder("Base")
    base.cylinder(0.0, 0.08, 0.0, 0.44, 0.16, axis="Y", segs=8, role="Mat_Koyu", bevel_caps=0.018)
    base.cylinder(0.0, 0.48, 0.0, 0.28, 0.66, axis="Y", segs=8, role="Mat_Metal", radius_top=0.22, bevel_caps=0.015)
    base.cylinder(0.0, 0.62, 0.0, 0.27, 0.12, axis="Y", segs=8, role="Mat_Vurgu", bevel_caps=0.008)
    base.cylinder(0.0, 0.88, 0.0, 0.26, 0.14, axis="Y", segs=10, role="Mat_Koyu", bevel_caps=0.012)

    rotor = MeshBuilder("Rotor")
    rotor.cylinder(0.0, 0.14, 0.0, 0.20, 0.26, axis="Y", segs=10, role="Mat_Koyu", bevel_caps=0.015)
    # Twin emitter barrels pointing +X and -X
    rotor.cylinder(0.0, 0.14, 0.0, 0.085, 0.54, axis="X", segs=10, role="Mat_Metal", bevel_caps=0.010)
    for sx in (-0.27, 0.27):
        rotor.cylinder(sx, 0.14, 0.0, 0.065, 0.06, axis="X", segs=10, role="Mat_Tehlike")
    # Spinning amber caution beacon cap on top
    rotor.cylinder(0.0, 0.31, 0.0, 0.10, 0.10, axis="Y", segs=10, role="Mat_Vurgu", radius_top=0.07, bevel_caps=0.010)

    # Beams centered on Rotor/Beams at (0, 0.14, 0) extending -2.8..+2.8 along X!
    beams = MeshBuilder("Beams")
    beams.cylinder(0.0, 0.0, 0.0, 0.036, 5.40, axis="X", segs=8, role="Mat_Tehlike")
    beams.cylinder(0.0, 0.0, 0.0, 0.016, 5.42, axis="X", segs=8, role="Mat_Vurgu")

    export_multipart_fbx(
        os.path.join(PROP_DIR, "SM_ANM_LazerTuzak.fbx"),
        [(base, 0.0), (rotor, 0.95), (beams, 1.09)],
        world_y_range=(0.0, 1.40),
    )


def build_collapsing_bridge():
    """
    SM_ANM_CokenKopru: 4.0m span (X: -2..+2) x 2.0m wide (Z: -1..+1) trapdoor bridge!
    Top walking deck sits flush at Y = 0.00!
      - Base      (stationary heavy abutments & side steel warning frames at X = +-2.0, Z = +-1.0)
      - Kanat_Sol (local pivot at (-1.84, -0.06, 0), deck leaf extending +X 0..1.82)
      - Kanat_Sag (local pivot at (+1.84, -0.06, 0), deck leaf extending -X -1.82..0)
    """
    base = MeshBuilder("Base")
    # Heavy bolted concrete/steel end abutments at X = -1.94 & +1.94
    for sx in (-1.92, 1.92):
        base.box(sx, -0.14, 0.0, 0.24, 0.28, 2.04, role="Mat_Koyu", bevel=0.014)
        base.cylinder(sx - math.copysign(0.08, sx), -0.06, 0.0, 0.042, 1.96, axis="Z", segs=10, role="Mat_Vurgu")
    # Side structural guard rails outside the drop leaves (Z = +-1.02)
    for sz in (-1.02, 1.02):
        base.box(0.0, -0.10, sz, 4.04, 0.20, 0.08, role="Mat_Metal", bevel=0.010)
        for px in (-1.92, 0.0, 1.92):
            base.box(px, 0.42, sz, 0.08, 0.88, 0.08, role="Mat_Koyu", bevel=0.008)
        base.box(0.0, 0.84, sz, 4.04, 0.06, 0.06, role="Mat_Vurgu", bevel=0.006)

    # Left collapsing leaf (pivot at (-1.84, -0.06, 0), spans local X: 0.0..1.81)
    left = MeshBuilder("Kanat_Sol")
    left.box_ab(0.0, -0.08, -0.94, 1.81, 0.06, 0.94, role="Mat_Metal", bevel=0.012)
    for rx in (0.35, 0.90, 1.45):
        left.box_ab(rx - 0.06, 0.055, -0.88, rx + 0.06, 0.068, 0.88, role="Mat_Koyu")
    # Yellow warning fracture seam along center break edge (+X = 1.81)
    left.box_ab(1.66, 0.056, -0.90, 1.81, 0.070, 0.90, role="Mat_Tehlike")

    # Right collapsing leaf (pivot at (+1.84, -0.06, 0), spans local X: -1.81..0.0)
    right = MeshBuilder("Kanat_Sag")
    right.box_ab(-1.81, -0.08, -0.94, 0.0, 0.06, 0.94, role="Mat_Metal", bevel=0.012)
    for rx in (-0.35, -0.90, -1.45):
        right.box_ab(rx - 0.06, 0.055, -0.88, rx + 0.06, 0.068, 0.88, role="Mat_Koyu")
    right.box_ab(-1.81, 0.056, -0.90, -1.66, 0.070, 0.90, role="Mat_Tehlike")

    export_multipart_fbx(
        os.path.join(PROP_DIR, "SM_ANM_CokenKopru.fbx"),
        [(base, 0.0), (left, 0.0), (right, 0.0)],
        world_y_range=(-0.30, 0.95),
    )


def build_rolling_shutter_door():
    """
    SM_ANM_KepenkKapi: 3.2m wide x 3.2m tall armored industrial rolling shutter door!
      - Base   (heavy side steel guide tracks leaving clear 2.5m x 2.55m walk-through + overhead roller drum hood)
      - Kepenk (local pivot at (0,0,0), ribbed steel shutter panel Y: 0..2.58 sliding cleanly +2.50m up into hood!)
    """
    base = MeshBuilder("Base")
    # Heavy side vertical steel guide tracks (X: -1.60..-1.25 and +1.25..+1.60, Y: 0..2.65)
    for sx in (-1.425, 1.425):
        base.box(sx, 1.35, 0.0, 0.35, 2.70, 0.34, role="Mat_Koyu", bevel=0.016)
        base.box(sx, 0.30, 0.0, 0.37, 0.22, 0.36, role="Mat_Vurgu", bevel=0.008)
    # Overhead armored roller-drum hood housing (Y: 2.55..3.20, X: -1.64..+1.64)
    base.box_ab(-1.64, 2.55, -0.24, 1.64, 3.20, 0.24, role="Mat_Koyu", bevel=0.020)
    base.box_ab(-1.50, 2.72, -0.255, 1.50, 2.98, 0.255, role="Mat_Metal", bevel=0.012)
    # Twin status warning lights on overhead hood front & back
    for lx in (-1.20, 1.20):
        base.box(lx, 2.86, 0.0, 0.16, 0.12, 0.53, role="Mat_Tehlike", bevel=0.008)

    # Heavy horizontal corrugated steel rolling shutter panel (`Kepenk`, Y: 0..2.58, X: -1.26..+1.26)
    shutter = MeshBuilder("Kepenk")
    shutter.box_ab(-1.26, 0.0, -0.045, 1.26, 2.58, 0.045, role="Mat_Metal", bevel=0.008)
    # Bottom heavy reinforced bumper bar + yellow/red hazard stripe
    shutter.box_ab(-1.26, 0.0, -0.075, 1.26, 0.16, 0.075, role="Mat_Koyu", bevel=0.010)
    shutter.box_ab(-1.18, 0.18, -0.068, 1.18, 0.32, 0.068, role="Mat_Vurgu", bevel=0.006)
    # 9 horizontal articulated shutter slats creating unmistakable crisp Maket-Cizgi shadow ribs!
    for i in range(9):
        sy = 0.48 + i * 0.225
        shutter.box_ab(-1.24, sy - 0.045, -0.062, 1.24, sy + 0.045, 0.062, role="Mat_Ikincil_Duvar", bevel=0.008)

    export_multipart_fbx(
        os.path.join(PROP_DIR, "SM_ANM_KepenkKapi.fbx"),
        [(base, 0.0), (shutter, 0.0)],
        world_y_range=(0.0, 3.25),
    )


def build_fps_viewmodel_arms():
    """
    CHR_AP_FPS_Kollar: Stylized Maket-Cizgi First-Person Viewmodel Arms!
    Weapon grip origin is at (0, 0, 0) aiming along +Z.
    Articulated 6-part hierarchy (UpperArm_L/LowerArm_L/Hand_L + UpperArm_R/LowerArm_R/Hand_R)
    so weapon poses & reload animations look bold, angular and zero-slop from the FPS camera!
    """
    parts = []
    # Left & Right Forearms + Gloved Hands (local pivots at shoulder/elbow/wrist joints!)
    # Right hand rests near grip (0, -0.02, -0.02); Left hand supports handguard near (-0.06, -0.01, 0.24)
    for side, u_name, l_name, h_name in (
        (-1, "UpperArm_L", "LowerArm_L", "Hand_L"),
        (1, "UpperArm_R", "LowerArm_R", "Hand_R"),
    ):
        ua = MeshBuilder(u_name)
        ua.tapered_box(0.0, 0.0, 0.12, 0.105, 0.105, 0.092, 0.092, 0.26, role="Mat_Karakter", rot_euler_deg=(90.0, 0, 0), bevel=0.014)
        parts.append((ua, 0.15))

        la = MeshBuilder(l_name)
        # Angular tactical sleeve + armored forearm bracer cuff extending +Z (0..0.24)
        la.tapered_box(0.0, 0.0, 0.12, 0.095, 0.095, 0.082, 0.082, 0.24, role="Mat_Koyu", rot_euler_deg=(90.0, 0, 0), bevel=0.014)
        la.box(0.0, 0.035, 0.16, 0.088, 0.032, 0.13, role="Mat_Metal", bevel=0.008)
        la.box(0.0, 0.048, 0.21, 0.065, 0.014, 0.028, role="Mat_Vurgu")
        parts.append((la, 0.18))

        ha = MeshBuilder(h_name)
        # Chunky Maket-Cizgi tactical fingerless/armored glove gripping weapon cleanly!
        ha.tapered_box(0.0, 0.0, 0.04, 0.082, 0.065, 0.075, 0.052, 0.095, role="Mat_Koyu", rot_euler_deg=(90.0, 0, 0), bevel=0.012)
        # Knuckle armor plate + curled fingers block + thumb block
        ha.box(0.0, 0.030, 0.055, 0.078, 0.018, 0.032, role="Mat_Karakter_Ikincil", bevel=0.005)
        ha.box(-side * 0.032, -0.022, 0.075, 0.042, 0.055, 0.048, role="Mat_Koyu", bevel=0.008)
        ha.box(-side * 0.042, 0.024, 0.055, 0.028, 0.026, 0.052, role="Mat_Koyu", rot_euler_deg=(0, side * 18.0, 0), bevel=0.006)
        parts.append((ha, 0.20))

    export_multipart_fbx(
        os.path.join(CHAR_DIR, "CHR_AP_FPS_Kollar.fbx"),
        parts,
        world_y_range=(0.0, 0.40),
    )


def main():
    os.makedirs(PROP_DIR, exist_ok=True)
    os.makedirs(CHAR_DIR, exist_ok=True)
    build_spinning_laser_trap()
    build_collapsing_bridge()
    build_rolling_shutter_door()
    build_fps_viewmodel_arms()
    print("PACK 16 (P3 HAZARDS + FPS ARMS) COMPLETE: 3 animated hazards + FPS arms exported.")


if __name__ == "__main__":
    main()
