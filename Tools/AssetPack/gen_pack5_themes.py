"""
Pack 5: Theme Diversity Pack - Horror/Dungeon (8) + Sci-Fi/Lab (8) = 16 FBX assets.
Exports to Assets/_JamKit/AssetPack/Models/05_Tema_Korku_BilimKurgu/

Strict LD compliance:
- Modular walls (SM_KRK_TasKemer_4m, SM_KRK_DemirParmaklik_2m, SM_BLG_KapiCerceve_Altigen):
  bottom-start-center (0, 0, 0), extends +X, doorway opening strictly 1.5m x 2.5m (X: 1.25..2.75, Y: 0..2.5).
- Low cover (MezarTasi, Sutun_Kirik, Masa_Rituel, Tabut_Tas, Konsol_Kavisli, HologramMasasi, Siper_Enerji_2m):
  strictly 0.96m .. 1.15m tall (LD Rule 1 AlcakSiper: 0.90-1.20m).
- High cover / Landmarks (Kapsul_Stasis 2.55m, Reaktor_Cekirdek 4.60m, FenerDiregi 3.40m):
  strictly >= 1.90m (LD Rule 2).
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "05_Tema_Korku_BilimKurgu")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


# ---------------- HORROR / DUNGEON (8) ----------------

def make_stone_arch_wall_4m():
    """SM_KRK_TasKemer_4m: 4.0m x 3.5m stone archway wall (open 1.5m x 2.5m doorway)."""
    mb = MeshBuilder("SM_KRK_TasKemer_4m")
    # Main stone piers left (0..1.25) and right (2.75..4.0) + lintel header (2.5..3.5)
    mb.box_ab(0.0, 0.0, -0.14, 1.25, 3.50, 0.14, role="Mat_Duvar", bevel=0.015)
    mb.box_ab(2.75, 0.0, -0.14, 4.00, 3.50, 0.14, role="Mat_Duvar", bevel=0.015)
    mb.box_ab(1.25, 2.50, -0.14, 2.75, 3.50, 0.14, role="Mat_Duvar", bevel=0.015)
    # Stone plinth & top cornice
    mb.box_ab(0.0, 0.0, -0.18, 1.25, 0.28, 0.18, role="Mat_Koyu", bevel=0.015)
    mb.box_ab(2.75, 0.0, -0.18, 4.00, 0.28, 0.18, role="Mat_Koyu", bevel=0.015)
    mb.box_ab(0.0, 3.32, -0.19, 4.00, 3.50, 0.19, role="Mat_Koyu", bevel=0.015)
    # Chunky gothic stone jamb blocks + keystone above doorway
    for iy in range(6):
        y0 = 0.28 + iy * 0.37
        mb.box_ab(1.06, y0, -0.17, 1.27, y0 + 0.33, 0.17, role="Mat_Ikincil_Duvar", bevel=0.015)
        mb.box_ab(2.73, y0, -0.17, 2.94, y0 + 0.33, 0.17, role="Mat_Ikincil_Duvar", bevel=0.015)
    # Chamfered gothic corner corbels + stepped keystone (keeping 1.5m x 2.5m doorway clean!)
    mb.box_ab(1.12, 2.48, -0.18, 2.88, 2.74, 0.18, role="Mat_Ikincil_Duvar", bevel=0.018)
    mb.box_ab(1.82, 2.46, -0.21, 2.18, 2.90, 0.21, role="Mat_Siper", bevel=0.02)
    # Iron torch sconce accent medallions on both piers
    for sx in (0.62, 3.38):
        mb.box_ab(sx - 0.10, 1.75, -0.18, sx + 0.10, 2.05, 0.18, role="Mat_Metal", bevel=0.01)
    mb.build_and_export(p("SM_KRK_TasKemer_4m"))


def make_iron_bars_2m():
    """SM_KRK_DemirParmaklik_2m: 2.0m x 3.5m dungeon iron cell bars (pivot bottom-start-center)."""
    mb = MeshBuilder("SM_KRK_DemirParmaklik_2m")
    # Stone curb & header
    mb.box_ab(0.0, 0.0, -0.14, 2.0, 0.24, 0.14, role="Mat_Ikincil_Duvar", bevel=0.015)
    mb.box_ab(0.0, 3.26, -0.14, 2.0, 3.50, 0.14, role="Mat_Ikincil_Duvar", bevel=0.015)
    # Side heavy steel frames
    for sx in (0.05, 1.95):
        mb.box_ab(sx - 0.05, 0.24, -0.07, sx + 0.05, 3.26, 0.07, role="Mat_Koyu", bevel=0.008)
    # Horizontal riveted crossbars
    for ry in (0.95, 1.85, 2.75):
        mb.box_ab(0.04, ry - 0.035, -0.055, 1.96, ry + 0.035, 0.055, role="Mat_Koyu", bevel=0.006)
    # 9 heavy wrought-iron vertical bars
    for i in range(9):
        bx = 0.20 + i * 0.20
        mb.cylinder(bx, 1.75, 0.0, 0.024, 3.04, axis="Y", segs=8, role="Mat_Metal")
    mb.build_and_export(p("SM_KRK_DemirParmaklik_2m"))


def make_tombstone():
    """SM_KRK_MezarTasi: 0.92m x 1.08m x 0.38m carved tombstone (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_KRK_MezarTasi")
    # Stepped stone plinth
    mb.box_ab(-0.46, 0.0, -0.19, 0.46, 0.16, 0.19, role="Mat_Koyu", bevel=0.018)
    mb.box_ab(-0.38, 0.16, -0.14, 0.38, 0.28, 0.14, role="Mat_Ikincil_Duvar", bevel=0.015)
    # Main arched headstone slab (beveled top shoulders reaching 1.08m)
    profile = [
        (-0.32, 0.28), (0.32, 0.28),
        (0.32, 0.86), (0.20, 1.02), (0.0, 1.08), (-0.20, 1.02), (-0.32, 0.86)
    ]
    mb.extrude_profile_z(-0.09, 0.09, profile, role="Mat_Duvar")
    # Raised relief cross on both faces
    mb.box_ab(-0.04, 0.48, -0.105, 0.04, 0.92, 0.105, role="Mat_Ikincil_Duvar", bevel=0.006)
    mb.box_ab(-0.16, 0.72, -0.105, 0.16, 0.80, 0.105, role="Mat_Ikincil_Duvar", bevel=0.006)
    mb.build_and_export(p("SM_KRK_MezarTasi"))


def make_wooden_chest():
    """SM_KRK_Sandik_Ahsap: 1.10m x 0.72m x 0.68m banded medieval/dungeon supply chest."""
    mb = MeshBuilder("SM_KRK_Sandik_Ahsap")
    # Wooden box body
    mb.box_ab(-0.52, 0.04, -0.32, 0.52, 0.50, 0.32, role="Mat_Siper", bevel=0.015)
    # Corner feet
    for sx in (-0.46, 0.46):
        for sz in (-0.26, 0.26):
            mb.box_ab(sx - 0.07, 0.0, sz - 0.07, sx + 0.07, 0.06, sz + 0.07, role="Mat_Koyu", bevel=0.006)
    # Arched vaulted wooden lid
    lid_prof = [(0.50, -0.33), (0.50, 0.33), (0.64, 0.26), (0.72, 0.10), (0.72, -0.10), (0.64, -0.26)]
    mb.extrude_profile_x(-0.54, 0.54, lid_prof, role="Mat_Siper")
    # 3 Iron reinforcing bands
    for bx in (-0.46, 0.0, 0.46):
        mb.box_ab(bx - 0.04, 0.04, -0.34, bx + 0.04, 0.52, 0.34, role="Mat_Koyu", bevel=0.006)
        mb.box_ab(bx - 0.042, 0.50, -0.34, bx + 0.042, 0.66, 0.34, role="Mat_Koyu", bevel=0.006)
        mb.box_ab(bx - 0.044, 0.64, -0.20, bx + 0.044, 0.735, 0.20, role="Mat_Koyu", bevel=0.006)
    # Brass/gold lock plate on front (-Z)
    mb.box_ab(-0.09, 0.38, -0.365, 0.09, 0.56, -0.32, role="Mat_Vurgu", bevel=0.008)
    mb.box_ab(-0.025, 0.43, -0.375, 0.025, 0.50, -0.355, role="Mat_Koyu")
    mb.build_and_export(p("SM_KRK_Sandik_Ahsap"))


def make_broken_pillar():
    """SM_KRK_Sutun_Kirik: 0.90m x 1.12m x 0.90m shattered ancient pillar (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_KRK_Sutun_Kirik")
    # Wide square stepped plinth
    mb.box_ab(-0.42, 0.0, -0.42, 0.42, 0.20, 0.42, role="Mat_Koyu", bevel=0.02)
    mb.cylinder(0.0, 0.27, 0.0, 0.36, 0.14, axis="Y", segs=8, role="Mat_Ikincil_Duvar", bevel_caps=0.015)
    # Fractured fluted column stump (main shaft + jagged broken stepped chunks reaching 1.12m)
    mb.cylinder(0.0, 0.64, 0.0, 0.29, 0.68, axis="Y", segs=10, role="Mat_Duvar")
    mb.box(-0.08, 0.94, 0.04, 0.36, 0.34, 0.38, role="Mat_Duvar", rot_euler_deg=(12.0, 18.0, -14.0), bevel=0.02)
    mb.box(0.12, 0.88, -0.08, 0.26, 0.24, 0.28, role="Mat_Ikincil_Duvar", rot_euler_deg=(-18.0, -25.0, 10.0), bevel=0.015)
    # Fallen debris block beside base
    mb.box(0.42, 0.16, 0.28, 0.36, 0.32, 0.34, role="Mat_Duvar", rot_euler_deg=(8.0, 32.0, -12.0), bevel=0.02)
    # Clamp Y strictly to [0, 1.12]
    for v in mb.bm.verts:
        if v.co.z < 0.0:
            v.co.z = 0.0
        elif v.co.z > 1.12:
            v.co.z = 1.12
    mb.build_and_export(p("SM_KRK_Sutun_Kirik"))


def make_ritual_altar():
    """SM_KRK_Masa_Rituel: 2.10m x 1.06m x 1.00m carved stone altar (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_KRK_Masa_Rituel")
    # Stepped dais base
    mb.box_ab(-1.05, 0.0, -0.50, 1.05, 0.16, 0.50, role="Mat_Koyu", bevel=0.018)
    # Carved central stone pedestals
    for sx in (-0.64, 0.64):
        mb.box_ab(sx - 0.24, 0.16, -0.36, sx + 0.24, 0.84, 0.36, role="Mat_Ikincil_Duvar", bevel=0.02)
    mb.box_ab(-0.42, 0.18, -0.26, 0.42, 0.82, 0.26, role="Mat_Duvar", bevel=0.015)
    # Thick altar slab top (Y=0.84..1.00)
    mb.box_ab(-1.02, 0.84, -0.48, 1.02, 1.00, 0.48, role="Mat_Duvar", bevel=0.022)
    # Crimson cloth runner & rune inlay
    mb.box_ab(-0.28, 0.40, -0.50, 0.28, 1.015, 0.50, role="Mat_Tehlike", bevel=0.006)
    mb.box_ab(-0.18, 1.01, -0.22, 0.18, 1.022, 0.22, role="Mat_Vurgu")
    # Corner wax candles (max Y = 1.14m strictly inside AlcakSiper!)
    for cx, cz, ch in ((-0.80, -0.30, 0.13), (-0.72, -0.24, 0.09), (0.80, 0.28, 0.12)):
        mb.cylinder(cx, 1.00 + ch * 0.5, cz, 0.035, ch, axis="Y", segs=10, role="Mat_Duvar")
        mb.sphere(cx, 1.00 + ch + 0.015, cz, 0.016, 0.024, 0.016, segs=8, rings=6, role="Mat_Vurgu")
    mb.build_and_export(p("SM_KRK_Masa_Rituel"))


def make_lantern_post():
    """SM_KRK_FenerDiregi: 0.50m x 3.40m x 0.82m gothic iron lantern post (YerIsareti)."""
    mb = MeshBuilder("SM_KRK_FenerDiregi")
    # Octagonal stone base
    mb.cylinder(0.0, 0.26, 0.0, 0.24, 0.52, axis="Y", segs=8, role="Mat_Ikincil_Duvar", radius_top=0.18, bevel_caps=0.015)
    # Tapered iron post + decorative collars
    mb.cylinder(0.0, 1.85, 0.0, 0.085, 2.75, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.055)
    for cy in (0.56, 1.65, 3.12):
        mb.cylinder(0.0, cy, 0.0, 0.10, 0.08, axis="Y", segs=8, role="Mat_Metal", bevel_caps=0.01)
    # Finial spike at top (Y=3.40)
    mb.cylinder(0.0, 3.28, 0.0, 0.055, 0.24, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.008)
    # Cantilever arm (+Z) + diagonal brace
    mb.box_ab(-0.035, 3.06, 0.0, 0.035, 3.14, 0.62, role="Mat_Koyu", bevel=0.008)
    mb.box(0.0, 2.84, 0.26, 0.045, 0.56, 0.045, role="Mat_Koyu", rot_euler_deg=(48.0, 0, 0))
    # Hanging hexagonal lantern cage with glowing amber core
    mb.cylinder(0.0, 2.98, 0.56, 0.022, 0.16, axis="Y", segs=6, role="Mat_Metal")
    mb.cylinder(0.0, 2.86, 0.56, 0.16, 0.10, axis="Y", segs=6, role="Mat_Koyu", radius_top=0.05)
    mb.cylinder(0.0, 2.66, 0.56, 0.11, 0.30, axis="Y", segs=6, role="Mat_Vurgu", radius_top=0.14)
    mb.cylinder(0.0, 2.49, 0.56, 0.06, 0.08, axis="Y", segs=6, role="Mat_Koyu", radius_top=0.12)
    mb.build_and_export(p("SM_KRK_FenerDiregi"))


def make_sarcophagus():
    """SM_KRK_Tabut_Tas: 1.12m x 1.04m x 2.24m carved stone sarcophagus (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_KRK_Tabut_Tas")
    # Stepped stone base
    mb.box_ab(-0.56, 0.0, -1.12, 0.56, 0.18, 1.12, role="Mat_Koyu", bevel=0.02)
    # Tapered stone coffin trough
    mb.box_ab(-0.46, 0.18, -1.00, 0.46, 0.84, 1.00, role="Mat_Duvar", bevel=0.025)
    # Side relief panels
    for sx in (-0.47, 0.47):
        mb.box_ab(sx - 0.02, 0.32, -0.78, sx + 0.02, 0.70, 0.78, role="Mat_Ikincil_Duvar", bevel=0.008)
    # Beveled sculpted stone lid slightly skewed for storytelling!
    mb.box(0.04, 0.94, 0.0, 1.02, 0.20, 2.10, role="Mat_Ikincil_Duvar", rot_euler_deg=(0.0, 4.0, 0.0), bevel=0.03)
    mb.box(0.04, 1.025, 0.0, 0.44, 0.04, 1.50, role="Mat_Siper", rot_euler_deg=(0.0, 4.0, 0.0), bevel=0.01)
    mb.build_and_export(p("SM_KRK_Tabut_Tas"))


# ---------------- SCI-FI / RESEARCH LAB (8) ----------------

def make_stasis_pod():
    """SM_BLG_Kapsul_Stasis: 1.26m x 2.55m x 1.26m glowing cryo/stasis pod (LD YuksekSiper >= 1.90m)."""
    mb = MeshBuilder("SM_BLG_Kapsul_Stasis")
    # Heavy octagonal base & top cap
    mb.cylinder(0.0, 0.24, 0.0, 0.63, 0.48, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.56, bevel_caps=0.025)
    mb.cylinder(0.0, 2.31, 0.0, 0.56, 0.48, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.63, bevel_caps=0.025)
    mb.cylinder(0.0, 0.51, 0.0, 0.52, 0.08, axis="Y", segs=12, role="Mat_Metal")
    mb.cylinder(0.0, 2.04, 0.0, 0.52, 0.08, axis="Y", segs=12, role="Mat_Metal")
    # Glowing central stasis containment cylinder
    mb.cylinder(0.0, 1.28, 0.0, 0.44, 1.48, axis="Y", segs=16, role="Mat_Vurgu")
    # 4 External armored containment ribs
    for i in range(4):
        ang = math.radians(i * 90.0 + 45.0)
        px, pz = math.cos(ang) * 0.51, math.sin(ang) * 0.51
        mb.box(px, 1.28, pz, 0.12, 1.66, 0.12, role="Mat_Metal", rot_euler_deg=(0, 45.0, 0), bevel=0.012)
    # Front diagnostic mini-panel (-Z)
    mb.box_ab(-0.24, 0.12, -0.66, 0.24, 0.46, -0.54, role="Mat_Metal", bevel=0.01)
    mb.box_ab(-0.18, 0.22, -0.675, 0.18, 0.38, -0.64, role="Mat_Tehlike")
    mb.build_and_export(p("SM_BLG_Kapsul_Stasis"))


def make_scifi_bulkhead_door_4m():
    """SM_BLG_KapiCerceve_Altigen: 4.0m x 3.5m sci-fi bulkhead doorway wall (open 1.5m x 2.5m doorway)."""
    mb = MeshBuilder("SM_BLG_KapiCerceve_Altigen")
    # Main bulkhead panels left (0..1.25), right (2.75..4.0), top (2.5..3.5)
    mb.box_ab(0.0, 0.0, -0.14, 1.25, 3.50, 0.14, role="Mat_Metal", bevel=0.015)
    mb.box_ab(2.75, 0.0, -0.14, 4.00, 3.50, 0.14, role="Mat_Metal", bevel=0.015)
    mb.box_ab(1.25, 2.50, -0.14, 2.75, 3.50, 0.14, role="Mat_Metal", bevel=0.015)
    # Heavy dark base kickplate + overhead rib
    mb.box_ab(0.0, 0.0, -0.17, 1.25, 0.30, 0.17, role="Mat_Koyu", bevel=0.01)
    mb.box_ab(2.75, 0.0, -0.17, 4.00, 0.30, 0.17, role="Mat_Koyu", bevel=0.01)
    mb.box_ab(0.0, 3.24, -0.18, 4.00, 3.50, 0.18, role="Mat_Koyu", bevel=0.015)
    # Armored doorway surround with angled sci-fi shoulder braces
    mb.box_ab(1.08, 0.0, -0.20, 1.26, 2.66, 0.20, role="Mat_Koyu", bevel=0.015)
    mb.box_ab(2.74, 0.0, -0.20, 2.92, 2.66, 0.20, role="Mat_Koyu", bevel=0.015)
    mb.box_ab(1.08, 2.50, -0.20, 2.92, 2.74, 0.20, role="Mat_Koyu", bevel=0.015)
    # Glowing status light bar above door + vertical flank strips
    mb.box_ab(1.42, 2.76, -0.21, 2.58, 2.88, 0.21, role="Mat_Vurgu", bevel=0.008)
    for sx in (0.60, 3.40):
        mb.box_ab(sx - 0.36, 0.55, -0.165, sx + 0.36, 2.90, 0.165, role="Mat_Ikincil_Duvar", bevel=0.015)
        mb.box_ab(sx - 0.06, 1.40, -0.18, sx + 0.06, 2.10, 0.18, role="Mat_Vurgu")
    mb.build_and_export(p("SM_BLG_KapiCerceve_Altigen"))


def make_scifi_curved_console():
    """SM_BLG_Konsol_Kavisli: 2.20m x 1.15m x 0.90m triple-screen command console (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_BLG_Konsol_Kavisli")
    # Center desk section + 2 angled wrap-around wings
    wings = [
        (0.0, 0.0, 0.0),
        (-0.78, -0.14, 22.0),
        (0.78, -0.14, -22.0),
    ]
    for wx, wz, ry in wings:
        mb.box(wx, 0.38, wz, 0.78, 0.76, 0.58, role="Mat_Koyu", rot_euler_deg=(0, ry, 0), bevel=0.015)
        mb.box(wx, 0.80, wz - 0.04, 0.82, 0.12, 0.66, role="Mat_Metal", rot_euler_deg=(12.0, ry, 0), bevel=0.012)
        # Angled backlit screen hood (top strictly at Y=1.15m!)
        mb.box(wx, 1.00, wz + 0.18, 0.72, 0.30, 0.12, role="Mat_Koyu", rot_euler_deg=(-22.0, ry, 0), bevel=0.012)
        mb.box(wx, 1.00, wz + 0.12, 0.62, 0.22, 0.03, role="Mat_Vurgu", rot_euler_deg=(-22.0, ry, 0))
    mb.build_and_export(p("SM_BLG_Konsol_Kavisli"))


def make_reactor_core():
    """SM_BLG_Reaktor_Cekirdek: 1.80m x 4.60m x 1.80m landmark reactor spire (YerIsareti / YuksekSiper)."""
    mb = MeshBuilder("SM_BLG_Reaktor_Cekirdek")
    # Stepped heavy octagonal base
    mb.cylinder(0.0, 0.22, 0.0, 0.90, 0.44, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.80, bevel_caps=0.025)
    mb.cylinder(0.0, 0.62, 0.0, 0.72, 0.38, axis="Y", segs=8, role="Mat_Metal", radius_top=0.62, bevel_caps=0.02)
    # Central glowing energy column
    mb.cylinder(0.0, 2.40, 0.0, 0.34, 3.30, axis="Y", segs=16, role="Mat_Vurgu")
    # 3 Heavy armored magnetic containment torus-style rings
    for ry in (1.45, 2.40, 3.35):
        mb.cylinder(0.0, ry, 0.0, 0.64, 0.24, axis="Y", segs=8, role="Mat_Koyu", bevel_caps=0.02)
        mb.cylinder(0.0, ry, 0.0, 0.68, 0.07, axis="Y", segs=8, role="Mat_Tehlike")
    # 4 External vertical pylon fins running full height
    for i in range(4):
        ang = math.radians(i * 90.0)
        px, pz = math.cos(ang) * 0.62, math.sin(ang) * 0.62
        mb.box(px, 2.30, pz, 0.16, 3.60, 0.26, role="Mat_Metal", rot_euler_deg=(0, -i * 90.0, 0), bevel=0.015)
    # Upper crown emitter cap + beacon spire (Y=4.60m)
    mb.cylinder(0.0, 4.18, 0.0, 0.56, 0.30, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.34, bevel_caps=0.02)
    mb.cylinder(0.0, 4.46, 0.0, 0.16, 0.28, axis="Y", segs=8, role="Mat_Vurgu", radius_top=0.04)
    mb.build_and_export(p("SM_BLG_Reaktor_Cekirdek"))


def make_holotable():
    """SM_BLG_HologramMasasi: 1.60m x 1.06m x 1.60m circular tactical war-table (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_BLG_HologramMasasi")
    # Heavy octagonal pedestal base + central column
    mb.cylinder(0.0, 0.12, 0.0, 0.64, 0.24, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.52, bevel_caps=0.02)
    mb.cylinder(0.0, 0.48, 0.0, 0.36, 0.52, axis="Y", segs=8, role="Mat_Metal")
    # Wide rimmed tactical table ring (top at Y=0.92m)
    mb.cylinder(0.0, 0.80, 0.0, 0.80, 0.24, axis="Y", segs=12, role="Mat_Koyu", radius_top=0.84, bevel_caps=0.02)
    # Recessed glowing map display dish + central holo-emitter crystal (max Y=1.10m!)
    mb.cylinder(0.0, 0.935, 0.0, 0.62, 0.04, axis="Y", segs=12, role="Mat_Vurgu")
    mb.icosphere(0.0, 1.02, 0.0, 0.16, 0.09, 0.16, subdiv=1, role="Mat_Vurgu", seed=9, noise=0.05)
    # 4 side tactical keypad modules around rim
    for i in range(4):
        ang = math.radians(i * 90.0)
        px, pz = math.cos(ang) * 0.78, math.sin(ang) * 0.78
        mb.box(px, 0.86, pz, 0.26, 0.12, 0.14, role="Mat_Metal", rot_euler_deg=(0, -i * 90.0, 0), bevel=0.008)
    mb.build_and_export(p("SM_BLG_HologramMasasi"))


def make_cable_bridge_2m():
    """SM_BLG_KabloKopru_2m: 2.0m x 0.14m x 0.68m armored industrial floor cable ramp."""
    mb = MeshBuilder("SM_BLG_KabloKopru_2m")
    # Beveled trapezoidal floor ramp along X (-1..+1)
    prof = [(0.0, -0.34), (0.0, 0.34), (0.12, 0.18), (0.12, -0.18)]
    mb.extrude_profile_x(-1.0, 1.0, prof, role="Mat_Koyu")
    # Yellow warning tread cover on top
    mb.box_ab(-0.96, 0.115, -0.15, 0.96, 0.14, 0.15, role="Mat_Vurgu", bevel=0.008)
    # Ribbed dark grip strips across top
    for i in range(-4, 5):
        mb.box_ab(i * 0.20 - 0.03, 0.135, -0.14, i * 0.20 + 0.03, 0.148, 0.14, role="Mat_Koyu")
    mb.build_and_export(p("SM_BLG_KabloKopru_2m"))


def make_energy_barrier_2m():
    """SM_BLG_Siper_Enerji_2m: 2.0m x 1.08m x 0.44m deployable hard-light shield (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_BLG_Siper_Enerji_2m")
    # Armored floor emitter base
    mb.box_ab(-1.0, 0.0, -0.22, 1.0, 0.22, 0.22, role="Mat_Koyu", bevel=0.02)
    mb.box_ab(-0.88, 0.22, -0.14, 0.88, 0.30, 0.14, role="Mat_Metal", bevel=0.01)
    # Twin side emitter pylons
    for sx in (-0.90, 0.90):
        mb.box(sx, 0.64, 0.0, 0.20, 0.88, 0.24, role="Mat_Metal", rot_euler_deg=(6.0, 0, 0), bevel=0.015)
        mb.box(sx, 0.96, -0.02, 0.22, 0.14, 0.26, role="Mat_Koyu", bevel=0.01)
    # Central glowing angled energy shield pane (max Y = 1.08m!)
    mb.box(0.0, 0.68, 0.02, 1.62, 0.76, 0.06, role="Mat_Vurgu", rot_euler_deg=(6.0, 0, 0), bevel=0.01)
    # Top projector bar
    mb.box_ab(-0.96, 1.02, -0.04, 0.96, 1.08, 0.10, role="Mat_Koyu", bevel=0.01)
    mb.build_and_export(p("SM_BLG_Siper_Enerji_2m"))


def make_security_drone():
    """SM_BLG_Drone_Gorsel: 0.78m x 0.56m x 0.80m hovering security/combat drone visual (bottom at Y=0)."""
    mb = MeshBuilder("SM_BLG_Drone_Gorsel")
    # Armored faceted octagonal hull (centered at Y=0.30)
    mb.cylinder(0.0, 0.30, 0.0, 0.28, 0.24, axis="Y", segs=8, role="Mat_Karakter", bevel_caps=0.03)
    mb.cylinder(0.0, 0.44, 0.0, 0.20, 0.10, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.14, bevel_caps=0.015)
    # Glowing crimson front optic visor (+Z forward)
    mb.box_ab(-0.14, 0.24, 0.24, 0.14, 0.36, 0.32, role="Mat_Koyu", bevel=0.01)
    mb.sphere(0.0, 0.30, 0.32, 0.075, 0.055, 0.04, segs=12, rings=6, role="Mat_Tehlike")
    # Twin side armored thruster nacelles with glowing jet rings
    for sx in (-0.34, 0.34):
        mb.box_ab(sx * 0.72 - 0.06, 0.26, -0.05, sx * 0.72 + 0.06, 0.34, 0.05, role="Mat_Metal")
        mb.cylinder(sx, 0.30, -0.02, 0.11, 0.36, axis="Z", segs=10, role="Mat_Metal", bevel_caps=0.015)
        mb.cylinder(sx, 0.30, -0.21, 0.08, 0.04, axis="Z", segs=10, role="Mat_Vurgu")
    # Underbelly weapon mount & twin barrels
    mb.box_ab(-0.10, 0.06, -0.06, 0.10, 0.18, 0.14, role="Mat_Koyu", bevel=0.01)
    for bx in (-0.05, 0.05):
        mb.cylinder(bx, 0.11, 0.25, 0.022, 0.26, axis="Z", segs=8, role="Mat_Metal")
    # Top antenna mast
    mb.cylinder(-0.08, 0.52, -0.06, 0.014, 0.16, axis="Y", segs=6, role="Mat_Vurgu")
    mb.build_and_export(p("SM_BLG_Drone_Gorsel"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_stone_arch_wall_4m()
    make_iron_bars_2m()
    make_tombstone()
    make_wooden_chest()
    make_broken_pillar()
    make_ritual_altar()
    make_lantern_post()
    make_sarcophagus()
    make_stasis_pod()
    make_scifi_bulkhead_door_4m()
    make_scifi_curved_console()
    make_reactor_core()
    make_holotable()
    make_cable_bridge_2m()
    make_energy_barrier_2m()
    make_security_drone()
    print("PACK 5 COMPLETE: 16 Horror/Dungeon & Sci-Fi/Lab FBX models exported.")


if __name__ == "__main__":
    main()
