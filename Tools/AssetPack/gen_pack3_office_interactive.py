"""
Pack 3: Office, Interactive Props, Lighting Fixtures & Pickups (16 FBX assets).
Exports to Assets/_JamKit/AssetPack/Models/03_Ofis_Etkilesim/

Conventions:
- Floor-standing props: bottom-center pivot (0, 0, 0).
- Wall-mounted props (DuvarSalteri, DuvarAlarmi, GuvenlikKamerasi): back-mount at Z=0, extending +Z.
- Ceiling-mounted props (TavanFloresan): top-mount at Y=0, extending -Y.
- Cover heights: DosyaDolabi = 1.12m (AlcakSiper 0.90-1.20m), SunucuRafi = 2.20m (YuksekSiper >= 1.90m).
"""

import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from blender_lib import MeshBuilder

OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Models", "03_Ofis_Etkilesim")
)


def p(name):
    return os.path.join(OUT_DIR, f"{name}.fbx")


def make_desk():
    """SM_OFIS_Masa: 1.60m x 0.78m x 0.80m office/tactical desk."""
    mb = MeshBuilder("SM_OFIS_Masa")
    # Tabletop
    mb.box_ab(-0.80, 0.72, -0.40, 0.80, 0.78, 0.40, role="Mat_Esya", bevel=0.015)
    # Dark desk mat & cable grommet
    mb.box_ab(-0.32, 0.78, -0.26, 0.32, 0.79, 0.14, role="Mat_Koyu", bevel=0.004)
    mb.cylinder(0.55, 0.782, 0.25, 0.04, 0.012, axis="Y", segs=12, role="Mat_Metal")
    # Modesty back panel
    mb.box_ab(-0.72, 0.22, 0.30, 0.72, 0.72, 0.34, role="Mat_Ikincil_Duvar")
    # Left drawer pedestal
    mb.box_ab(-0.76, 0.04, -0.36, -0.32, 0.72, 0.36, role="Mat_Metal", bevel=0.012)
    for dy in (0.14, 0.35, 0.56):
        mb.box_ab(-0.73, dy - 0.08, -0.38, -0.35, dy + 0.08, -0.355, role="Mat_Ikincil_Duvar", bevel=0.006)
        mb.box_ab(-0.62, dy - 0.015, -0.405, -0.46, dy + 0.015, -0.375, role="Mat_Koyu", bevel=0.004)
    # Right legs & side frame
    for lz in (-0.33, 0.33):
        mb.box_ab(0.68, 0.0, lz - 0.03, 0.75, 0.72, lz + 0.03, role="Mat_Koyu", bevel=0.006)
    mb.box_ab(0.68, 0.12, -0.33, 0.75, 0.17, 0.33, role="Mat_Koyu")
    # Feet under pedestal
    for fx in (-0.70, -0.38):
        for fz in (-0.30, 0.30):
            mb.box_ab(fx - 0.03, 0.0, fz - 0.03, fx + 0.03, 0.04, fz + 0.03, role="Mat_Koyu")
    mb.build_and_export(p("SM_OFIS_Masa"))


def make_chair():
    """SM_OFIS_Sandalye: 0.58m x 0.96m x 0.58m stylized office swivel chair."""
    mb = MeshBuilder("SM_OFIS_Sandalye")
    # 5-star base with casters
    mb.cylinder(0.0, 0.10, 0.0, 0.05, 0.08, axis="Y", segs=12, role="Mat_Koyu")
    for i in range(5):
        ang = math.radians(i * 72.0)
        dx, dz = math.cos(ang), math.sin(ang)
        mb.box(dx * 0.14, 0.08, dz * 0.14, 0.26, 0.035, 0.04, role="Mat_Koyu", rot_euler_deg=(0, -i * 72.0, 0), bevel=0.005)
        mb.cylinder(dx * 0.25, 0.035, dz * 0.25, 0.035, 0.04, axis="Y", segs=10, role="Mat_Metal")
    # Gas lift column
    mb.cylinder(0.0, 0.28, 0.0, 0.032, 0.32, axis="Y", segs=12, role="Mat_Metal")
    # Seat mechanism & cushion
    mb.box_ab(-0.14, 0.41, -0.14, 0.14, 0.45, 0.14, role="Mat_Koyu")
    mb.box_ab(-0.26, 0.45, -0.25, 0.26, 0.52, 0.25, role="Mat_Karakter", bevel=0.025, segments=2)
    # Armrests
    for sx in (-1, 1):
        mb.box_ab(sx * 0.25 - 0.02, 0.48, -0.05, sx * 0.25 + 0.02, 0.67, 0.05, role="Mat_Koyu", bevel=0.005)
        mb.box_ab(sx * 0.26 - 0.035, 0.66, -0.18, sx * 0.26 + 0.035, 0.70, 0.16, role="Mat_Koyu", bevel=0.01)
    # Backrest spine & cushion
    mb.box_ab(-0.04, 0.45, 0.20, 0.04, 0.80, 0.26, role="Mat_Koyu", bevel=0.008)
    mb.box(0.0, 0.76, 0.22, 0.46, 0.40, 0.08, role="Mat_Karakter", rot_euler_deg=(-7.0, 0, 0), bevel=0.025, segments=2)
    mb.build_and_export(p("SM_OFIS_Sandalye"))


def make_computer():
    """SM_OFIS_Bilgisayar: 0.78m x 0.46m x 0.42m monitor + keyboard + mouse + mini tower."""
    mb = MeshBuilder("SM_OFIS_Bilgisayar")
    # Monitor base & neck
    mb.box_ab(-0.22, 0.0, -0.06, 0.06, 0.022, 0.12, role="Mat_Koyu", bevel=0.006)
    mb.box_ab(-0.11, 0.02, 0.03, -0.05, 0.22, 0.08, role="Mat_Koyu", bevel=0.006)
    # Widescreen monitor housing & screen
    mb.box(-0.08, 0.28, 0.02, 0.52, 0.32, 0.045, role="Mat_Koyu", rot_euler_deg=(-6.0, 0, 0), bevel=0.01)
    mb.box(-0.08, 0.285, -0.004, 0.47, 0.27, 0.012, role="Mat_Vurgu", rot_euler_deg=(-6.0, 0, 0))
    # Keyboard
    mb.box(-0.08, 0.016, -0.15, 0.40, 0.026, 0.14, role="Mat_Koyu", rot_euler_deg=(5.0, 0, 0), bevel=0.005)
    mb.box(-0.08, 0.030, -0.15, 0.36, 0.012, 0.10, role="Mat_Metal", rot_euler_deg=(5.0, 0, 0))
    # Mouse
    mb.box_ab(0.16, 0.0, -0.19, 0.23, 0.03, -0.10, role="Mat_Koyu", bevel=0.01)
    # Mini PC Tower on right
    mb.box_ab(0.24, 0.0, -0.06, 0.40, 0.36, 0.20, role="Mat_Metal", bevel=0.012)
    mb.box_ab(0.25, 0.02, -0.07, 0.39, 0.34, -0.055, role="Mat_Koyu", bevel=0.005)
    mb.box_ab(0.27, 0.28, -0.078, 0.37, 0.30, -0.068, role="Mat_Vurgu")
    mb.build_and_export(p("SM_OFIS_Bilgisayar"))


def make_filing_cabinet():
    """SM_OFIS_DosyaDolabi: 0.56m x 1.12m x 0.64m (LD AlcakSiper valid: 0.90-1.20m)."""
    mb = MeshBuilder("SM_OFIS_DosyaDolabi")
    # Main steel cabinet body
    mb.box_ab(-0.28, 0.02, -0.32, 0.28, 1.12, 0.32, role="Mat_Metal", bevel=0.015)
    # Dark plinth
    mb.box_ab(-0.26, 0.0, -0.30, 0.26, 0.03, 0.30, role="Mat_Koyu")
    # 3 Drawer fronts with handles and label frames
    for idx in range(3):
        y0 = 0.06 + idx * 0.34
        y1 = y0 + 0.30
        mb.box_ab(-0.24, y0, -0.345, 0.24, y1, -0.315, role="Mat_Ikincil_Duvar", bevel=0.008)
        # Handle
        mb.box_ab(-0.10, y1 - 0.09, -0.375, 0.10, y1 - 0.055, -0.34, role="Mat_Koyu", bevel=0.005)
        # Accent label tag
        mb.box_ab(-0.07, y1 - 0.16, -0.355, 0.07, y1 - 0.11, -0.34, role="Mat_Vurgu")
    mb.build_and_export(p("SM_OFIS_DosyaDolabi"))


def make_server_rack():
    """SM_OFIS_SunucuRafi: 0.80m x 2.20m x 0.90m (LD YuksekSiper valid >= 1.90m)."""
    mb = MeshBuilder("SM_OFIS_SunucuRafi")
    # Outer chassis frame
    mb.box_ab(-0.40, 0.04, -0.45, 0.40, 2.20, 0.45, role="Mat_Koyu", bevel=0.018)
    # Leveling feet
    for fx in (-0.34, 0.34):
        for fz in (-0.38, 0.38):
            mb.cylinder(fx, 0.02, fz, 0.04, 0.04, axis="Y", segs=8, role="Mat_Metal")
    # Side cooling louver frames
    for sx in (-1, 1):
        x0 = sx * 0.40 - (0.02 if sx > 0 else 0.0)
        x1 = sx * 0.40 + (0.0 if sx > 0 else 0.02)
        mb.box_ab(x0 - 0.008, 0.16, -0.36, x1 + 0.008, 2.06, 0.36, role="Mat_Metal", bevel=0.006)
    # 7 Stacked blade server units on front (-Z)
    for i in range(7):
        y0 = 0.16 + i * 0.27
        mb.box_ab(-0.34, y0, -0.475, 0.34, y0 + 0.22, -0.445, role="Mat_Metal", bevel=0.006)
        mb.box_ab(-0.30, y0 + 0.04, -0.485, 0.12, y0 + 0.17, -0.472, role="Mat_Koyu")
        led_role = "Mat_Tehlike" if i in (2, 5) else "Mat_Vurgu"
        mb.box_ab(0.18, y0 + 0.08, -0.488, 0.30, y0 + 0.13, -0.472, role=led_role)
    # Top ventilation unit
    mb.box_ab(-0.32, 2.20, -0.32, 0.32, 2.26, 0.32, role="Mat_Metal", bevel=0.01)
    mb.build_and_export(p("SM_OFIS_SunucuRafi"))


def make_control_terminal():
    """SM_ETK_KontrolTerminali: 0.96m x 1.48m x 0.72m standing interactive terminal."""
    mb = MeshBuilder("SM_ETK_KontrolTerminali")
    # Heavy base plinth
    mb.box_ab(-0.46, 0.0, -0.34, 0.46, 0.14, 0.34, role="Mat_Koyu", bevel=0.015)
    # Main vertical pedestal
    mb.box_ab(-0.40, 0.14, -0.22, 0.40, 0.92, 0.28, role="Mat_Metal", bevel=0.015)
    mb.box_ab(-0.32, 0.24, -0.24, 0.32, 0.76, -0.21, role="Mat_Ikincil_Duvar", bevel=0.008)
    # Slanted keyboard/button console desk
    mb.box(0.0, 0.96, -0.10, 0.92, 0.16, 0.56, role="Mat_Metal", rot_euler_deg=(18.0, 0, 0), bevel=0.015)
    # Backlit keypad & chunky red emergency button
    mb.box(-0.14, 1.03, -0.14, 0.42, 0.04, 0.24, role="Mat_Koyu", rot_euler_deg=(18.0, 0, 0), bevel=0.006)
    mb.box(-0.14, 1.055, -0.14, 0.34, 0.02, 0.16, role="Mat_Vurgu", rot_euler_deg=(18.0, 0, 0))
    mb.cylinder(0.26, 1.04, -0.16, 0.065, 0.06, axis="Y", segs=14, role="Mat_Tehlike", bevel_caps=0.01)
    # Upper display hood
    mb.box(0.0, 1.24, 0.14, 0.88, 0.44, 0.32, role="Mat_Koyu", rot_euler_deg=(-12.0, 0, 0), bevel=0.02)
    # Main glowing monitor screen
    mb.box(0.0, 1.25, -0.015, 0.76, 0.34, 0.03, role="Mat_Vurgu", rot_euler_deg=(-12.0, 0, 0))
    # Top status bar
    mb.box_ab(-0.34, 1.44, 0.06, 0.34, 1.48, 0.22, role="Mat_Vurgu", bevel=0.008)
    mb.build_and_export(p("SM_ETK_KontrolTerminali"))


def make_wall_switch():
    """SM_ETK_DuvarSalteri: 0.34m x 0.54m x 0.24m wall-mounted lever breaker (Z=0 mount)."""
    mb = MeshBuilder("SM_ETK_DuvarSalteri")
    # Mounting backplate flush at Z=0
    mb.box_ab(-0.17, -0.27, 0.0, 0.17, 0.27, 0.04, role="Mat_Koyu", bevel=0.008)
    # Breaker box housing
    mb.box_ab(-0.14, -0.22, 0.04, 0.14, 0.22, 0.14, role="Mat_Metal", bevel=0.012)
    # Top warning lamp
    mb.cylinder(0.0, 0.14, 0.16, 0.042, 0.05, axis="Z", segs=12, role="Mat_Vurgu", bevel_caps=0.008)
    # Side lever pivot + arms + grip bar
    for sx in (-1, 1):
        mb.box_ab(sx * 0.145 - 0.015, -0.06, 0.08, sx * 0.145 + 0.015, 0.06, 0.22, role="Mat_Koyu", bevel=0.004)
    mb.cylinder(0.0, 0.02, 0.21, 0.028, 0.34, axis="X", segs=12, role="Mat_Tehlike", bevel_caps=0.006)
    # Danger stripe plate at bottom
    mb.box_ab(-0.10, -0.18, 0.14, 0.10, -0.10, 0.155, role="Mat_Vurgu")
    mb.build_and_export(p("SM_ETK_DuvarSalteri"))


def make_energy_cell():
    """SM_ETK_EnerjiPili: 0.34m x 0.52m x 0.34m carryable energy battery core."""
    mb = MeshBuilder("SM_ETK_EnerjiPili")
    # Bottom and top octagonal end-caps
    mb.cylinder(0.0, 0.045, 0.0, 0.17, 0.09, axis="Y", segs=8, role="Mat_Koyu", bevel_caps=0.012)
    mb.cylinder(0.0, 0.395, 0.0, 0.17, 0.09, axis="Y", segs=8, role="Mat_Koyu", bevel_caps=0.012)
    # Glowing energy core cylinder
    mb.cylinder(0.0, 0.22, 0.0, 0.135, 0.28, axis="Y", segs=16, role="Mat_Vurgu")
    # Mid metal collar ring
    mb.cylinder(0.0, 0.22, 0.0, 0.155, 0.045, axis="Y", segs=8, role="Mat_Metal")
    # 4 Protective vertical guard struts
    for i in range(4):
        ang = math.radians(i * 90.0 + 45.0)
        px, pz = math.cos(ang) * 0.155, math.sin(ang) * 0.155
        mb.box(px, 0.22, pz, 0.042, 0.30, 0.042, role="Mat_Metal", rot_euler_deg=(0, 45.0, 0), bevel=0.006)
    # Top carry handle arch
    for sx in (-0.09, 0.09):
        mb.box_ab(sx - 0.018, 0.44, -0.022, sx + 0.018, 0.50, 0.022, role="Mat_Metal")
    mb.box_ab(-0.11, 0.48, -0.026, 0.11, 0.52, 0.026, role="Mat_Tehlike", bevel=0.008)
    mb.build_and_export(p("SM_ETK_EnerjiPili"))


def make_energy_socket():
    """SM_ETK_EnerjiYuvasi: 0.68m x 0.92m x 0.68m receptacle dock for SM_ETK_EnerjiPili."""
    mb = MeshBuilder("SM_ETK_EnerjiYuvasi")
    # Heavy octagonal pedestal base
    mb.cylinder(0.0, 0.08, 0.0, 0.34, 0.16, axis="Y", segs=8, role="Mat_Koyu", bevel_caps=0.015)
    mb.cylinder(0.0, 0.36, 0.0, 0.28, 0.42, axis="Y", segs=8, role="Mat_Metal", bevel_caps=0.015)
    # Recessed cradle ring at top (4 jaws framing the empty battery slot)
    mb.cylinder(0.0, 0.59, 0.0, 0.20, 0.05, axis="Y", segs=16, role="Mat_Vurgu")
    for i in range(4):
        ang = math.radians(i * 90.0)
        px, pz = math.cos(ang) * 0.23, math.sin(ang) * 0.23
        mb.box(px, 0.74, pz, 0.10, 0.34, 0.10, role="Mat_Koyu", rot_euler_deg=(0, -i * 90.0, 0), bevel=0.01)
        mb.box(px * 0.85, 0.76, pz * 0.85, 0.04, 0.24, 0.04, role="Mat_Vurgu", rot_euler_deg=(0, -i * 90.0, 0))
    # Front status panel
    mb.box_ab(-0.16, 0.24, -0.30, 0.16, 0.48, -0.24, role="Mat_Koyu", bevel=0.008)
    mb.box_ab(-0.12, 0.30, -0.312, 0.12, 0.42, -0.295, role="Mat_Vurgu")
    mb.build_and_export(p("SM_ETK_EnerjiYuvasi"))


def make_ceiling_lamp():
    """SM_ISK_TavanFloresan: 1.50m x 0.16m x 0.36m ceiling fixture (top-mount at Y=0)."""
    mb = MeshBuilder("SM_ISK_TavanFloresan")
    # Ceiling mount stubs
    for sx in (-0.52, 0.52):
        mb.box_ab(sx - 0.04, -0.05, -0.06, sx + 0.04, 0.0, 0.06, role="Mat_Koyu")
    # Sloped reflector hood
    profile = [(-0.04, -0.10), (-0.04, 0.10), (-0.12, 0.18), (-0.14, 0.18), (-0.06, 0.09), (-0.06, -0.09), (-0.14, -0.18), (-0.12, -0.18)]
    mb.extrude_profile_x(-0.75, 0.75, profile, role="Mat_Metal")
    # End caps
    for sx in (-0.75, 0.71):
        mb.box_ab(sx, -0.14, -0.18, sx + 0.04, -0.04, 0.18, role="Mat_Koyu", bevel=0.006)
    # Twin glowing fluorescent tubes
    for tz in (-0.065, 0.065):
        mb.cylinder(0.0, -0.115, tz, 0.028, 1.40, axis="X", segs=12, role="Mat_Vurgu")
    mb.build_and_export(p("SM_ISK_TavanFloresan"))


def make_wall_alarm():
    """SM_ISK_DuvarAlarmi: 0.26m x 0.26m x 0.24m wall-mounted rotating beacon (Z=0 mount)."""
    mb = MeshBuilder("SM_ISK_DuvarAlarmi")
    # Base flange
    mb.cylinder(0.0, 0.0, 0.03, 0.13, 0.06, axis="Z", segs=8, role="Mat_Koyu", bevel_caps=0.008)
    mb.cylinder(0.0, 0.0, 0.07, 0.10, 0.04, axis="Z", segs=12, role="Mat_Metal")
    # Red glowing alarm dome
    mb.cylinder(0.0, 0.0, 0.14, 0.082, 0.12, axis="Z", segs=16, role="Mat_Tehlike", radius_top=0.072)
    mb.sphere(0.0, 0.0, 0.20, 0.072, 0.072, 0.045, segs=14, rings=6, role="Mat_Tehlike")
    # 4 Protective cage struts around dome
    for i in range(4):
        ang = math.radians(i * 90.0 + 45.0)
        px, py = math.cos(ang) * 0.098, math.sin(ang) * 0.098
        mb.cylinder(px, py, 0.14, 0.010, 0.15, axis="Z", segs=6, role="Mat_Koyu")
    mb.build_and_export(p("SM_ISK_DuvarAlarmi"))


def make_street_lamp():
    """SM_ISK_SokakLambasi: 0.44m x 4.20m x 1.25m courtyard/exterior light pole."""
    mb = MeshBuilder("SM_ISK_SokakLambasi")
    # Concrete plinth
    mb.cylinder(0.0, 0.22, 0.0, 0.24, 0.44, axis="Y", segs=8, role="Mat_Ikincil_Duvar", radius_top=0.19, bevel_caps=0.015)
    # Tapered octagonal metal pole
    mb.cylinder(0.0, 2.24, 0.0, 0.11, 3.65, axis="Y", segs=8, role="Mat_Koyu", radius_top=0.068)
    # Top collar + cantilevered bracket arm (+Z forward)
    mb.cylinder(0.0, 4.08, 0.0, 0.09, 0.12, axis="Y", segs=8, role="Mat_Metal")
    mb.box(0.0, 4.10, 0.44, 0.08, 0.08, 0.92, role="Mat_Koyu", rot_euler_deg=(-8.0, 0, 0), bevel=0.008)
    # Lamp head housing + bright underside emitter
    mb.box_ab(-0.18, 4.06, 0.72, 0.18, 4.20, 1.18, role="Mat_Metal", bevel=0.018)
    mb.box_ab(-0.13, 4.04, 0.77, 0.13, 4.07, 1.13, role="Mat_Vurgu")
    mb.build_and_export(p("SM_ISK_SokakLambasi"))


def make_medkit():
    """SM_EQP_IlkyardimCantasi: 0.42m x 0.28m x 0.22m recognizable FPS health pickup."""
    mb = MeshBuilder("SM_EQP_IlkyardimCantasi")
    # Main crisp white case
    mb.box_ab(-0.21, 0.0, -0.11, 0.21, 0.24, 0.11, role="Mat_Duvar", bevel=0.022, segments=2)
    # Mid seam band & latches
    mb.box_ab(-0.215, 0.11, -0.115, 0.215, 0.13, 0.115, role="Mat_Metal")
    for sx in (-0.12, 0.12):
        mb.box_ab(sx - 0.022, 0.09, -0.126, sx + 0.022, 0.15, -0.108, role="Mat_Koyu", bevel=0.004)
    # Raised red cross emblem on BOTH front (-Z), back (+Z), and top (+Y)
    for sz in (-0.118, 0.118):
        mb.box_ab(-0.07, 0.10, sz - 0.01, 0.07, 0.14, sz + 0.01, role="Mat_Tehlike")
        mb.box_ab(-0.02, 0.05, sz - 0.01, 0.02, 0.19, sz + 0.01, role="Mat_Tehlike")
    mb.box_ab(-0.07, 0.236, -0.02, 0.07, 0.252, 0.02, role="Mat_Tehlike")
    mb.box_ab(-0.02, 0.236, -0.06, 0.02, 0.252, 0.06, role="Mat_Tehlike")
    # Top carry handle
    for sx in (-0.075, 0.075):
        mb.box_ab(sx - 0.014, 0.24, -0.018, sx + 0.014, 0.28, 0.018, role="Mat_Koyu")
    mb.box_ab(-0.09, 0.26, -0.022, 0.09, 0.288, 0.022, role="Mat_Tehlike", bevel=0.006)
    mb.build_and_export(p("SM_EQP_IlkyardimCantasi"))


def make_ammo_box():
    """SM_EQP_CephaneSandigi: 0.46m x 0.28m x 0.28m stylized ammo pickup crate."""
    mb = MeshBuilder("SM_EQP_CephaneSandigi")
    # Main body
    mb.box_ab(-0.22, 0.0, -0.13, 0.22, 0.22, 0.13, role="Mat_Esya", bevel=0.012)
    # Overhanging lid
    mb.box_ab(-0.235, 0.21, -0.145, 0.235, 0.275, 0.145, role="Mat_Esya", bevel=0.012)
    # Corner metal bumpers
    for sx in (-0.215, 0.215):
        for sz in (-0.125, 0.125):
            mb.box_ab(sx - 0.025, 0.0, sz - 0.025, sx + 0.025, 0.28, sz + 0.025, role="Mat_Koyu", bevel=0.005)
    # Front snap latch + brass ammo stripe
    mb.box_ab(-0.04, 0.15, -0.155, 0.04, 0.24, -0.13, role="Mat_Metal", bevel=0.005)
    mb.box_ab(-0.16, 0.08, -0.138, 0.16, 0.13, 0.138, role="Mat_Vurgu")
    # Top 3 stylized cartridge relief bars
    for bx in (-0.08, 0.0, 0.08):
        mb.cylinder(bx, 0.282, 0.0, 0.018, 0.12, axis="Z", segs=8, role="Mat_Vurgu")
    mb.build_and_export(p("SM_EQP_CephaneSandigi"))


def make_keycard():
    """SM_EQP_AnahtarKarti: 0.30m x 0.06m x 0.20m readable stylized security keycard."""
    mb = MeshBuilder("SM_EQP_AnahtarKarti")
    # Thick stylized card slab (oversized for crisp FPS readability!)
    mb.box_ab(-0.15, 0.0, -0.10, 0.15, 0.036, 0.10, role="Mat_Vurgu", bevel=0.008)
    # Accent clearance stripe
    mb.box_ab(-0.152, 0.008, 0.03, 0.152, 0.042, 0.075, role="Mat_Tehlike", bevel=0.003)
    # Metallic chip pad
    mb.box_ab(-0.10, 0.032, -0.055, -0.02, 0.046, 0.005, role="Mat_Metal", bevel=0.003)
    # Dark ID photo frame & text bars
    mb.box_ab(0.02, 0.034, -0.065, 0.11, 0.044, 0.005, role="Mat_Koyu")
    # Lanyard clip nub on top edge
    mb.box_ab(-0.035, 0.004, 0.095, 0.035, 0.034, 0.125, role="Mat_Metal", bevel=0.005)
    mb.build_and_export(p("SM_EQP_AnahtarKarti"))


def make_security_camera():
    """SM_EQP_GuvenlikKamerasi: 0.22m x 0.28m x 0.56m wall-mounted CCTV (Z=0 mount)."""
    mb = MeshBuilder("SM_EQP_GuvenlikKamerasi")
    # Wall base plate
    mb.box_ab(-0.09, -0.09, 0.0, 0.09, 0.09, 0.035, role="Mat_Koyu", bevel=0.008)
    # Support arm & pivot ball
    mb.cylinder(0.0, 0.0, 0.14, 0.028, 0.22, axis="Z", segs=10, role="Mat_Metal")
    mb.sphere(0.0, 0.0, 0.25, 0.048, 0.048, 0.048, segs=10, rings=6, role="Mat_Koyu")
    # Angled downward camera body
    mb.box(0.0, -0.03, 0.36, 0.16, 0.14, 0.30, role="Mat_Duvar", rot_euler_deg=(18.0, 0, 0), bevel=0.015)
    # Top sunshield hood
    mb.box(0.0, 0.035, 0.40, 0.18, 0.03, 0.34, role="Mat_Koyu", rot_euler_deg=(18.0, 0, 0), bevel=0.006)
    # Front lens barrel + red recording LED
    mb.cylinder(0.0, -0.075, 0.50, 0.045, 0.07, axis="Z", segs=14, role="Mat_Koyu")
    mb.cylinder(0.0, -0.075, 0.535, 0.032, 0.015, axis="Z", segs=14, role="Mat_Karakter")
    mb.sphere(0.055, -0.025, 0.50, 0.016, 0.016, 0.016, segs=8, rings=6, role="Mat_Tehlike")
    mb.build_and_export(p("SM_EQP_GuvenlikKamerasi"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_desk()
    make_chair()
    make_computer()
    make_filing_cabinet()
    make_server_rack()
    make_control_terminal()
    make_wall_switch()
    make_energy_cell()
    make_energy_socket()
    make_ceiling_lamp()
    make_wall_alarm()
    make_street_lamp()
    make_medkit()
    make_ammo_box()
    make_keycard()
    make_security_camera()
    print("PACK 3 COMPLETE: 16 office, interactive, lighting & pickup FBX models exported.")


if __name__ == "__main__":
    main()
