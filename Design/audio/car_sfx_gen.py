#!/usr/bin/env python3
"""Generate car sound effects for Cakewalk:
- Assets/Audio/SFX/car-honk.wav  (playful dual-tone "BEEP-BEEP!" city-car horn)

Uses pure Python + NumPy (no SciPy dependency). Mono 44100 Hz 16-bit PCM,
peak-normalized to -1.5 dBFS with exact-zero tail padding.
"""

from pathlib import Path
import wave
import numpy as np

SAMPLE_RATE = 44100
TARGET_PEAK_DBFS = -1.5
RNG_SEED = 20261223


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


def finalize_audio(
    audio: np.ndarray,
    active_samples: int,
    hp_hz: float,
    sr: int = SAMPLE_RATE,
    fade_in_sec: float = 0.003,
    fade_out_sec: float = 0.010,
) -> np.ndarray:
    """Remove DC/sub-bass rumble, peak-normalize to -1.5 dBFS, and enforce exact-zero tail."""
    active = audio[:active_samples].copy()
    active = tv_biquad(active, hp_hz, 0.707, "hp", sr)
    active -= np.mean(active)

    fade_in = min(int(round(fade_in_sec * sr)), active_samples)
    fade_out = min(int(round(fade_out_sec * sr)), active_samples)
    if fade_in > 0:
        active[:fade_in] *= np.linspace(0.0, 1.0, fade_in, endpoint=True)
    if fade_out > 0:
        active[-fade_out:] *= np.linspace(1.0, 0.0, fade_out, endpoint=True)

    target_peak = 10.0 ** (TARGET_PEAK_DBFS / 20.0)
    peak = max(float(np.max(np.abs(active))), 1e-8)
    active *= target_peak / peak

    out = np.zeros_like(audio, dtype=np.float64)
    out[:active_samples] = active
    return out


def normalize_peak(x: np.ndarray) -> np.ndarray:
    peak = max(float(np.max(np.abs(x))), 1e-8)
    return x / peak


def _synth_horn_tone(
    freq_hz: np.ndarray,
    base_freq: float,
    phase_offset: float,
    sr: int = SAMPLE_RATE,
) -> np.ndarray:
    """Additive band-limited brass/reed harmonic stack for a car horn diaphragm."""
    max_harmonic_hz = 7500.0
    max_k = min(14, int(max_harmonic_hz // base_freq))
    phase = 2.0 * np.pi * np.cumsum(freq_hz) / sr + phase_offset

    # Emphasize fundamental and 2nd-6th harmonics like a metal horn diaphragm
    out = np.zeros_like(phase)
    for k in range(1, max_k + 1):
        base_amp = 1.0 / (k ** 0.85)
        if 2 <= k <= 6:
            emphasis = 1.25 if k in (2, 3, 4) else 1.12
        else:
            emphasis = 0.82
        # Lanczos-style gentle upper harmonic softening
        taper = np.sinc(k / (max_k + 3.0))
        harmonic_phase_shift = 0.18 * (k - 1)
        out += base_amp * emphasis * taper * np.sin(k * phase + harmonic_phase_shift)
    return normalize_peak(out)


def _synth_honk_blast(
    duration: float,
    attack: float,
    release: float,
    vibrato_depth: float,
    rng: np.random.Generator,
) -> np.ndarray:
    """Synthesize a single dual-tone car horn blast."""
    n = int(round(duration * SAMPLE_RATE))
    t = np.arange(n, dtype=np.float64) / SAMPLE_RATE

    # Amplitude envelope: crisp attack, firm body, smooth release
    env = interp_curve(
        t,
        [
            (0.0, 0.0),
            (attack, 1.0),
            (attack + 0.020, 0.96),
            (max(attack + 0.021, duration - release), 0.93),
            (duration, 0.0),
        ],
    )

    # Pitch contour: slight diaphragm spin-up scoop + subtle power-cut droop
    pitch_curve = interp_curve(
        t,
        [
            (0.0, 0.965),
            (0.018, 1.000),
            (max(0.019, duration - 0.025), 1.000),
            (duration, 0.985),
        ],
    )

    if vibrato_depth > 0.0:
        vib_env = interp_curve(t, [(0.0, 0.0), (0.045, 1.0), (duration - 0.030, 0.8), (duration, 0.0)])
        pitch_curve = pitch_curve * (1.0 + vibrato_depth * vib_env * np.sin(2.0 * np.pi * 5.8 * t))

    # Classic automotive major-third dual tone with lively detune
    f_a = 402.0 * pitch_curve
    f_b = 506.0 * pitch_curve

    horn_a = _synth_horn_tone(f_a, 402.0, phase_offset=0.15)
    horn_b = _synth_horn_tone(f_b, 506.0, phase_offset=0.92)
    dual = 0.52 * horn_a + 0.48 * horn_b

    # Asymmetric diaphragm saturation for natural air-coupled intermodulation
    sat_bias = 0.08
    saturated = np.tanh(1.55 * (dual * env + sat_bias)) - np.tanh(1.55 * sat_bias)
    saturated *= np.clip(env * 2.5, 0.0, 1.0)  # keep tails clean when gated

    # Tiny diaphragm attack buzz (18 ms bandpassed noise burst)
    buzz_len = min(n, int(round(0.018 * SAMPLE_RATE)))
    buzz = np.zeros(n, dtype=np.float64)
    if buzz_len > 4:
        raw_buzz = rng.standard_normal(buzz_len)
        filt_buzz = tv_biquad(raw_buzz, 1800.0, 1.5, "bp", SAMPLE_RATE)
        filt_buzz = normalize_peak(filt_buzz)
        tb = np.arange(buzz_len, dtype=np.float64) / SAMPLE_RATE
        buzz_env = interp_curve(tb, [(0.0, 0.0), (0.002, 1.0), (0.018, 0.0)])
        buzz[:buzz_len] = filt_buzz * buzz_env

    blast = saturated + 0.075 * buzz
    # Clean per-blast edge fade
    fi = min(int(round(0.002 * SAMPLE_RATE)), n)
    fo = min(int(round(0.004 * SAMPLE_RATE)), n)
    blast[:fi] *= np.linspace(0.0, 1.0, fi, endpoint=True)
    blast[-fo:] *= np.linspace(1.0, 0.0, fo, endpoint=True)
    return blast


def generate_car_honk(rng: np.random.Generator) -> np.ndarray:
    """Synthesize a playful dual-tone double car honk ('BEEP-BEEP!'), 0.500 s total."""
    total_dur = 0.500
    active_dur = 0.455
    n_total = int(round(total_dur * SAMPLE_RATE))
    n_act = int(round(active_dur * SAMPLE_RATE))

    raw = np.zeros(n_act, dtype=np.float64)

    # Honk 1: 0.000 s to 0.135 s (crisp short alert tap)
    honk1 = _synth_honk_blast(duration=0.135, attack=0.012, release=0.022, vibrato_depth=0.0, rng=rng)
    raw[: len(honk1)] += 0.94 * honk1

    # Gap: 0.135 s to 0.195 s (60 ms clean separation)
    # Honk 2: 0.195 s to 0.455 s (insistent 260 ms honk)
    h2_start = int(round(0.195 * SAMPLE_RATE))
    honk2 = _synth_honk_blast(duration=0.260, attack=0.012, release=0.035, vibrato_depth=0.0022, rng=rng)
    h2_end = min(n_act, h2_start + len(honk2))
    raw[h2_start:h2_end] += 1.00 * honk2[: h2_end - h2_start]

    # Horn-flare acoustic formant shaping
    shaped = tv_biquad(raw, 260.0, 0.707, "hp", SAMPLE_RATE)
    shaped = tv_biquad(shaped, 1250.0, 1.6, "peak", SAMPLE_RATE, gain_db=5.0)
    shaped = tv_biquad(shaped, 2450.0, 1.8, "peak", SAMPLE_RATE, gain_db=4.0)
    shaped = tv_biquad(shaped, 5200.0, 0.75, "lp", SAMPLE_RATE)
    # Gentle cohesive soft-clipping after EQ to control crest factor and give punch
    shaped = np.tanh(1.95 * normalize_peak(shaped))

    out = np.zeros(n_total, dtype=np.float64)
    out[:n_act] = shaped
    return finalize_audio(out, n_act, hp_hz=120.0, sr=SAMPLE_RATE, fade_in_sec=0.002, fade_out_sec=0.010)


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

    rng = np.random.default_rng(RNG_SEED)

    honk = generate_car_honk(rng)
    honk_path = sfx_dir / "car-honk.wav"
    write_wav(honk_path, honk, SAMPLE_RATE)
    print(f"Wrote {honk_path} ({len(honk)} samples, {len(honk) / SAMPLE_RATE:.3f}s)")


if __name__ == "__main__":
    main()
