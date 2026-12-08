"""
Pack 9: 16 Stylized 'Hadebameyi Maket-Cizgi' Landmarks, Verticality & Storytelling Clutter Models
Exports to Assets/_JamKit/AssetPack/Models/09_YerIsareti_Detay/

Strict LD Compliance:
- Landmarks (LDRole.YerIsareti): SuKulesi (5.6m), AntenKulesi (6.0m), HeykelKaide (3.4m), TabelaKemeri_4m (3.8m).
- Ramp (LDRole.Merdiven): SM_ARC_Rampa_20deg_G2_Y2 -> 2.0m wide x 2.0m rise x 5.5m run = 20.0 deg (<= 35 deg LD Rule 18!).
- Low Cover (LDRole.AlcakSiper): KabloMakarasi (1.08m), AletArabasi (1.02m) -> strictly 0.90-1.20m (LD Rule 1!).
- High Cover (LDRole.YuksekSiper): OtomatMakinesi (2.06m) -> strictly >= 1.90m (LD Rule 2!).
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "09_YerIsareti_Detay")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


# ---------------- LANDMARKS (4) ----------------

def make_water_tower():
    """SM_YIS_SuKulesi: 5.6m tall silhouette water tower landmark (LDRole.YerIsareti)."""
    mb = MeshBuilder("SM_YIS_SuKulesi")
    # 4 battered trestle legs with concrete footings
    for sx in (-1.05, 1.05):
        for sz in (-1.05, 1.05):
            mb.tapered_box(sx, 0.16, sz, 0.44, 0.44, 0.32, 0.32, 0.32, role="Mat_Ikincil_Duvar", bevel=0.015)
            mb.box(sx * 0.85, 1.65, sz * 0.85, 0.16, 2.95, 0.16, role="Mat_Koyu", rot_euler_deg=(-sz * 5.0, 0, sx * 5.0), bevel=0.012)
    # Cross-brace struts + central vertical standpipe
    for y in (1.15, 2.25):
        for sz in (-0.86, 0.86):
            mb.box(0.0, y, sz, 1.72, 0.10, 0.10, role="Mat_Metal")
        for sx in (-0.86, 0.86):
            mb.box(sx, y, 0.0, 0.10, 0.10, 1.72, role="Mat_Metal")
    mb.cylinder(0.0, 1.60, 0.0, 0.22, 3.10, axis="Y", segs=10, role="Mat_Metal")
    # Deck + cylindrical banded water tank + conical roof + red aviation beacon
    mb.cylinder(0.0, 3.08, 0.0, 1.38, 0.18, axis="Y", segs=12, role="Mat_Koyu", bevel_caps=0.018)
    mb.cylinder(0.0, 4.02, 0.0, 1.18, 1.72, axis="Y", segs=14, role="Mat_Siper", bevel_caps=0.02)
    for hy in (3.45, 4.02, 4.55):
        mb.cylinder(0.0, hy, 0.0, 1.21, 0.08, axis="Y", segs=14, role="Mat_Koyu")
    mb.cylinder(0.0, 4.25, 0.0, 1.20, 0.24, axis="Y", segs=14, role="Mat_Vurgu")
    mb.cylinder(0.0, 5.20, 0.0, 1.30, 0.72, axis="Y", segs=12, role="Mat_Koyu", radius_top=0.14)
    mb.sphere(0.0, 5.62, 0.0, 0.11, 0.11, 0.11, segs=10, rings=6, role="Mat_Tehlike")
    mb.build_and_export(p("SM_YIS_SuKulesi"))


def make_radio_tower():
    """SM_YIS_AntenKulesi: 6.0m lattice radio communications mast (LDRole.YerIsareti)."""
    mb = MeshBuilder("SM_YIS_AntenKulesi")
    mb.tapered_box(0.0, 0.25, 0.0, 1.50, 1.50, 1.22, 1.22, 0.50, role="Mat_Ikincil_Duvar", bevel=0.025)
    # 3-tier tapered lattice frame (legs angle cleanly inward from r0 -> r1!)
    tiers = [(0.50, 2.20, 0.56, 0.40), (2.20, 3.90, 0.40, 0.25), (3.90, 5.30, 0.25, 0.14)]
    for y0, y1, r0, r1 in tiers:
        ym = 0.5 * (y0 + y1)
        h = y1 - y0
        tilt = math.degrees(math.atan2(r0 - r1, h))
        for sx in (-1, 1):
            for sz in (-1, 1):
                rm = 0.5 * (r0 + r1)
                mb.box(sx * rm, ym, sz * rm, 0.08, h * 1.02, 0.08, role="Mat_Metal", rot_euler_deg=(-sz * tilt, 0, sx * tilt))
        mb.box(0.0, y1, 0.0, r1 * 2.35, 0.11, r1 * 2.35, role="Mat_Koyu", bevel=0.01)
    # Side microwave drums
    mb.cylinder(0.46, 3.85, 0.0, 0.24, 0.16, axis="X", segs=12, role="Mat_Duvar", bevel_caps=0.015)
    mb.cylinder(-0.38, 4.45, 0.0, 0.18, 0.14, axis="X", segs=12, role="Mat_Vurgu", bevel_caps=0.012)
    # Tall spire + glowing beacon
    mb.cylinder(0.0, 5.65, 0.0, 0.045, 0.78, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.018)
    mb.sphere(0.0, 6.04, 0.0, 0.10, 0.10, 0.10, segs=10, rings=6, role="Mat_Tehlike")
    mb.build_and_export(p("SM_YIS_AntenKulesi"))


def make_monument_statue():
    """SM_YIS_HeykelKaide: 3.4m brutalist angular memorial monument on stepped plinth (YerIsareti / YuksekSiper)."""
    mb = MeshBuilder("SM_YIS_HeykelKaide")
    # Stepped brutalist pedestal (Y=0..1.35)
    mb.tapered_box(0.0, 0.18, 0.0, 1.90, 1.90, 1.68, 1.68, 0.36, role="Mat_Koyu", bevel=0.025)
    mb.tapered_box(0.0, 0.84, 0.0, 1.38, 1.38, 1.18, 1.18, 0.98, role="Mat_Ikincil_Duvar", bevel=0.025)
    mb.box(0.0, 0.86, -0.66, 0.72, 0.34, 0.05, role="Mat_Vurgu", bevel=0.01)
    # Abstract heroic angular monolith figure / obelisk wings rising to 3.42m!
    mb.tapered_box(0.0, 2.30, 0.0, 0.68, 0.54, 0.42, 0.36, 1.96, role="Mat_Duvar", bevel=0.03)
    for sx in (-0.42, 0.42):
        mb.tapered_box(sx, 2.42, 0.04, 0.20, 0.38, 0.32, 0.24, 1.42, role="Mat_Siper", rot_euler_deg=(0, 0, -sx * 24.0), bevel=0.02)
    mb.icosphere(0.0, 3.22, 0.0, 0.24, 0.26, 0.24, subdiv=1, role="Mat_Vurgu", seed=17, noise=0.05)
    mb.build_and_export(p("SM_YIS_HeykelKaide"))


def make_entrance_arch_sign_4m():
    """SM_YIS_TabelaKemeri_4m: 4.0m wide x 3.8m tall overhead gateway sign arch (open 3.2m walk-through!)."""
    mb = MeshBuilder("SM_YIS_TabelaKemeri_4m")
    # Left & right structural pylons (X: 0..0.40 and 3.60..4.00 -> bottom-start-center matching DVR_4m!)
    for px in (0.20, 3.80):
        mb.tapered_box(px, 0.24, 0.0, 0.44, 0.48, 0.36, 0.40, 0.48, role="Mat_Koyu", bevel=0.018)
        mb.tapered_box(px, 1.95, 0.0, 0.34, 0.36, 0.30, 0.32, 3.00, role="Mat_Metal", bevel=0.018)
    # Overhead illuminated sign gantry box (Y=2.95..3.80 -> generous 2.95m vertical clearance!)
    mb.box_ab(-0.08, 2.95, -0.26, 4.08, 3.80, 0.26, role="Mat_Koyu", bevel=0.025)
    mb.box_ab(0.24, 3.10, -0.28, 3.76, 3.65, 0.28, role="Mat_Vurgu", bevel=0.01)
    # Overhead light hoods
    for lx in (1.0, 2.0, 3.0):
        mb.box(lx, 3.82, -0.34, 0.26, 0.08, 0.16, role="Mat_Metal", bevel=0.008)
    mb.build_and_export(p("SM_YIS_TabelaKemeri_4m"))


# ---------------- VERTICALITY & ARCHITECTURE (4) ----------------

def make_caged_ladder_4m():
    """SM_ARC_TirmanmaMerdiveni_4m: 4.0m tall industrial wall ladder with upper safety cage (back-mount Z=0)."""
    mb = MeshBuilder("SM_ARC_TirmanmaMerdiveni_4m")
    # Twin vertical rails along Y=0..4.0 at Z=+0.18
    for sx in (-0.26, 0.26):
        mb.cylinder(sx, 2.00, 0.18, 0.028, 4.00, axis="Y", segs=8, role="Mat_Koyu")
        # Wall stand-off brackets
        for by in (0.30, 1.50, 2.70, 3.80):
            mb.box_ab(sx - 0.025, by - 0.03, 0.0, sx + 0.025, by + 0.03, 0.18, role="Mat_Metal")
    # 13 anti-slip yellow rungs (every 0.30m)
    for i in range(13):
        ry = 0.24 + i * 0.30
        mb.cylinder(0.0, ry, 0.18, 0.020, 0.52, axis="X", segs=8, role="Mat_Vurgu")
    # Upper protective hoop cage (Y=2.2..4.0)
    for hy in (2.30, 3.10, 3.90):
        # 3-segment octagonal hoop arching out to Z=0.72
        mb.box_ab(-0.34, hy - 0.022, 0.18, -0.28, hy + 0.022, 0.66, role="Mat_Metal")
        mb.box_ab(0.28, hy - 0.022, 0.18, 0.34, hy + 0.022, 0.66, role="Mat_Metal")
        mb.box_ab(-0.34, hy - 0.022, 0.64, 0.34, hy + 0.022, 0.70, role="Mat_Metal")
    for sx in (-0.31, 0.0, 0.31):
        mb.box_ab(sx - 0.018, 2.30, 0.65, sx + 0.018, 3.90, 0.69, role="Mat_Koyu")
    mb.build_and_export(p("SM_ARC_TirmanmaMerdiveni_4m"))


def make_catwalk_bridge_4m():
    """SM_ARC_Kopru_4m: 4.0m x 2.0m elevated industrial catwalk walkway (pivot start-center (0,0,0), extends +X)."""
    mb = MeshBuilder("SM_ARC_Kopru_4m")
    # Main steel deck slab (Y=-0.20..0.0, X=0..4, Z=-1..+1)
    mb.box_ab(0.0, -0.20, -1.00, 4.0, 0.0, 1.00, role="Mat_Metal", bevel=0.015)
    mb.box_ab(0.06, -0.02, -0.88, 3.94, 0.01, 0.88, role="Mat_Koyu")
    # Under-deck I-beam girders + yellow side toe-kick boards
    for sz in (-0.98, 0.98):
        mb.box_ab(0.0, -0.24, sz - 0.04, 4.0, 0.14, sz + 0.04, role="Mat_Vurgu", bevel=0.008)
        # Side safety guardrails (Y=0..1.05)
        for px in (0.10, 1.35, 2.65, 3.90):
            mb.box_ab(px - 0.035, 0.0, sz - 0.035, px + 0.035, 1.05, sz + 0.035, role="Mat_Koyu", bevel=0.006)
        mb.box_ab(0.06, 0.98, sz - 0.035, 3.94, 1.06, sz + 0.035, role="Mat_Vurgu", bevel=0.008)
        mb.box_ab(0.06, 0.54, sz - 0.025, 3.94, 0.60, sz + 0.025, role="Mat_Metal")
    mb.build_and_export(p("SM_ARC_Kopru_4m"))


def make_ramp_20deg():
    """SM_ARC_Rampa_20deg_G2_Y2: 2.0m wide x 2.0m rise x 5.5m run = 20.0 deg smooth LD Rule 18 ramp (rises +Z)."""
    mb = MeshBuilder("SM_ARC_Rampa_20deg_G2_Y2")
    # Solid sloped wedge (X: -1..+1, Z: 0..5.5, Y: 0 -> 2.0) -> slope = atan2(2.0, 5.5) = 19.98 deg <= 35 deg!
    wedge = [(0.0, 0.0), (0.0, 5.5), (2.0, 5.5)]
    mb.extrude_profile_x(-0.92, 0.92, wedge, role="Mat_Zemin")
    # Armored raised side curbs (flush max Y <= 2.00 so LD Rule 18 slope stays exactly 20 deg!)
    curb = [(0.0, 0.0), (0.0, 5.5), (2.0, 5.5), (2.0, 5.25), (0.08, 0.0)]
    mb.extrude_profile_x(-1.00, -0.92, curb, role="Mat_Koyu")
    mb.extrude_profile_x(0.92, 1.00, curb, role="Mat_Koyu")
    # Grip traction ribs along slope
    for i in range(1, 10):
        t = i / 10.0
        rz = t * 5.5
        ry = t * 2.0
        mb.box(0.0, ry + 0.005, rz, 1.72, 0.02, 0.08, role="Mat_Vurgu", rot_euler_deg=(-20.0, 0, 0))
    mb.build_and_export(p("SM_ARC_Rampa_20deg_G2_Y2"))


def make_skylight_ceiling_4x4():
    """SM_ARC_TavanIzgara_4x4: 4x4m industrial skylight ceiling panel (pivot corner (0,0,0), slab Y=0..0.28)."""
    mb = MeshBuilder("SM_ARC_TavanIzgara_4x4")
    # Perimeter frame leaving a dramatic 2.8x2.8m sun-shaft skylight opening in the center!
    mb.box_ab(0.0, 0.0, 0.0, 4.0, 0.28, 0.60, role="Mat_Ikincil_Duvar", bevel=0.015)
    mb.box_ab(0.0, 0.0, 3.40, 4.0, 0.28, 4.0, role="Mat_Ikincil_Duvar", bevel=0.015)
    mb.box_ab(0.0, 0.0, 0.60, 0.60, 0.28, 3.40, role="Mat_Ikincil_Duvar", bevel=0.015)
    mb.box_ab(3.40, 0.0, 0.60, 4.0, 0.28, 3.40, role="Mat_Ikincil_Duvar", bevel=0.015)
    # Dark steel skylight mullions casting crisp striped shadows!
    for gx in (1.30, 2.00, 2.70):
        mb.box_ab(gx - 0.05, 0.04, 0.58, gx + 0.05, 0.24, 3.42, role="Mat_Koyu", bevel=0.008)
    for gz in (1.30, 2.70):
        mb.box_ab(0.58, 0.08, gz - 0.04, 3.42, 0.22, gz + 0.04, role="Mat_Metal")
    mb.build_and_export(p("SM_ARC_TavanIzgara_4x4"))


# ---------------- STORYTELLING CLUTTER & COVER (8) ----------------

def make_cable_spool():
    """SM_DTL_KabloMakarasi: 1.08m tall heavy wooden/steel cable drum (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_DTL_KabloMakarasi")
    # Twin octagonal heavy wooden flanges resting upright on rim (radius=0.54 -> height=1.08m!)
    for sx in (-0.34, 0.34):
        mb.cylinder(sx, 0.54, 0.0, 0.54, 0.08, axis="X", segs=12, role="Mat_Siper", bevel_caps=0.015)
        mb.cylinder(sx, 0.54, 0.0, 0.14, 0.10, axis="X", segs=10, role="Mat_Koyu")
    # Thick coiled dark/yellow industrial cable core
    mb.cylinder(0.0, 0.54, 0.0, 0.42, 0.62, axis="X", segs=14, role="Mat_Koyu")
    for cx in (-0.22, -0.07, 0.07, 0.22):
        mb.cylinder(cx, 0.54, 0.0, 0.435, 0.055, axis="X", segs=14, role="Mat_Vurgu")
    # Floor wheel chocks so it looks grounded
    for sz in (-0.24, 0.24):
        mb.box(0.0, 0.05, sz, 0.78, 0.10, 0.12, role="Mat_Koyu", bevel=0.01)
    mb.build_and_export(p("SM_DTL_KabloMakarasi"))


def make_hand_truck():
    """SM_DTL_ElArabasi: Stylized loaded industrial sack barrow / hand truck (1.28m tall)."""
    mb = MeshBuilder("SM_DTL_ElArabasi")
    # Twin pneumatic wheels + axle
    for sx in (-0.28, 0.28):
        mb.cylinder(sx, 0.14, -0.14, 0.14, 0.07, axis="X", segs=12, role="Mat_Koyu", bevel_caps=0.01)
        mb.cylinder(sx, 0.14, -0.14, 0.06, 0.08, axis="X", segs=8, role="Mat_Metal")
    mb.cylinder(0.0, 0.14, -0.14, 0.025, 0.56, axis="X", segs=8, role="Mat_Metal")
    # Steel toe plate + upright tubular red frame
    mb.box_ab(-0.28, 0.02, -0.10, 0.28, 0.06, 0.34, role="Mat_Metal", bevel=0.008)
    for sx in (-0.24, 0.24):
        mb.cylinder(sx, 0.66, -0.08, 0.022, 1.24, axis="Y", segs=8, role="Mat_Tehlike")
    for ry in (0.34, 0.68, 1.02, 1.24):
        mb.cylinder(0.0, ry, -0.08, 0.020, 0.48, axis="X", segs=8, role="Mat_Tehlike")
    # Stacked cargo boxes resting on toe plate
    mb.box_ab(-0.22, 0.06, -0.04, 0.22, 0.50, 0.32, role="Mat_Esya", bevel=0.015)
    mb.box(0.02, 0.68, 0.12, 0.36, 0.34, 0.30, role="Mat_Siper", rot_euler_deg=(0, 8.0, 0), bevel=0.015)
    mb.build_and_export(p("SM_DTL_ElArabasi"))


def make_fire_extinguisher():
    """SM_DTL_YanginTupu: 0.72m tall stylized bright red fire extinguisher."""
    mb = MeshBuilder("SM_DTL_YanginTupu")
    mb.cylinder(0.0, 0.26, 0.0, 0.11, 0.52, axis="Y", segs=14, role="Mat_Tehlike", bevel_caps=0.025)
    mb.sphere(0.0, 0.52, 0.0, 0.108, 0.085, 0.108, segs=12, rings=6, role="Mat_Tehlike")
    # Label band
    mb.cylinder(0.0, 0.32, 0.0, 0.113, 0.14, axis="Y", segs=14, role="Mat_Duvar")
    # Brass valve neck + squeeze lever + side horn hose
    mb.cylinder(0.0, 0.63, 0.0, 0.032, 0.09, axis="Y", segs=10, role="Mat_Vurgu")
    mb.box(0.06, 0.68, 0.0, 0.14, 0.03, 0.04, role="Mat_Koyu", rot_euler_deg=(0, 0, 16.0), bevel=0.005)
    mb.box(-0.12, 0.48, 0.0, 0.04, 0.34, 0.04, role="Mat_Koyu", bevel=0.008)
    mb.cylinder(-0.13, 0.26, 0.04, 0.038, 0.16, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.020)
    mb.build_and_export(p("SM_DTL_YanginTupu"))


def make_traffic_cones():
    """SM_DTL_TrafikKonisi: 3-cone stylized hazard cluster."""
    mb = MeshBuilder("SM_DTL_TrafikKonisi")
    placements = [(-0.36, -0.10, 12.0), (0.28, -0.18, -18.0), (0.04, 0.32, 30.0)]
    for cx, cz, ry in placements:
        mb.box(cx, 0.025, cz, 0.34, 0.05, 0.34, role="Mat_Koyu", rot_euler_deg=(0, ry, 0), bevel=0.008)
        mb.cylinder(cx, 0.34, cz, 0.125, 0.58, axis="Y", segs=10, role="Mat_Tehlike", radius_top=0.035)
        mb.cylinder(cx, 0.42, cz, 0.088, 0.12, axis="Y", segs=10, role="Mat_Duvar", radius_top=0.070)
    mb.build_and_export(p("SM_DTL_TrafikKonisi"))


def make_brutalist_planter():
    """SM_DTL_SaksiBitki: 1.0m architectural concrete planter with stylized angular agave leaves."""
    mb = MeshBuilder("SM_DTL_SaksiBitki")
    mb.tapered_box(0.0, 0.34, 0.0, 0.86, 0.86, 1.02, 1.02, 0.68, role="Mat_Ikincil_Duvar", bevel=0.025)
    mb.box_ab(-0.42, 0.60, -0.42, 0.42, 0.66, 0.42, role="Mat_Koyu")
    # Stylized architectural radial spiked agave/monstera leaves (zero blobby foliage!)
    for i in range(8):
        ang = i * 45.0
        rad = math.radians(ang)
        lx, lz = math.cos(rad) * 0.24, math.sin(rad) * 0.24
        mb.tapered_box(lx, 0.88, lz, 0.16, 0.05, 0.03, 0.02, 0.66, role="Mat_Esya", rot_euler_deg=(0, -ang + 90.0, -34.0), bevel=0.008)
    for i in range(5):
        ang = i * 72.0 + 18.0
        rad = math.radians(ang)
        lx, lz = math.cos(rad) * 0.12, math.sin(rad) * 0.12
        mb.tapered_box(lx, 0.98, lz, 0.14, 0.05, 0.025, 0.02, 0.72, role="Mat_Esya", rot_euler_deg=(0, -ang + 90.0, -16.0), bevel=0.008)
    mb.build_and_export(p("SM_DTL_SaksiBitki"))


def make_whiteboard():
    """SM_DTL_BeyazTahta: 1.8m wide rolling tactical briefing whiteboard (1.92m tall)."""
    mb = MeshBuilder("SM_DTL_BeyazTahta")
    # Rolling side T-legs
    for sx in (-0.82, 0.82):
        mb.box_ab(sx - 0.04, 0.06, -0.34, sx + 0.04, 0.12, 0.34, role="Mat_Koyu", bevel=0.008)
        for wz in (-0.28, 0.28):
            mb.cylinder(sx, 0.04, wz, 0.04, 0.04, axis="X", segs=8, role="Mat_Koyu")
        mb.box_ab(sx - 0.035, 0.12, -0.04, sx + 0.035, 1.88, 0.04, role="Mat_Metal", bevel=0.006)
    # Framed whiteboard slab + marker tray + tactical map pins
    mb.box_ab(-0.80, 0.86, -0.045, 0.80, 1.86, 0.045, role="Mat_Koyu", bevel=0.01)
    mb.box_ab(-0.74, 0.92, -0.052, 0.74, 1.80, 0.052, role="Mat_Duvar")
    mb.box_ab(-0.62, 0.80, -0.14, 0.62, 0.86, -0.04, role="Mat_Metal", bevel=0.006)
    # Stylized tactical chart sticky notes on front (-Z)
    for nx, ny, role in ((-0.45, 1.54, "Mat_Vurgu"), (-0.18, 1.50, "Mat_Tehlike"), (0.28, 1.46, "Mat_Karakter"), (0.48, 1.24, "Mat_Vurgu")):
        mb.box(nx, ny, -0.060, 0.18, 0.16, 0.015, role=role)
    mb.build_and_export(p("SM_DTL_BeyazTahta"))


def make_vending_machine():
    """SM_DTL_OtomatMakinesi: 1.10m x 2.06m x 0.88m retro-stylized glowing vending machine (LD YuksekSiper >= 1.90m)."""
    mb = MeshBuilder("SM_DTL_OtomatMakinesi")
    mb.box_ab(-0.54, 0.06, -0.42, 0.54, 2.06, 0.42, role="Mat_Tehlike", bevel=0.025)
    # Feet
    for fx in (-0.44, 0.44):
        for fz in (-0.34, 0.34):
            mb.box_ab(fx - 0.05, 0.0, fz - 0.05, fx + 0.05, 0.07, fz + 0.05, role="Mat_Koyu")
    # Front illuminated glass display cabinet (-Z) + stocked cans + keypad + dispense slot
    mb.box_ab(-0.46, 0.72, -0.44, 0.14, 1.92, -0.40, role="Mat_Koyu", bevel=0.012)
    mb.box_ab(-0.42, 0.78, -0.45, 0.10, 1.86, -0.43, role="Mat_Vurgu")
    # 4 Shelf dividers across display
    for sy in (1.02, 1.28, 1.54, 1.80):
        mb.box_ab(-0.43, sy - 0.018, -0.455, 0.11, sy + 0.018, -0.425, role="Mat_Koyu")
    # Right keypad + coin slot panel
    mb.box_ab(0.20, 0.96, -0.445, 0.46, 1.64, -0.41, role="Mat_Koyu", bevel=0.01)
    mb.box_ab(0.24, 1.44, -0.455, 0.42, 1.56, -0.435, role="Mat_Vurgu")
    mb.box_ab(0.24, 1.10, -0.455, 0.42, 1.36, -0.435, role="Mat_Metal")
    # Lower pickup chute
    mb.box_ab(-0.42, 0.22, -0.45, 0.36, 0.56, -0.40, role="Mat_Koyu", bevel=0.012)
    mb.build_and_export(p("SM_DTL_OtomatMakinesi"))


def make_tool_cart():
    """SM_DTL_AletArabasi: 1.10m x 1.02m x 0.62m rolling workshop mechanic tool cabinet (LD AlcakSiper 0.90-1.20m)."""
    mb = MeshBuilder("SM_DTL_AletArabasi")
    for wx in (-0.42, 0.42):
        for wz in (-0.22, 0.22):
            mb.cylinder(wx, 0.06, wz, 0.06, 0.05, axis="X", segs=10, role="Mat_Koyu")
    mb.box_ab(-0.52, 0.12, -0.29, 0.52, 0.96, 0.29, role="Mat_Tehlike", bevel=0.018)
    # Recessed dark rubber top workbench mat (max Y = 1.02m!)
    mb.box_ab(-0.54, 0.95, -0.31, 0.54, 1.02, 0.31, role="Mat_Koyu", bevel=0.012)
    # 5 wide metallic drawer pulls on front (-Z)
    for i in range(5):
        dy = 0.22 + i * 0.15
        mb.box_ab(-0.46, dy - 0.05, -0.31, 0.46, dy + 0.05, -0.285, role="Mat_Siper", bevel=0.006)
        mb.box_ab(-0.34, dy - 0.014, -0.33, 0.34, dy + 0.014, -0.305, role="Mat_Metal")
    # Side push handle bar (+X)
    mb.cylinder(0.58, 0.86, 0.0, 0.022, 0.44, axis="Z", segs=8, role="Mat_Metal")
    for hz in (-0.18, 0.18):
        mb.box_ab(0.51, 0.84, hz - 0.02, 0.58, 0.88, hz + 0.02, role="Mat_Koyu")
    mb.build_and_export(p("SM_DTL_AletArabasi"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_water_tower()
    make_radio_tower()
    make_monument_statue()
    make_entrance_arch_sign_4m()
    make_caged_ladder_4m()
    make_catwalk_bridge_4m()
    make_ramp_20deg()
    make_skylight_ceiling_4x4()
    make_cable_spool()
    make_hand_truck()
    make_fire_extinguisher()
    make_traffic_cones()
    make_brutalist_planter()
    make_whiteboard()
    make_vending_machine()
    make_tool_cart()
    print("PACK 9 COMPLETE: 16 Maket-Cizgi landmarks, verticality & storytelling clutter FBXs exported.")


if __name__ == "__main__":
    main()
