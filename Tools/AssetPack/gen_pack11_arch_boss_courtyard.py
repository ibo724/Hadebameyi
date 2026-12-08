"""
Pack 11: 12 High-Impact Maket-Cizgi Architecture Extensions, Boss-Arena Props & Courtyard Pieces
Exports to Assets/_JamKit/AssetPack/Models/10_Mimari_Boss_Avlu/

Strict LD Compliance:
- SM_DVR_Ic_KapiCift_4m: 4.0m x 3.5m wall with wide 2.5m x 2.6m double doorway (X: 0.75..3.25, Y: 0..2.6).
- SM_DVR_Yarim_4m_Y1.05: 4.0m x 1.05m half wall / parapet (strictly AlcakSiper 0.90-1.20m).
- SM_ZMN_8x8_Karo: 8x8m courtyard floor slab (Y: -0.25..0, corner pivot (0,0,0)).
- SM_BOS_KontrolMasasi_Buyuk: 3.2m x 1.12m boss command altar (strictly AlcakSiper 0.90-1.20m).
- SM_BOS_EnerjiKulesi (3.5m) & SM_DIS_TelefonKabin (2.3m): strictly >= 1.90m (YuksekSiper / YerIsareti).
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "10_Mimari_Boss_Avlu")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


# ---------------- ARCHITECTURE EXTENSIONS (4) ----------------

def make_double_door_wall_4m():
    """SM_DVR_Ic_KapiCift_4m: 4.0m x 3.5m wall with generous 2.5m x 2.6m double archway opening."""
    mb = MeshBuilder("SM_DVR_Ic_KapiCift_4m")
    # Left pier (0..0.75), right pier (3.25..4.0), lintel (0.75..3.25, Y: 2.6..3.5)
    mb.box_ab(0.0, 0.0, -0.125, 0.75, 3.50, 0.125, role="Mat_Duvar")
    mb.box_ab(3.25, 0.0, -0.125, 4.00, 3.50, 0.125, role="Mat_Duvar")
    mb.box_ab(0.75, 2.60, -0.125, 3.25, 3.50, 0.125, role="Mat_Duvar")
    # Baseboard & crown cornice
    mb.box_ab(0.0, 0.0, -0.155, 0.75, 0.22, 0.155, role="Mat_Koyu", bevel=0.01)
    mb.box_ab(3.25, 0.0, -0.155, 4.00, 0.22, 0.155, role="Mat_Koyu", bevel=0.01)
    mb.box_ab(0.0, 3.30, -0.16, 4.00, 3.50, 0.16, role="Mat_Ikincil_Duvar", bevel=0.012)
    # Bold armored double-door frame surround + overhead illuminated header
    mb.box_ab(0.64, 0.0, -0.175, 0.78, 2.72, 0.175, role="Mat_Metal", bevel=0.014)
    mb.box_ab(3.22, 0.0, -0.175, 3.36, 2.72, 0.175, role="Mat_Metal", bevel=0.014)
    mb.box_ab(0.64, 2.58, -0.175, 3.36, 2.76, 0.175, role="Mat_Metal", bevel=0.014)
    mb.box_ab(1.30, 2.84, -0.17, 2.70, 3.04, 0.17, role="Mat_Vurgu", bevel=0.008)
    mb.build_and_export(p("SM_DVR_Ic_KapiCift_4m"))


def make_half_wall_4m():
    """SM_DVR_Yarim_4m_Y1.05: 4.0m x 1.05m architectural waist wall / balcony parapet (LD AlcakSiper)."""
    mb = MeshBuilder("SM_DVR_Yarim_4m_Y1.05")
    mb.box_ab(0.0, 0.0, -0.16, 4.0, 0.18, 0.16, role="Mat_Koyu", bevel=0.012)
    mb.box_ab(0.0, 0.18, -0.125, 4.0, 0.96, 0.125, role="Mat_Duvar", bevel=0.01)
    mb.box_ab(0.0, 0.95, -0.165, 4.0, 1.05, 0.165, role="Mat_Metal", bevel=0.015)
    # Recessed mid pilasters
    for px in (0.12, 2.00, 3.88):
        mb.box(px, 0.56, 0.0, 0.22, 0.78, 0.30, role="Mat_Ikincil_Duvar", bevel=0.012)
    mb.build_and_export(p("SM_DVR_Yarim_4m_Y1.05"))


def make_floor_8x8():
    """SM_ZMN_8x8_Karo: 8x8m arena courtyard tiled slab (top corner (0,0,0), Y=-0.25..0)."""
    mb = MeshBuilder("SM_ZMN_8x8_Karo")
    mb.box_ab(0.0, -0.25, 0.0, 8.0, -0.03, 8.0, role="Mat_Koyu")
    # 4x4 grid of 1.94m chamfered paving tiles with recessed dark grout channels!
    for gx in range(4):
        for gz in range(4):
            x0, z0 = gx * 2.0 + 0.03, gz * 2.0 + 0.03
            mb.box_ab(x0, -0.04, z0, x0 + 1.94, 0.0, z0 + 1.94, role="Mat_Zemin", bevel=0.01)
    mb.build_and_export(p("SM_ZMN_8x8_Karo"))


def make_sloped_roof_4x4():
    """SM_CTI_Egimli_4x4: 4x4m stylized pitched Mediterranean/industrial roof module (corner (0,0,0))."""
    mb = MeshBuilder("SM_CTI_Egimli_4x4")
    # Sloped triangular wedge profile along +Z (Y=0 at Z=0 -> Y=1.20 at Z=4.0)
    roof_prof = [(0.0, 0.0), (0.0, 4.0), (1.20, 4.0), (1.20, 3.75), (0.24, 0.0)]
    mb.extrude_profile_x(0.0, 4.0, roof_prof, role="Mat_Siper")
    # Standing-seam architectural metal ribs sitting 100% flush along top face (Y=0.24@Z=0 -> Y=1.20@Z=3.75, angle=14.36 deg)
    slope_ang = math.degrees(math.atan2(1.20 - 0.24, 3.75))
    slope_len = math.hypot(1.20 - 0.24, 3.75) - 0.04
    for i in range(6):
        rx = 0.08 + i * 0.768
        mb.box(rx, 0.745, 1.875, 0.07, 0.07, slope_len, role="Mat_Koyu", rot_euler_deg=(-slope_ang, 0, 0), bevel=0.008)
    # Front eave fascia gutter
    mb.box_ab(0.0, -0.04, -0.08, 4.0, 0.16, 0.10, role="Mat_Koyu", bevel=0.01)
    mb.build_and_export(p("SM_CTI_Egimli_4x4"))


# ---------------- BOSS ARENA & HAZARD PROPS (4) ----------------

def make_boss_command_altar():
    """SM_BOS_KontrolMasasi_Buyuk: 3.2m x 1.12m heroic boss command desk (LD AlcakSiper)."""
    mb = MeshBuilder("SM_BOS_KontrolMasasi_Buyuk")
    mb.tapered_box(0.0, 0.14, 0.0, 3.20, 1.24, 3.00, 1.10, 0.28, role="Mat_Koyu", bevel=0.02)
    mb.tapered_box(0.0, 0.56, 0.0, 2.86, 0.96, 3.06, 1.06, 0.58, role="Mat_Metal", bevel=0.02)
    # Angled command tabletop + 5 backlit tactical displays (max Y = 1.12m strictly!)
    mb.box_ab(-1.56, 0.84, -0.54, 1.56, 0.96, 0.54, role="Mat_Koyu", bevel=0.018)
    for mx in (-1.05, -0.52, 0.0, 0.52, 1.05):
        role = "Mat_Tehlike" if mx == 0.0 else "Mat_Vurgu"
        mb.box(mx, 1.03, 0.14, 0.44, 0.18, 0.10, role="Mat_Koyu", rot_euler_deg=(-28.0, 0, 0), bevel=0.01)
        mb.box(mx, 1.035, 0.09, 0.36, 0.12, 0.025, role=role, rot_euler_deg=(-28.0, 0, 0))
    # Front illuminated crest stripe (-Z)
    mb.box_ab(-1.24, 0.44, -0.54, 1.24, 0.62, -0.48, role="Mat_Vurgu", bevel=0.008)
    mb.build_and_export(p("SM_BOS_KontrolMasasi_Buyuk"))


def make_objective_power_tower():
    """SM_BOS_EnerjiKulesi: 3.5m armored twin-coil destroyable objective generator (YerIsareti / YuksekSiper)."""
    mb = MeshBuilder("SM_BOS_EnerjiKulesi")
    mb.tapered_box(0.0, 0.24, 0.0, 2.10, 1.50, 1.85, 1.30, 0.48, role="Mat_Koyu", bevel=0.025)
    mb.tapered_box(0.0, 0.92, 0.0, 1.70, 1.18, 1.56, 1.04, 0.92, role="Mat_Metal", bevel=0.022)
    # Twin glowing vertical power coils reaching 3.45m!
    for sx in (-0.48, 0.48):
        mb.cylinder(sx, 2.32, 0.0, 0.28, 1.92, axis="Y", segs=12, role="Mat_Vurgu")
        for ry in (1.72, 2.25, 2.78):
            mb.cylinder(sx, ry, 0.0, 0.36, 0.14, axis="Y", segs=10, role="Mat_Koyu", bevel_caps=0.015)
        mb.cylinder(sx, 3.36, 0.0, 0.34, 0.24, axis="Y", segs=10, role="Mat_Tehlike", radius_top=0.14, bevel_caps=0.015)
    # Center bridge stabilizer + crimson weakpoint core
    mb.box_ab(-0.48, 2.18, -0.14, 0.48, 2.38, 0.14, role="Mat_Koyu", bevel=0.012)
    mb.sphere(0.0, 2.28, 0.0, 0.20, 0.20, 0.20, segs=10, rings=6, role="Mat_Tehlike")
    mb.build_and_export(p("SM_BOS_EnerjiKulesi"))


def make_hanging_cage():
    """SM_BOS_Kafes_Asili: Hanging brutalist iron cage (top chain mount Y=0 hanging down to Y=-2.55)."""
    mb = MeshBuilder("SM_BOS_Kafes_Asili")
    # Ceiling hook + chain links
    mb.cylinder(0.0, -0.05, 0.0, 0.18, 0.10, axis="Y", segs=8, role="Mat_Koyu")
    mb.cylinder(0.0, -0.45, 0.0, 0.035, 0.72, axis="Y", segs=6, role="Mat_Metal")
    # Heavy octagonal top & bottom cage rings + hollow middle perimeter bar band (8 exterior rails!)
    mb.cylinder(0.0, -0.84, 0.0, 0.74, 0.12, axis="Y", segs=8, role="Mat_Koyu", bevel_caps=0.015)
    mb.cylinder(0.0, -2.48, 0.0, 0.74, 0.14, axis="Y", segs=8, role="Mat_Koyu", bevel_caps=0.015)
    for i in range(8):
        a0 = math.radians(i * 45.0)
        a1 = math.radians((i + 1) * 45.0)
        mx = (math.cos(a0) + math.cos(a1)) * 0.5 * 0.68
        mz = (math.sin(a0) + math.sin(a1)) * 0.5 * 0.68
        seg_len = 2.0 * 0.68 * math.sin(math.radians(22.5)) + 0.04
        yaw = -math.degrees(math.atan2(math.sin(a1) - math.sin(a0), math.cos(a1) - math.cos(a0)))
        mb.box(mx, -1.66, mz, seg_len, 0.075, 0.055, role="Mat_Metal", rot_euler_deg=(0, yaw, 0), bevel=0.008)
    # 8 heavy vertical iron bars
    for i in range(8):
        a = math.radians(i * 45.0)
        mb.cylinder(math.cos(a) * 0.66, -1.66, math.sin(a) * 0.66, 0.028, 1.62, axis="Y", segs=6, role="Mat_Metal")
    mb.build_and_export(p("SM_BOS_Kafes_Asili"))


def make_spike_trap_pad():
    """SM_BOS_Tuzak_Diken: 2x2m armored floor spike hazard pad (instant visual for DamageZone!)."""
    mb = MeshBuilder("SM_BOS_Tuzak_Diken")
    mb.tapered_box(0.0, 0.05, 0.0, 2.04, 2.04, 1.92, 1.92, 0.10, role="Mat_Koyu", bevel=0.015)
    mb.box_ab(-0.92, 0.09, -0.92, 0.92, 0.115, 0.92, role="Mat_Vurgu")
    mb.box_ab(-0.80, 0.10, -0.80, 0.80, 0.125, 0.80, role="Mat_Koyu")
    # 4x4 grid of sharp faceted brutalist metal/crimson spikes!
    for ix in (-0.54, -0.18, 0.18, 0.54):
        for iz in (-0.54, -0.18, 0.18, 0.54):
            mb.cylinder(ix, 0.24, iz, 0.075, 0.24, axis="Y", segs=4, role="Mat_Metal", radius_top=0.028)
            mb.cylinder(ix, 0.42, iz, 0.032, 0.14, axis="Y", segs=4, role="Mat_Tehlike", radius_top=0.004)
    mb.build_and_export(p("SM_BOS_Tuzak_Diken"))


# ---------------- COURTYARD & EXTERIOR PROPS (4) ----------------

def make_boom_barrier():
    """SM_DIS_Bariyer_Kollu: Security checkpoint boom gate (base at (0,0,0), arm extends +X to 3.4m)."""
    mb = MeshBuilder("SM_DIS_Bariyer_Kollu")
    mb.tapered_box(0.0, 0.56, 0.0, 0.54, 0.54, 0.44, 0.44, 1.12, role="Mat_Vurgu", bevel=0.02)
    mb.box_ab(-0.28, 0.0, -0.28, 0.28, 0.14, 0.28, role="Mat_Koyu", bevel=0.012)
    mb.box_ab(-0.24, 1.10, -0.24, 0.24, 1.22, 0.24, role="Mat_Koyu", bevel=0.012)
    # Pivot hub + long alternating red/white striped gate arm (+X)
    mb.cylinder(0.0, 0.92, 0.24, 0.10, 0.12, axis="Z", segs=10, role="Mat_Koyu")
    for i in range(6):
        role = "Mat_Tehlike" if i % 2 == 0 else "Mat_Duvar"
        x0 = 0.05 + i * 0.54
        mb.box_ab(x0, 0.86, 0.20, x0 + 0.54, 0.98, 0.28, role=role, bevel=0.008)
    # Far-end support catch post at X=3.25
    mb.cylinder(3.25, 0.45, 0.24, 0.045, 0.90, axis="Y", segs=8, role="Mat_Metal")
    mb.box_ab(3.16, 0.0, 0.15, 3.34, 0.08, 0.33, role="Mat_Koyu")
    mb.build_and_export(p("SM_DIS_Bariyer_Kollu"))


def make_phone_booth():
    """SM_DIS_TelefonKabin: 1.08m x 2.32m x 1.08m stylized retro red call box (LD YuksekSiper)."""
    mb = MeshBuilder("SM_DIS_TelefonKabin")
    mb.box_ab(-0.54, 0.0, -0.54, 0.54, 0.12, 0.54, role="Mat_Koyu", bevel=0.015)
    # 4 sturdy corner posts + waist skirt panels
    for sx in (-0.46, 0.46):
        for sz in (-0.46, 0.46):
            mb.box_ab(sx - 0.07, 0.12, sz - 0.07, sx + 0.07, 2.08, sz + 0.07, role="Mat_Tehlike", bevel=0.012)
    mb.box_ab(-0.46, 0.12, 0.40, 0.46, 0.85, 0.50, role="Mat_Tehlike", bevel=0.01)
    mb.box_ab(-0.50, 0.12, -0.46, -0.40, 0.85, 0.46, role="Mat_Tehlike", bevel=0.01)
    mb.box_ab(0.40, 0.12, -0.46, 0.50, 0.85, 0.46, role="Mat_Tehlike", bevel=0.01)
    # Stylized arched dome roof + illuminated top sign band
    mb.box_ab(-0.54, 2.04, -0.54, 0.54, 2.20, 0.54, role="Mat_Tehlike", bevel=0.018)
    mb.box_ab(-0.36, 2.08, -0.555, 0.36, 2.17, 0.555, role="Mat_Vurgu")
    mb.tapered_box(0.0, 2.26, 0.0, 0.96, 0.96, 0.64, 0.64, 0.14, role="Mat_Koyu", bevel=0.02)
    # Interior handset console box
    mb.box_ab(-0.18, 1.18, 0.24, 0.18, 1.56, 0.42, role="Mat_Koyu", bevel=0.012)
    mb.box_ab(-0.12, 1.38, 0.22, 0.12, 1.50, 0.26, role="Mat_Metal")
    mb.build_and_export(p("SM_DIS_TelefonKabin"))


def make_courtyard_umbrella_table():
    """SM_DIS_Semsiye_Masa: Stylized Mediterranean café table + angular parasol (2.6m tall)."""
    mb = MeshBuilder("SM_DIS_Semsiye_Masa")
    mb.cylinder(0.0, 0.04, 0.0, 0.36, 0.08, axis="Y", segs=10, role="Mat_Koyu", bevel_caps=0.01)
    mb.cylinder(0.0, 0.40, 0.0, 0.055, 0.72, axis="Y", segs=8, role="Mat_Koyu")
    # Round chamfered café tabletop (Y=0.76)
    mb.cylinder(0.0, 0.76, 0.0, 0.62, 0.06, axis="Y", segs=12, role="Mat_Duvar", bevel_caps=0.012)
    # Central parasol pole + bold octagonal faceted canopy
    mb.cylinder(0.0, 1.62, 0.0, 0.032, 1.68, axis="Y", segs=8, role="Mat_Metal")
    mb.cylinder(0.0, 2.34, 0.0, 1.38, 0.46, axis="Y", segs=8, role="Mat_Siper", radius_top=0.12)
    mb.cylinder(0.0, 2.11, 0.0, 1.38, 0.08, axis="Y", segs=8, role="Mat_Vurgu")
    mb.sphere(0.0, 2.60, 0.0, 0.08, 0.08, 0.08, segs=8, rings=6, role="Mat_Koyu")
    mb.build_and_export(p("SM_DIS_Semsiye_Masa"))


def make_tactical_tent_4x4():
    """SM_DIS_Cadir_Taktik: 4x4m open-sided field command canopy tent (open walk-through, 3.0m tall)."""
    mb = MeshBuilder("SM_DIS_Cadir_Taktik")
    # 4 corner steel poles + heavy base weights
    for sx in (-1.88, 1.88):
        for sz in (-1.88, 1.88):
            mb.tapered_box(sx, 0.08, sz, 0.30, 0.30, 0.22, 0.22, 0.16, role="Mat_Koyu", bevel=0.012)
            mb.cylinder(sx, 1.18, sz, 0.042, 2.18, axis="Y", segs=8, role="Mat_Metal")
    # Perimeter steel eaves truss frame
    for sz in (-1.88, 1.88):
        mb.box_ab(-1.90, 2.18, sz - 0.04, 1.90, 2.30, sz + 0.04, role="Mat_Koyu")
    for sx in (-1.88, 1.88):
        mb.box_ab(sx - 0.04, 2.18, -1.90, sx + 0.04, 2.30, 1.90, role="Mat_Koyu")
    # Stylized faceted pyramidal canopy roof (Y=2.24 -> 3.05) + perimeter valance skirt
    mb.tapered_box(0.0, 2.65, 0.0, 4.10, 4.10, 0.28, 0.28, 0.80, role="Mat_Esya", bevel=0.03)
    mb.box_ab(-2.04, 2.02, -2.04, 2.04, 2.26, -1.94, role="Mat_Vurgu", bevel=0.008)
    mb.box_ab(-2.04, 2.02, 1.94, 2.04, 2.26, 2.04, role="Mat_Vurgu", bevel=0.008)
    mb.build_and_export(p("SM_DIS_Cadir_Taktik"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_double_door_wall_4m()
    make_half_wall_4m()
    make_floor_8x8()
    make_sloped_roof_4x4()
    make_boss_command_altar()
    make_objective_power_tower()
    make_hanging_cage()
    make_spike_trap_pad()
    make_boom_barrier()
    make_phone_booth()
    make_courtyard_umbrella_table()
    make_tactical_tent_4x4()
    print("PACK 11 COMPLETE: 12 Maket-Cizgi arch extensions, boss-arena & courtyard FBXs exported.")


if __name__ == "__main__":
    main()
