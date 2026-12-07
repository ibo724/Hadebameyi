"""
Generates 16 crisp, Mono 44.1kHz 16-bit PCM WAV sound effects (SFX_AP_*.wav)
under Assets/_JamKit/AssetPack/Audio/ for all interactive AssetPack prefabs
(Door, Switch, Socket, ExplosiveProp, Pickups, AlarmLight, LightFlicker, Carryable, UI).

Pure Python standard library (math + struct + random + wave) - deterministic seed,
zero DC offset, peak normalized to -1.5 dBFS, click-free fade edges (and seamless
phase-locked loop for SFX_AP_Alarm_Siren).
"""

import math
import os
import random
import struct
import wave

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
OUT_DIR = os.path.abspath(
    os.path.join(SCRIPT_DIR, "..", "..", "Assets", "_JamKit", "AssetPack", "Audio")
)
SR = 44100


def save_wav(name, samples, peak_db=-1.5, loop_seamless=False):
    n = len(samples)
    if n == 0:
        return
    # Remove DC offset
    mean = sum(samples) / n
    samples = [s - mean for s in samples]
    # Short anti-click fade unless strictly loop-seamless
    if not loop_seamless:
        fade_in = min(int(0.003 * SR), n // 8)
        fade_out = min(int(0.012 * SR), n // 4)
        for i in range(fade_in):
            samples[i] *= i / float(max(1, fade_in))
        for i in range(fade_out):
            samples[n - 1 - i] *= i / float(max(1, fade_out))
    # Peak normalize
    peak = max(abs(s) for s in samples)
    target = 10.0 ** (peak_db / 20.0)
    scale = (target / peak) if peak > 1e-6 else 0.0
    pcm = bytearray(n * 2)
    for i, s in enumerate(samples):
        v = max(-32767, min(32767, int(round(s * scale * 32767.0))))
        struct.pack_into("<h", pcm, i * 2, v)
    os.makedirs(OUT_DIR, exist_ok=True)
    path = os.path.join(OUT_DIR, f"{name}.wav")
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(bytes(pcm))
    print(f"SFX: {path} ({n / SR:.2f}s, {len(pcm) + 44} bytes)")


def lowpass(samples, cutoff_hz):
    rc = 1.0 / (2.0 * math.pi * max(20.0, cutoff_hz))
    dt = 1.0 / SR
    a = dt / (rc + dt)
    out = [0.0] * len(samples)
    y = 0.0
    for i, x in enumerate(samples):
        y += a * (x - y)
        out[i] = y
    return out


def gen_door_open():
    # Hydraulic hiss + latch click + rising mechanical servo slide (0.58s)
    rng = random.Random(101)
    n = int(0.58 * SR)
    noise = [rng.uniform(-1, 1) for _ in range(n)]
    hiss = lowpass(noise, 1800.0)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        freq = 110.0 + 180.0 * (t / 0.58)
        phase += 2.0 * math.pi * freq / SR
        latch = math.sin(2 * math.pi * 620 * t) * math.exp(-t * 55.0) * 0.8
        servo = (math.sin(phase) * 0.5 + math.sin(phase * 2.0) * 0.25) * math.sin(math.pi * t / 0.58) * 0.45
        air = hiss[i] * math.exp(-t * 4.5) * 0.7
        out.append(latch + servo + air)
    save_wav("SFX_AP_Kapi_Acil", out)


def gen_door_close():
    # Descending mechanical slide + heavy resonant metallic clunk at 0.36s (0.52s)
    rng = random.Random(102)
    n = int(0.52 * SR)
    noise = lowpass([rng.uniform(-1, 1) for _ in range(n)], 900.0)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        freq = max(70.0, 240.0 - 260.0 * t)
        phase += 2.0 * math.pi * freq / SR
        slide = math.sin(phase) * (1.0 if t < 0.36 else math.exp(-(t - 0.36) * 28.0)) * 0.32
        thud = 0.0
        if t >= 0.34:
            dt = t - 0.34
            thud = (
                math.sin(2 * math.pi * 88 * dt) * math.exp(-dt * 24.0) * 1.1
                + math.sin(2 * math.pi * 340 * dt) * math.exp(-dt * 45.0) * 0.55
                + noise[i] * math.exp(-dt * 30.0) * 0.9
            )
        out.append(slide + thud)
    save_wav("SFX_AP_Kapi_Kapan", out)


def gen_door_locked():
    # Crisp double locked-latch clack + subtle low deny tone (0.34s)
    n = int(0.34 * SR)
    out = []
    for i in range(n):
        t = i / SR
        s = 0.0
        for onset, f0 in ((0.0, 175.0), (0.14, 145.0)):
            if t >= onset:
                dt = t - onset
                env = math.exp(-dt * 32.0)
                s += (math.sin(2 * math.pi * f0 * dt) + 0.5 * math.sin(2 * math.pi * f0 * 2.5 * dt)) * env
        out.append(s)
    save_wav("SFX_AP_Kapi_Kilitli", out)


def gen_switch_clunk():
    # Chunky industrial breaker lever snap + electrical relay click (0.24s)
    rng = random.Random(104)
    n = int(0.24 * SR)
    noise = lowpass([rng.uniform(-1, 1) for _ in range(n)], 2600.0)
    out = []
    for i in range(n):
        t = i / SR
        snap = noise[i] * math.exp(-t * 50.0) * 0.8 + math.sin(2 * math.pi * 420 * t) * math.exp(-t * 40.0) * 0.6
        if t >= 0.055:
            dt = t - 0.055
            snap += math.sin(2 * math.pi * 160 * dt) * math.exp(-dt * 28.0) * 0.9 + math.sin(2 * math.pi * 920 * dt) * math.exp(-dt * 65.0) * 0.45
        out.append(snap)
    save_wav("SFX_AP_Salter_Tik", out)


def gen_terminal_beep():
    # Dual clean sci-fi confirmation tones (0.28s)
    n = int(0.28 * SR)
    out = []
    for i in range(n):
        t = i / SR
        s = 0.0
        if t < 0.10:
            s = math.sin(2 * math.pi * 660.0 * t) * math.exp(-t * 14.0)
        if t >= 0.09:
            dt = t - 0.09
            s += math.sin(2 * math.pi * 990.0 * dt) * math.exp(-dt * 12.0) * 0.9
        out.append(s)
    save_wav("SFX_AP_Terminal_Bip", out)


def gen_socket_insert():
    # Mechanical lock click + warm rising power-on chord (0.55s)
    n = int(0.55 * SR)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        clack = math.sin(2 * math.pi * 240 * t) * math.exp(-t * 48.0) * 0.7
        f = 180.0 + 360.0 * min(1.0, t / 0.35)
        phase += 2 * math.pi * f / SR
        hum = (math.sin(phase) * 0.55 + math.sin(phase * 1.5) * 0.3) * math.exp(-max(0.0, t - 0.18) * 6.0) * min(1.0, t / 0.05)
        out.append(clack + hum)
    save_wav("SFX_AP_Pil_Yerles", out)


def gen_socket_remove():
    # Descending power-down discharge (0.36s)
    n = int(0.36 * SR)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        f = max(90.0, 520.0 * math.exp(-t * 4.5))
        phase += 2 * math.pi * f / SR
        out.append((math.sin(phase) * 0.65 + math.sin(phase * 2.0) * 0.2) * math.exp(-t * 5.0))
    save_wav("SFX_AP_Pil_Cikar", out)


def gen_pickup_health():
    # Crisp 3-note uplifting medkit chime C5 -> E5 -> G5 (0.42s)
    n = int(0.42 * SR)
    notes = [(0.00, 523.25), (0.08, 659.25), (0.16, 783.99)]
    out = []
    for i in range(n):
        t = i / SR
        s = 0.0
        for onset, freq in notes:
            if t >= onset:
                dt = t - onset
                env = math.exp(-dt * 12.0) * min(1.0, dt / 0.006)
                s += (math.sin(2 * math.pi * freq * dt) + 0.25 * math.sin(2 * math.pi * freq * 2 * dt)) * env
        out.append(s)
    save_wav("SFX_AP_Topla_Can", out)


def gen_pickup_ammo():
    # Crisp mechanical bolt rack + metallic magazine lock (0.30s)
    rng = random.Random(109)
    n = int(0.30 * SR)
    noise = lowpass([rng.uniform(-1, 1) for _ in range(n)], 3600.0)
    out = []
    for i in range(n):
        t = i / SR
        s = 0.0
        for onset, f0, amp in ((0.00, 1200.0, 0.7), (0.07, 1750.0, 0.8), (0.15, 820.0, 0.9)):
            if t >= onset:
                dt = t - onset
                s += (noise[i] * 0.55 + math.sin(2 * math.pi * f0 * dt) * 0.45) * math.exp(-dt * 55.0) * amp
        out.append(s)
    save_wav("SFX_AP_Topla_Cephane", out)


def gen_pickup_key():
    # Bright metallic keycard chime (0.38s)
    n = int(0.38 * SR)
    out = []
    for i in range(n):
        t = i / SR
        s = (
            math.sin(2 * math.pi * 1046.5 * t) * math.exp(-t * 14.0) * 0.65
            + math.sin(2 * math.pi * 1567.98 * max(0.0, t - 0.06)) * (1.0 if t >= 0.06 else 0.0) * math.exp(-max(0.0, t - 0.06) * 10.0) * 0.75
        )
        out.append(s)
    save_wav("SFX_AP_Topla_Anahtar", out)


def gen_barrel_explosion():
    # Punchy sub-bass boom + metallic barrel crack + filtered debris tail (1.35s)
    rng = random.Random(111)
    n = int(1.35 * SR)
    raw_noise = [rng.uniform(-1, 1) for _ in range(n)]
    boom_noise = lowpass(raw_noise, 420.0)
    crackle = lowpass(raw_noise, 2600.0)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        sub_f = 95.0 * math.exp(-t * 5.2) + 28.0
        phase += 2 * math.pi * sub_f / SR
        sub = math.sin(phase) * math.exp(-t * 3.8) * 1.15
        punch = crackle[i] * math.exp(-t * 14.0) * 1.0
        rumble = boom_noise[i] * math.exp(-t * 2.6) * 1.2
        s = math.tanh((sub + punch + rumble) * 1.35)
        out.append(s)
    save_wav("SFX_AP_Patlama_Varil", out)


def gen_alarm_siren():
    # Strictly phase-locked 1.60s loopable industrial warning siren
    dur = 1.60
    n = int(dur * SR)
    out = []
    phase = 0.0
    # Exact integer number of cycles for seamless zero-click looping
    for i in range(n):
        u = i / float(n)  # [0, 1)
        # Smooth rise-fall sweep using cosine so f(0)==f(1)
        f = 540.0 + 210.0 * (0.5 - 0.5 * math.cos(2.0 * math.pi * u))
        phase += 2.0 * math.pi * f / SR
        amp = 0.55 + 0.45 * (0.5 - 0.5 * math.cos(2.0 * math.pi * u))
        s = (math.sin(phase) * 0.70 + math.sin(phase * 2.0) * 0.22 + math.sin(phase * 3.0) * 0.08) * amp
        out.append(s)
    # Cross-fade last 128 samples with start for mathematical loop perfection
    xf = 128
    for i in range(xf):
        t = i / float(xf)
        out[n - xf + i] = out[n - xf + i] * (1.0 - t) + out[i] * t
    save_wav("SFX_AP_Alarm_Siren", out, peak_db=-3.0, loop_seamless=True)


def gen_fluorescent_buzz():
    # Short faulty electrical ballast zap/flicker for LightFlicker.cutSound (0.18s)
    rng = random.Random(113)
    n = int(0.18 * SR)
    noise = lowpass([rng.uniform(-1, 1) for _ in range(n)], 4200.0)
    out = []
    for i in range(n):
        t = i / SR
        hum = (math.sin(2 * math.pi * 100 * t) + 0.7 * math.sin(2 * math.pi * 200 * t) + 0.4 * math.sin(2 * math.pi * 300 * t))
        env = math.exp(-t * 16.0)
        out.append((hum * 0.45 + noise[i] * 0.55) * env)
    save_wav("SFX_AP_Floresan_Cizirti", out, peak_db=-4.0)


def gen_crate_impact():
    # Hollow wooden crate impact thud for Carryable.impactSound (0.24s)
    rng = random.Random(114)
    n = int(0.24 * SR)
    noise = lowpass([rng.uniform(-1, 1) for _ in range(n)], 1100.0)
    out = []
    for i in range(n):
        t = i / SR
        body = math.sin(2 * math.pi * 128 * t) * math.exp(-t * 22.0) * 0.9
        wood = math.sin(2 * math.pi * 315 * t) * math.exp(-t * 36.0) * 0.45
        knock = noise[i] * math.exp(-t * 35.0) * 0.75
        out.append(body + wood + knock)
    save_wav("SFX_AP_Kasa_Carpa", out)


def gen_ui_click():
    # Ultra-crisp short UI tactile tick (0.06s)
    n = int(0.06 * SR)
    out = []
    for i in range(n):
        t = i / SR
        out.append((math.sin(2 * math.pi * 1250 * t) * 0.65 + math.sin(2 * math.pi * 2500 * t) * 0.35) * math.exp(-t * 85.0))
    save_wav("SFX_AP_UI_Tikla", out, peak_db=-3.0)


def gen_ui_error():
    # Short soft UI deny tone (0.18s)
    n = int(0.18 * SR)
    out = []
    for i in range(n):
        t = i / SR
        f = 220.0 - 55.0 * (t / 0.18)
        out.append((math.sin(2 * math.pi * f * t) + 0.35 * math.sin(2 * math.pi * f * 1.5 * t)) * math.exp(-t * 14.0))
    save_wav("SFX_AP_UI_Hata", out, peak_db=-3.0)


def main():
    gen_door_open()
    gen_door_close()
    gen_door_locked()
    gen_switch_clunk()
    gen_terminal_beep()
    gen_socket_insert()
    gen_socket_remove()
    gen_pickup_health()
    gen_pickup_ammo()
    gen_pickup_key()
    gen_barrel_explosion()
    gen_alarm_siren()
    gen_fluorescent_buzz()
    gen_crate_impact()
    gen_ui_click()
    gen_ui_error()
    print("SFX PACK COMPLETE: 16 Mono 44.1kHz 16-bit WAV clips generated.")


if __name__ == "__main__":
    main()
