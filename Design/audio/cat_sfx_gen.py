#!/usr/bin/env python3
"""Generate the cat hiss sound effect for Cakewalk:
- Assets/Audio/SFX/cat-hiss.wav (bright sibilant feline hiss with subtle grit, zero clicks)

Uses pure Python + NumPy (no SciPy dependency). Mono 44100 Hz 16-bit PCM,
peak-normalized to -1.5 dBFS with exact-zero tail padding.
"""

from pathlib import Path
import wave
import numpy as np

SAMPLE_RATE = 44100
TARGET_PEAK_DBFS = -1.5
RNG_SEED = 20261226


def interp_curve(t: np.ndarray, keyframes: list[tuple[float, float]]) -> np.ndarray:
    """Cosine-eased piecewise interpolation across (time_sec, value) keyframes."""
    out = np.empty_like(t, dtype=np.float64)
    times = [k[0] for k in keyframes]
    vals = [k[1] for k in keyframes]

    out[t <= times[0]] = vals[0]
    out[t >= times[-1]] = vals[-1]

    for i in range(len(keyframes) - 1):
        t0, v0 = times[i], vals[i]
        t1, v1 = times[i + 1], vals[i + 1]
        if t1 <= t0:
            continue
        mask = (t >= t0) & (t <= t1)
        u = (t[mask] - t0) / (t1 - t0)
        ease = 0.5 - 0.5 * np.cos(np.pi * u)
        out[mask] = v0 + (v1 - v0) * ease
    return out


def tv_biquad(
    x: np.ndarray,
    fc: np.ndarray | float,
    q: np.ndarray | float,
    mode: str,
    sr: int = SAMPLE_RATE,
    gain_db: np.ndarray | float = 0.0,
) -> np.ndarray:
    """Sample-accurate Direct Form II Transposed time-varying biquad filter.

    mode: "bp" (constant-0dB-peak bandpass), "hp" (high-pass),
          "lp" (low-pass), "peak" (RBJ peaking EQ with gain_db).
    """
    n = len(x)
    fc_arr = np.broadcast_to(np.asarray(fc, dtype=np.float64), (n,))
    q_arr = np.broadcast_to(np.asarray(q, dtype=np.float64), (n,))

    fc_arr = np.clip(fc_arr, 20.0, 0.45 * sr)
    q_arr = np.maximum(q_arr, 0.3)

    w0 = 2.0 * np.pi * fc_arr / sr
    cos_w0 = np.cos(w0)
    sin_w0 = np.sin(w0)
    alpha = sin_w0 / (2.0 * q_arr)

    if mode == "bp":
        b0 = alpha
        b1 = np.zeros_like(w0)
        b2 = -alpha
        a0 = 1.0 + alpha
        a1 = -2.0 * cos_w0
        a2 = 1.0 - alpha
    elif mode == "hp":
        b0 = (1.0 + cos_w0) * 0.5
        b1 = -(1.0 + cos_w0)
        b2 = (1.0 + cos_w0) * 0.5
        a0 = 1.0 + alpha
        a1 = -2.0 * cos_w0
        a2 = 1.0 - alpha
    elif mode == "lp":
        b0 = (1.0 - cos_w0) * 0.5
        b1 = 1.0 - cos_w0
        b2 = (1.0 - cos_w0) * 0.5
        a0 = 1.0 + alpha
        a1 = -2.0 * cos_w0
        a2 = 1.0 - alpha
    elif mode == "peak":
        gdb = np.broadcast_to(np.asarray(gain_db, dtype=np.float64), (n,))
        amp = 10.0 ** (gdb / 40.0)
        b0 = 1.0 + alpha * amp
        b1 = -2.0 * cos_w0
        b2 = 1.0 - alpha * amp
        a0 = 1.0 + alpha / amp
        a1 = -2.0 * cos_w0
        a2 = 1.0 - alpha / amp
    else:
        raise ValueError(f"Unsupported biquad mode: {mode}")

    b0n = (b0 / a0).tolist()
    b1n = (b1 / a0).tolist()
    b2n = (b2 / a0).tolist()
    a1n = (a1 / a0).tolist()
    a2n = (a2 / a0).tolist()
    x_list = x.tolist()

    y_list = [0.0] * n
    z1 = 0.0
    z2 = 0.0
    for i in range(n):
        xi = x_list[i]
        yi = b0n[i] * xi + z1
        z1 = b1n[i] * xi - a1n[i] * yi + z2
        z2 = b2n[i] * xi - a2n[i] * yi
        y_list[i] = yi

    return np.asarray(y_list, dtype=np.float64)


def bandlimited_aperiodic_noise(
    n: int,
    low_hz: float,
    high_hz: float,
    rng: np.random.Generator,
    sr: int = SAMPLE_RATE,
) -> np.ndarray:
    """Smooth aperiodic noise constrained to [low_hz, high_hz], normalized to [-1, 1]."""
    raw = rng.standard_normal(n)
    x = tv_biquad(raw, high_hz, 0.707, "lp", sr)
    if low_hz > 1.0:
        x = tv_biquad(x, low_hz, 0.707, "hp", sr)
    peak = max(float(np.max(np.abs(x))), 1e-8)
    return x / peak


def finalize_audio(audio: np.ndarray, active_samples: int, hp_hz: float, sr: int = SAMPLE_RATE) -> np.ndarray:
    """Remove DC/sub-bass rumble, peak-normalize to -1.5 dBFS, and enforce exact-zero tail."""
    active = audio[:active_samples].copy()
    active = tv_biquad(active, hp_hz, 0.707, "hp", sr)
    active -= np.mean(active)

    fade_in = min(int(round(0.003 * sr)), active_samples)
    fade_out = min(int(round(0.010 * sr)), active_samples)
    active[:fade_in] *= np.linspace(0.0, 1.0, fade_in, endpoint=True)
    active[-fade_out:] *= np.linspace(1.0, 0.0, fade_out, endpoint=True)

    target_peak = 10.0 ** (TARGET_PEAK_DBFS / 20.0)
    peak = max(float(np.max(np.abs(active))), 1e-8)
    active *= target_peak / peak

    out = np.zeros_like(audio, dtype=np.float64)
    out[:active_samples] = active
    return out


def generate_cat_hiss(rng: np.random.Generator) -> np.ndarray:
    """Synthesize a crisp, sibilant, non-clicky feline hiss (~0.60 s total)."""
    total_dur = 0.600
    active_dur = 0.550
    n_total = int(round(total_dur * SAMPLE_RATE))
    n_act = int(round(active_dur * SAMPLE_RATE))
    t = np.arange(n_act, dtype=np.float64) / SAMPLE_RATE

    # 2200 Hz 24 dB/oct high-pass keeps <2 kHz steam rumble completely out
    raw_air = rng.standard_normal(n_act)
    hp_air = tv_biquad(raw_air, 2200.0, 0.707, "hp", SAMPLE_RATE)
    hp_air = tv_biquad(hp_air, 2200.0, 0.707, "hp", SAMPLE_RATE)
    hp_air /= max(float(np.max(np.abs(hp_air))), 1e-8)

    # Smooth continuous organic air-pressure texture (no clicks, no zero-gating)
    air_pressure_mod = 1.0 + 0.22 * bandlimited_aperiodic_noise(n_act, 20.0, 110.0, rng, SAMPLE_RATE)
    cont_air = hp_air * air_pressure_mod

    # 1. Primary Sibilant Hiss Layer ("TSSSS-SHHHH!", 4.6 - 11.5 kHz)
    sib_broad = tv_biquad(cont_air, 4600.0, 0.707, "hp", SAMPLE_RATE)
    sib_broad = tv_biquad(sib_broad, 11500.0, 0.707, "lp", SAMPLE_RATE)

    f_sib_hi = interp_curve(t, [(0.00, 8600.0), (0.14, 6800.0), (0.55, 5400.0)])
    f_sib_mid = interp_curve(t, [(0.00, 5600.0), (0.18, 4400.0), (0.55, 3600.0)])

    res_hi = tv_biquad(cont_air, f_sib_hi, 2.0, "bp", SAMPLE_RATE)
    res_mid = tv_biquad(cont_air, f_sib_mid, 2.4, "bp", SAMPLE_RATE)

    hi_push = interp_curve(t, [(0.00, 1.35), (0.14, 0.85), (0.55, 0.55)])
    sib_body = 1.05 * sib_broad + hi_push * res_hi + 0.90 * res_mid

    # 2. Sharp initial spit onset (0.000 - 0.095 s): fast 10 ms attack with extra 7.2-9.8 kHz push
    spit_raw = tv_biquad(rng.standard_normal(n_act), 2400.0, 0.707, "hp", SAMPLE_RATE)
    spit_sib = tv_biquad(spit_raw, 8400.0, 1.3, "bp", SAMPLE_RATE)
    spit_env = interp_curve(t, [(0.000, 0.0), (0.010, 1.0), (0.045, 0.68), (0.095, 0.0)])
    spit_layer = spit_sib * spit_env

    # 3. Subtle continuous dry palatal scratchiness (2.8-4.8 kHz, smooth 65-180 Hz mod, zero clicks)
    grit_src = tv_biquad(rng.standard_normal(n_act), 3700.0, 1.3, "bp", SAMPLE_RATE)
    grit_mod = 1.0 + 0.35 * bandlimited_aperiodic_noise(n_act, 65.0, 180.0, rng, SAMPLE_RATE)
    grit_layer = np.tanh(1.35 * grit_src * grit_mod)

    # Fierce continuous breath envelope
    hiss_env = interp_curve(
        t,
        [
            (0.000, 0.00),
            (0.012, 1.00),
            (0.110, 0.92),
            (0.300, 0.68),
            (0.460, 0.32),
            (0.550, 0.00),
        ],
    )

    sib_body /= max(float(np.max(np.abs(sib_body))), 1e-8)
    spit_layer /= max(float(np.max(np.abs(spit_layer))), 1e-8)
    grit_layer /= max(float(np.max(np.abs(grit_layer))), 1e-8)

    mixed = (1.00 * sib_body + 0.28 * grit_layer) * hiss_env + 0.45 * spit_layer
    mixed = np.tanh(1.10 * mixed)

    out = np.zeros(n_total, dtype=np.float64)
    out[:n_act] = mixed
    return finalize_audio(out, n_act, hp_hz=2000.0, sr=SAMPLE_RATE)


def write_wav(path: Path, samples: np.ndarray, sr: int = SAMPLE_RATE) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    pcm = np.clip(np.round(samples * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())


def main() -> None:
    repo_root = Path(__file__).resolve().parents[2]
    sfx_dir = repo_root / "Assets" / "Audio" / "SFX"

    rng_hiss = np.random.default_rng(RNG_SEED)
    hiss = generate_cat_hiss(rng_hiss)
    hiss_path = sfx_dir / "cat-hiss.wav"
    write_wav(hiss_path, hiss, SAMPLE_RATE)
    print(f"Wrote {hiss_path} ({len(hiss)} samples, {len(hiss) / SAMPLE_RATE:.3f}s)")


if __name__ == "__main__":
    main()
