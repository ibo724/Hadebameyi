"""
Pack 7: 4 Stylized 'Hadebameyi Maket-Cizgi' Rigged Characters + Stylized Riot Shield
Exports to Assets/_JamKit/AssetPack/Models/07_Karakterler/

Every character shares the EXACT SAME 12-part anatomical joint-pivot tree so ALL 16
skeletal AnimationClips (ANM_CHR_*) & AC_AP_Karakter.controller drive EVERY character
interchangeably (AND align 1-to-1 with JamKit EnemyBody's 11-bone ragdoll/hitbox rig!):

Joint World Y Reference (at standing rest pose, total height ~1.80 - 1.92 m):
  Hips        (0.00, 0.96, 0.00)  -> pelvis + tactical belt / coat tail
  Spine       (0.00, 1.10, 0.00)  -> lower waist / midsection (local +0.14 from Hips)
  Chest       (0.00, 1.34, 0.00)  -> broad tapered armored torso + backpack (local +0.24 from Spine)
  Head        (0.00, 1.60, 0.00)  -> helmet / cowl / optic head (local +0.26 from Chest)
  UpperArm_L  (-0.27, 1.50, 0.00) -> pauldron + tapered bicep extending -Y (local -0.27, +0.16, 0 from Chest)
  LowerArm_L  (-0.27, 1.20, 0.00) -> forearm gauntlet + hand extending -Y (local 0, -0.30, 0 from UpperArm_L)
  UpperArm_R  (+0.27, 1.50, 0.00) -> mirror right
  LowerArm_R  (+0.27, 1.20, 0.00) -> forearm gauntlet + hand (Weapon_R socket at 0, -0.30, 0.05)
  Thigh_L     (-0.12, 0.90, 0.00) -> upper leg + knee guard extending -Y (local -0.12, -0.06, 0 from Hips)
  Shin_L      (-0.12, 0.46, 0.00) -> lower shin + chunky angled boot down to Y=0 (local 0, -0.44, 0 from Thigh_L)
  Thigh_R     (+0.12, 0.90, 0.00) -> mirror right
  Shin_R      (+0.12, 0.46, 0.00) -> mirror right
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder, export_multipart_fbx

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "07_Karakterler")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


def build_tactical_trooper():
    """CHR_AP_TaktikAsker: Heroic angular Maket-Cizgi tactical assault trooper (1.82m)."""
    parts = []

    # Hips (wy=0.96)
    hips = MeshBuilder("Hips")
    hips.tapered_box(0.0, 0.0, 0.0, 0.34, 0.22, 0.36, 0.24, 0.18, role="Mat_Koyu", bevel=0.02)
    # Tactical utility belt & side pouches
    hips.box_ab(-0.19, 0.03, -0.13, 0.19, 0.10, 0.13, role="Mat_Metal", bevel=0.01)
    hips.box_ab(-0.04, 0.03, -0.145, 0.04, 0.10, -0.11, role="Mat_Vurgu", bevel=0.006)
    for sx in (-0.20, 0.20):
        hips.box(sx, 0.02, 0.02, 0.07, 0.11, 0.10, role="Mat_Siper", bevel=0.01)
    parts.append((hips, 0.96))

    # Spine (wy=1.10)
    spine = MeshBuilder("Spine")
    spine.tapered_box(0.0, 0.11, 0.0, 0.30, 0.21, 0.36, 0.24, 0.24, role="Mat_Karakter", bevel=0.022)
    spine.box(0.0, 0.10, -0.12, 0.24, 0.14, 0.04, role="Mat_Koyu", bevel=0.008)
    parts.append((spine, 1.10))

    # Chest (wy=1.34) - broad heroic angular chest plate + tactical pack & comm whip
    chest = MeshBuilder("Chest")
    chest.tapered_box(0.0, 0.11, 0.0, 0.36, 0.24, 0.48, 0.28, 0.28, role="Mat_Karakter", bevel=0.028)
    # Angled armored chest rig slab (+Z front!)
    chest.tapered_box(0.0, 0.12, 0.12, 0.30, 0.08, 0.38, 0.10, 0.24, role="Mat_Karakter_Ikincil", bevel=0.016)
    # 3 Chest magazine pouches + glowing rank badge
    for mx in (-0.09, 0.0, 0.09):
        chest.box(mx, 0.04, 0.175, 0.065, 0.11, 0.05, role="Mat_Koyu", bevel=0.008)
    chest.box(0.11, 0.18, 0.17, 0.07, 0.035, 0.02, role="Mat_Vurgu")
    # Armored collar gorget
    chest.tapered_box(0.0, 0.24, -0.02, 0.26, 0.22, 0.22, 0.20, 0.08, role="Mat_Koyu", bevel=0.012)
    # Compact rear tactical backpack + left shoulder comm antenna
    chest.tapered_box(0.0, 0.10, -0.19, 0.26, 0.12, 0.30, 0.14, 0.30, role="Mat_Koyu", bevel=0.02)
    chest.box(0.0, 0.18, -0.265, 0.20, 0.05, 0.03, role="Mat_Vurgu", bevel=0.005)
    chest.cylinder(-0.12, 0.34, -0.20, 0.012, 0.26, axis="Y", segs=6, role="Mat_Metal")
    parts.append((chest, 1.34))

    # Head (wy=1.60) - angular chamfered tactical helmet + bold glowing visor
    head = MeshBuilder("Head")
    head.cylinder(0.0, 0.02, 0.0, 0.068, 0.08, axis="Y", segs=10, role="Mat_Koyu")
    # Faceted skull/jaw core + overhanging angular combat helmet shell
    head.tapered_box(0.0, 0.14, 0.0, 0.18, 0.20, 0.23, 0.25, 0.22, role="Mat_Koyu", bevel=0.028)
    head.tapered_box(0.0, 0.20, -0.01, 0.25, 0.27, 0.21, 0.23, 0.14, role="Mat_Karakter", bevel=0.026)
    # Crisp glowing wrap-around tactical visor (+Z front!)
    head.box(0.0, 0.155, 0.118, 0.19, 0.062, 0.045, role="Mat_Vurgu", bevel=0.008)
    # Helmet crest fin & ear comms
    head.box(0.0, 0.275, -0.01, 0.05, 0.04, 0.19, role="Mat_Karakter_Ikincil", bevel=0.008)
    for sx in (-0.13, 0.13):
        head.cylinder(sx, 0.15, -0.01, 0.042, 0.035, axis="X", segs=8, role="Mat_Metal")
    parts.append((head, 1.60))

    # Arms (Left & Right)
    for side, name_u, name_l in ((-1, "UpperArm_L", "LowerArm_L"), (1, "UpperArm_R", "LowerArm_R")):
        ua = MeshBuilder(name_u)
        # Angular flared shoulder pauldron
        ua.tapered_box(side * 0.02, 0.01, 0.0, 0.17, 0.17, 0.19, 0.19, 0.14, role="Mat_Karakter_Ikincil", rot_euler_deg=(0, 0, -side * 12.0), bevel=0.02)
        ua.tapered_box(0.0, -0.15, 0.0, 0.11, 0.11, 0.14, 0.14, 0.26, role="Mat_Karakter", bevel=0.016)
        ua.sphere(0.0, -0.29, 0.0, 0.062, 0.062, 0.062, segs=8, rings=6, role="Mat_Koyu")
        parts.append((ua, 1.50))

        la = MeshBuilder(name_l)
        la.tapered_box(0.0, -0.13, 0.0, 0.105, 0.105, 0.125, 0.125, 0.24, role="Mat_Koyu", bevel=0.016)
        # Armored wrist bracer accent + chunky glove fist
        la.box(0.0, -0.16, 0.03, 0.115, 0.12, 0.07, role="Mat_Metal", bevel=0.01)
        la.tapered_box(0.0, -0.29, 0.015, 0.095, 0.11, 0.105, 0.105, 0.10, role="Mat_Koyu", bevel=0.015)
        parts.append((la, 1.20))

    # Legs (Left & Right)
    for side, name_t, name_s in ((-1, "Thigh_L", "Shin_L"), (1, "Thigh_R", "Shin_R")):
        th = MeshBuilder(name_t)
        th.tapered_box(0.0, -0.21, 0.0, 0.14, 0.15, 0.18, 0.18, 0.42, role="Mat_Karakter", bevel=0.02)
        # Tactical thigh holster/plate on outer thigh
        th.box(side * 0.085, -0.18, 0.0, 0.04, 0.16, 0.12, role="Mat_Koyu", bevel=0.008)
        # Angular knee guard (+Z front!)
        th.box(0.0, -0.41, 0.085, 0.13, 0.12, 0.055, role="Mat_Karakter_Ikincil", bevel=0.012)
        parts.append((th, 0.90))

        sh = MeshBuilder(name_s)
        sh.tapered_box(0.0, -0.19, 0.0, 0.125, 0.13, 0.15, 0.155, 0.36, role="Mat_Koyu", bevel=0.018)
        # Shin armor plate
        sh.tapered_box(0.0, -0.18, 0.065, 0.11, 0.045, 0.13, 0.055, 0.28, role="Mat_Metal", bevel=0.01)
        # Chunky angled combat boot touching exact Y=-0.46 (world Y=0.00!)
        sh.tapered_box(0.0, -0.405, 0.045, 0.155, 0.28, 0.135, 0.22, 0.11, role="Mat_Koyu", bevel=0.016)
        sh.box(0.0, -0.445, 0.05, 0.16, 0.03, 0.29, role="Mat_Metal", bevel=0.005)
        parts.append((sh, 0.46))

    export_multipart_fbx(p("CHR_AP_TaktikAsker"), parts, world_y_range=(0.0, 1.88))


def build_heavy_juggernaut():
    """CHR_AP_AgirZirhli: Hulking brutalist heavy juggernaut enforcer (1.92m)."""
    parts = []

    hips = MeshBuilder("Hips")
    hips.tapered_box(0.0, 0.0, 0.0, 0.42, 0.28, 0.44, 0.30, 0.22, role="Mat_Koyu", bevel=0.025)
    # Armored front groin tasset plate
    hips.tapered_box(0.0, -0.05, 0.16, 0.18, 0.06, 0.26, 0.07, 0.24, role="Mat_Metal", bevel=0.015)
    parts.append((hips, 0.96))

    spine = MeshBuilder("Spine")
    spine.tapered_box(0.0, 0.11, 0.0, 0.38, 0.28, 0.46, 0.32, 0.25, role="Mat_Koyu", bevel=0.025)
    parts.append((spine, 1.10))

    chest = MeshBuilder("Chest")
    # Massive brutalist slab chest & hunch cowl
    chest.tapered_box(0.0, 0.13, 0.0, 0.46, 0.32, 0.62, 0.38, 0.34, role="Mat_Metal", bevel=0.035)
    chest.tapered_box(0.0, 0.14, 0.17, 0.40, 0.12, 0.48, 0.14, 0.28, role="Mat_Siper", bevel=0.02)
    # Bold red danger armor chevrons
    chest.box(0.0, 0.18, 0.24, 0.34, 0.065, 0.03, role="Mat_Tehlike", bevel=0.006)
    # Tall blast collar framing the helmet
    chest.tapered_box(0.0, 0.30, -0.04, 0.44, 0.32, 0.48, 0.34, 0.14, role="Mat_Koyu", bevel=0.02)
    # Heavy rear reactor/ammo pack with twin exhaust vents
    chest.tapered_box(0.0, 0.14, -0.25, 0.38, 0.18, 0.42, 0.22, 0.38, role="Mat_Koyu", bevel=0.025)
    for sx in (-0.14, 0.14):
        chest.cylinder(sx, 0.34, -0.26, 0.045, 0.14, axis="Y", segs=8, role="Mat_Tehlike", bevel_caps=0.008)
    parts.append((chest, 1.34))

    head = MeshBuilder("Head")
    # Chunky welded blast-bucket juggernaut helmet
    head.tapered_box(0.0, 0.15, 0.0, 0.24, 0.26, 0.27, 0.28, 0.26, role="Mat_Metal", bevel=0.03)
    head.box(0.0, 0.17, 0.135, 0.22, 0.09, 0.05, role="Mat_Koyu", bevel=0.01)
    # Twin glowing red armored eye slits
    head.box(0.0, 0.175, 0.162, 0.17, 0.032, 0.02, role="Mat_Tehlike")
    head.box(0.0, 0.285, 0.0, 0.12, 0.045, 0.22, role="Mat_Siper", bevel=0.01)
    parts.append((head, 1.60))

    for side, name_u, name_l in ((-1, "UpperArm_L", "LowerArm_L"), (1, "UpperArm_R", "LowerArm_R")):
        ua = MeshBuilder(name_u)
        # Huge flared asymmetric brutalist pauldrons!
        ua.tapered_box(side * 0.06, 0.04, 0.0, 0.24, 0.25, 0.28, 0.28, 0.22, role="Mat_Siper", rot_euler_deg=(0, 0, -side * 16.0), bevel=0.028)
        ua.box(side * 0.17, 0.04, 0.0, 0.04, 0.12, 0.22, role="Mat_Tehlike", rot_euler_deg=(0, 0, -side * 16.0))
        ua.tapered_box(0.0, -0.16, 0.0, 0.14, 0.14, 0.17, 0.17, 0.26, role="Mat_Koyu", bevel=0.018)
        parts.append((ua, 1.50))

        la = MeshBuilder(name_l)
        la.tapered_box(0.0, -0.14, 0.0, 0.15, 0.15, 0.17, 0.17, 0.26, role="Mat_Metal", bevel=0.02)
        la.tapered_box(0.0, -0.29, 0.02, 0.13, 0.14, 0.13, 0.13, 0.11, role="Mat_Koyu", bevel=0.018)
        parts.append((la, 1.20))

    for side, name_t, name_s in ((-1, "Thigh_L", "Shin_L"), (1, "Thigh_R", "Shin_R")):
        th = MeshBuilder(name_t)
        th.tapered_box(0.0, -0.21, 0.0, 0.18, 0.19, 0.22, 0.22, 0.42, role="Mat_Koyu", bevel=0.024)
        th.tapered_box(0.0, -0.40, 0.10, 0.16, 0.07, 0.19, 0.08, 0.16, role="Mat_Metal", bevel=0.015)
        parts.append((th, 0.90))

        sh = MeshBuilder(name_s)
        sh.tapered_box(0.0, -0.18, 0.0, 0.19, 0.20, 0.17, 0.18, 0.36, role="Mat_Metal", bevel=0.022)
        sh.tapered_box(0.0, -0.40, 0.05, 0.20, 0.32, 0.17, 0.26, 0.12, role="Mat_Koyu", bevel=0.02)
        parts.append((sh, 0.46))

    export_multipart_fbx(p("CHR_AP_AgirZirhli"), parts, world_y_range=(0.0, 1.94))


def build_horror_stalker():
    """CHR_AP_KorkuGolge: Tall hooded occult stalker / shadow cultist (1.86m)."""
    parts = []

    hips = MeshBuilder("Hips")
    # Tapered tattered robe skirt over hips
    hips.tapered_box(0.0, -0.04, 0.0, 0.40, 0.30, 0.30, 0.22, 0.28, role="Mat_Koyu", bevel=0.022)
    # Ritual sash & brass buckle
    hips.box(0.0, 0.05, 0.0, 0.33, 0.07, 0.24, role="Mat_Tehlike", bevel=0.01)
    hips.box(0.0, 0.05, 0.125, 0.08, 0.08, 0.03, role="Mat_Vurgu", bevel=0.008)
    parts.append((hips, 0.96))

    spine = MeshBuilder("Spine")
    spine.tapered_box(0.0, 0.11, 0.0, 0.26, 0.19, 0.32, 0.22, 0.24, role="Mat_Koyu", bevel=0.02)
    parts.append((spine, 1.10))

    chest = MeshBuilder("Chest")
    # Draped angular cultist mantle shoulders & crimson stole
    chest.tapered_box(0.0, 0.11, 0.0, 0.30, 0.21, 0.44, 0.26, 0.28, role="Mat_Koyu", bevel=0.025)
    chest.tapered_box(0.0, 0.20, 0.0, 0.50, 0.30, 0.38, 0.24, 0.14, role="Mat_Karakter_Ikincil", bevel=0.022)
    # Hanging ritual stole tabard (+Z front!)
    chest.box(0.0, 0.04, 0.14, 0.12, 0.30, 0.03, role="Mat_Tehlike", bevel=0.006)
    chest.box(0.0, 0.12, 0.16, 0.04, 0.14, 0.02, role="Mat_Vurgu")
    parts.append((chest, 1.34))

    head = MeshBuilder("Head")
    # Tall dramatic angular pointed hood framing a pale stark ceramic mask!
    head.tapered_box(0.0, 0.14, -0.02, 0.28, 0.30, 0.22, 0.26, 0.26, role="Mat_Koyu", bevel=0.025)
    # Pointed hood peak angling slightly backward
    head.tapered_box(0.0, 0.30, -0.06, 0.20, 0.22, 0.05, 0.08, 0.16, role="Mat_Koyu", rot_euler_deg=(-18.0, 0, 0), bevel=0.015)
    # Stark pale angular mask plate (+Z front!)
    head.tapered_box(0.0, 0.14, 0.11, 0.13, 0.05, 0.18, 0.06, 0.20, role="Mat_Duvar", bevel=0.014)
    # Twin eerie glowing eyes
    for ex in (-0.045, 0.045):
        head.box(ex, 0.165, 0.142, 0.036, 0.022, 0.018, role="Mat_Tehlike")
    parts.append((head, 1.60))

    for side, name_u, name_l in ((-1, "UpperArm_L", "LowerArm_L"), (1, "UpperArm_R", "LowerArm_R")):
        ua = MeshBuilder(name_u)
        ua.tapered_box(0.0, -0.14, 0.0, 0.11, 0.12, 0.15, 0.16, 0.30, role="Mat_Koyu", bevel=0.018)
        parts.append((ua, 1.50))

        la = MeshBuilder(name_l)
        # Flared robe sleeve + gaunt dark clawed hand
        la.tapered_box(0.0, -0.12, 0.0, 0.16, 0.16, 0.10, 0.10, 0.24, role="Mat_Karakter_Ikincil", bevel=0.018)
        la.tapered_box(0.0, -0.28, 0.02, 0.075, 0.09, 0.085, 0.085, 0.12, role="Mat_Duvar", bevel=0.012)
        # 3 sharp stylized claws
        for cx in (-0.024, 0.0, 0.024):
            la.cylinder(cx, -0.35, 0.04, 0.010, 0.08, axis="Y", segs=5, role="Mat_Koyu", radius_top=0.002)
        parts.append((la, 1.20))

    for side, name_t, name_s in ((-1, "Thigh_L", "Shin_L"), (1, "Thigh_R", "Shin_R")):
        th = MeshBuilder(name_t)
        th.tapered_box(0.0, -0.21, 0.0, 0.12, 0.13, 0.16, 0.17, 0.42, role="Mat_Koyu", bevel=0.018)
        parts.append((th, 0.90))

        sh = MeshBuilder(name_s)
        sh.tapered_box(0.0, -0.19, 0.0, 0.105, 0.11, 0.12, 0.125, 0.36, role="Mat_Koyu", bevel=0.015)
        sh.tapered_box(0.0, -0.41, 0.04, 0.13, 0.26, 0.11, 0.19, 0.10, role="Mat_Koyu", bevel=0.014)
        parts.append((sh, 0.46))

    export_multipart_fbx(p("CHR_AP_KorkuGolge"), parts, world_y_range=(0.0, 1.96))


def build_security_bot():
    """CHR_AP_GuvenlikBotu: Stylized retro-futuristic bipedal security mech (1.84m)."""
    parts = []

    hips = MeshBuilder("Hips")
    hips.cylinder(0.0, 0.0, 0.0, 0.14, 0.16, axis="X", segs=10, role="Mat_Koyu", bevel_caps=0.015)
    hips.tapered_box(0.0, 0.02, 0.0, 0.28, 0.20, 0.24, 0.18, 0.18, role="Mat_Metal", bevel=0.018)
    parts.append((hips, 0.96))

    spine = MeshBuilder("Spine")
    # Exposed central hydraulic spine piston + side cables
    spine.cylinder(0.0, 0.12, 0.0, 0.075, 0.24, axis="Y", segs=10, role="Mat_Koyu")
    for sx in (-0.095, 0.095):
        spine.cylinder(sx, 0.12, -0.02, 0.028, 0.22, axis="Y", segs=8, role="Mat_Metal")
    parts.append((spine, 1.10))

    chest = MeshBuilder("Chest")
    # Chamfered geometric industrial mech torso with glowing reactor core vent
    chest.tapered_box(0.0, 0.12, 0.0, 0.32, 0.24, 0.46, 0.30, 0.30, role="Mat_Duvar", bevel=0.03)
    chest.box(0.0, 0.13, 0.145, 0.22, 0.14, 0.05, role="Mat_Koyu", bevel=0.01)
    chest.cylinder(0.0, 0.13, 0.172, 0.058, 0.03, axis="Z", segs=12, role="Mat_Vurgu")
    # Rear twin cooling fins + battery cells
    chest.box(0.0, 0.12, -0.18, 0.28, 0.24, 0.12, role="Mat_Metal", bevel=0.016)
    for sx in (-0.09, 0.09):
        chest.cylinder(sx, 0.12, -0.24, 0.04, 0.18, axis="Y", segs=10, role="Mat_Vurgu")
    parts.append((chest, 1.34))

    head = MeshBuilder("Head")
    head.cylinder(0.0, 0.02, 0.0, 0.052, 0.09, axis="Y", segs=10, role="Mat_Koyu")
    # Iconic boxy retro-tech camera head + glowing cyclops optic lens + dual ear fins!
    head.tapered_box(0.0, 0.14, 0.02, 0.22, 0.22, 0.19, 0.20, 0.20, role="Mat_Metal", bevel=0.022)
    head.cylinder(0.0, 0.14, 0.135, 0.068, 0.05, axis="Z", segs=14, role="Mat_Koyu", bevel_caps=0.008)
    head.cylinder(0.0, 0.14, 0.165, 0.048, 0.02, axis="Z", segs=14, role="Mat_Tehlike")
    # Asymmetric scanner antenna ear
    head.box(-0.13, 0.19, -0.02, 0.035, 0.16, 0.07, role="Mat_Vurgu", bevel=0.006)
    head.cylinder(0.11, 0.28, -0.04, 0.012, 0.18, axis="Y", segs=6, role="Mat_Koyu")
    parts.append((head, 1.60))

    for side, name_u, name_l in ((-1, "UpperArm_L", "LowerArm_L"), (1, "UpperArm_R", "LowerArm_R")):
        ua = MeshBuilder(name_u)
        ua.cylinder(0.0, 0.0, 0.0, 0.078, 0.12, axis="X", segs=10, role="Mat_Koyu", bevel_caps=0.012)
        ua.tapered_box(side * 0.02, 0.02, 0.0, 0.15, 0.16, 0.17, 0.16, 0.12, role="Mat_Duvar", bevel=0.016)
        ua.cylinder(0.0, -0.15, 0.0, 0.052, 0.24, axis="Y", segs=10, role="Mat_Metal")
        ua.cylinder(0.0, -0.29, 0.0, 0.062, 0.10, axis="X", segs=10, role="Mat_Koyu")
        parts.append((ua, 1.50))

        la = MeshBuilder(name_l)
        la.tapered_box(0.0, -0.13, 0.0, 0.115, 0.12, 0.10, 0.105, 0.23, role="Mat_Duvar", bevel=0.016)
        # Mechanical 2-prong gripper claw
        la.box(0.0, -0.26, 0.01, 0.10, 0.05, 0.09, role="Mat_Koyu", bevel=0.008)
        for cx in (-0.035, 0.035):
            la.box(cx, -0.32, 0.03, 0.025, 0.09, 0.055, role="Mat_Metal", bevel=0.004)
        parts.append((la, 1.20))

    for side, name_t, name_s in ((-1, "Thigh_L", "Shin_L"), (1, "Thigh_R", "Shin_R")):
        th = MeshBuilder(name_t)
        th.cylinder(0.0, 0.0, 0.0, 0.075, 0.12, axis="X", segs=10, role="Mat_Koyu")
        th.tapered_box(0.0, -0.21, 0.0, 0.13, 0.15, 0.16, 0.17, 0.38, role="Mat_Duvar", bevel=0.02)
        th.cylinder(0.0, -0.43, 0.0, 0.068, 0.13, axis="X", segs=10, role="Mat_Koyu")
        parts.append((th, 0.90))

        sh = MeshBuilder(name_s)
        sh.cylinder(0.0, -0.18, -0.02, 0.048, 0.34, axis="Y", segs=10, role="Mat_Koyu")
        sh.tapered_box(0.0, -0.17, 0.05, 0.12, 0.07, 0.14, 0.08, 0.28, role="Mat_Metal", bevel=0.014)
        # Dual-toe heavy mech stabilizer foot
        sh.tapered_box(0.0, -0.405, 0.04, 0.17, 0.28, 0.13, 0.20, 0.11, role="Mat_Koyu", bevel=0.016)
        sh.box(0.0, -0.44, 0.14, 0.17, 0.04, 0.08, role="Mat_Vurgu", bevel=0.006)
        parts.append((sh, 0.46))

    export_multipart_fbx(p("CHR_AP_GuvenlikBotu"), parts, world_y_range=(0.0, 1.88))


def build_stylized_riot_shield():
    """SM_EQP_TaktikKalkan: Chamfered Maket-Cizgi ballistic riot shield (center handle at (0,0,0))."""
    mb = MeshBuilder("SM_EQP_TaktikKalkan")
    # Main chamfered armored body (0.68m wide x 1.24m tall, slight top/bottom taper)
    mb.tapered_box(0.0, 0.0, 0.0, 0.60, 0.065, 0.68, 0.065, 1.22, role="Mat_Metal", bevel=0.02)
    # Heavy perimeter bumper frame
    mb.box_ab(-0.34, 0.54, -0.045, 0.34, 0.63, 0.045, role="Mat_Koyu", bevel=0.012)
    mb.box_ab(-0.31, -0.62, -0.045, 0.31, -0.54, 0.045, role="Mat_Koyu", bevel=0.012)
    # Recessed armored ballistic viewport + glowing tactical hazard stripe
    mb.box_ab(-0.21, 0.28, -0.048, 0.21, 0.43, 0.048, role="Mat_Koyu", bevel=0.01)
    mb.box_ab(-0.17, 0.31, 0.036, 0.17, 0.40, 0.056, role="Mat_Vurgu")
    mb.box_ab(-0.25, -0.08, 0.025, 0.25, 0.06, 0.052, role="Mat_Tehlike", bevel=0.008)
    # Rear forearm grip handles (-Z side)
    mb.box_ab(-0.14, -0.06, -0.10, -0.09, 0.14, -0.03, role="Mat_Koyu")
    mb.box_ab(0.09, -0.06, -0.10, 0.14, 0.14, -0.03, role="Mat_Koyu")
    mb.build_and_export(p("SM_EQP_TaktikKalkan"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    build_tactical_trooper()
    build_heavy_juggernaut()
    build_horror_stalker()
    build_security_bot()
    build_stylized_riot_shield()
    print("PACK 7 COMPLETE: 4 stylized Maket-Cizgi rigged characters + riot shield exported.")


if __name__ == "__main__":
    main()
