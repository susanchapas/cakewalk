#!/usr/bin/env python3
"""Generate the bone collectible sound effect for Cakewalk (Assets/Audio/bone-collect.wav).

High-attack, fast-release, bone-dry (no reverb, no echo) band-limited square wave
playing a bright kawaii rising perfect 5th tuned to ButterhillL1's music
(G major * 1.15 pitch: G5 * 1.15 -> D6 * 1.15).
"""

from pathlib import Path
import wave
import numpy as np

SAMPLE_RATE = 44100
TOTAL_DURATION = 0.160  # 160 ms total (5 ms exact-zero tail padding at end)
MUSIC_PITCH = 1.15

F1 = 783.9909 * MUSIC_PITCH   # G5 * 1.15 = 901.59 Hz
F2 = 1174.6591 * MUSIC_PITCH  # D6 * 1.15 = 1350.86 Hz
MAX_HARMONIC_HZ = 9500.0
TARGET_PEAK_DBFS = -1.5


def bandlimited_square(freq_hz: np.ndarray, base_freq: float, sr: int) -> np.ndarray:
    """Synthesize a band-limited 50% duty square wave with Lanczos sigma smoothing."""
    phase = 2.0 * np.pi * np.cumsum(freq_hz) / sr
    max_k = int(MAX_HARMONIC_HZ // base_freq)
    if max_k % 2 == 0:
        max_k -= 1
    max_k = max(1, max_k)

    out = np.zeros_like(phase)
    for k in range(1, max_k + 1, 2):
        # Lanczos sigma factor reduces Gibbs ringing while keeping crisp square punch
        sigma = np.sinc(k / (max_k + 2))
        out += (np.sin(k * phase) / k) * sigma

    peak = np.max(np.abs(out))
    if peak > 0.0:
        out /= peak
    return out


def generate_bone_collect() -> np.ndarray:
    n_total = int(round(TOTAL_DURATION * SAMPLE_RATE))
    audio = np.zeros(n_total, dtype=np.float64)

    # Note 1: 0.0 ms to 48.0 ms (G5 * 1.15 with 3 ms upward onset pop sweep)
    n1_end = int(round(0.048 * SAMPLE_RATE))
    t1 = np.arange(n1_end, dtype=np.float64) / SAMPLE_RATE
    sweep_samples = int(round(0.003 * SAMPLE_RATE))
    freq1 = np.full(n1_end, F1, dtype=np.float64)
    freq1[:sweep_samples] = np.linspace(0.94 * F1, F1, sweep_samples, endpoint=True)
    wave1 = bandlimited_square(freq1, F1, SAMPLE_RATE)

    env1 = np.empty(n1_end, dtype=np.float64)
    atk1 = int(round(0.001 * SAMPLE_RATE))
    fade1 = int(round(0.0015 * SAMPLE_RATE))
    env1[:atk1] = np.linspace(0.0, 1.0, atk1, endpoint=False)
    env1[atk1:] = np.exp(-(t1[atk1:] - t1[atk1]) / 0.055)
    env1[-fade1:] *= np.linspace(1.0, 0.0, fade1, endpoint=True)
    audio[:n1_end] = wave1 * env1

    # Note 2: 48.0 ms to 155.0 ms (D6 * 1.15, snappy re-attack + fast dry release)
    n2_end = int(round(0.155 * SAMPLE_RATE))
    n2_len = n2_end - n1_end
    t2 = np.arange(n2_len, dtype=np.float64) / SAMPLE_RATE
    freq2 = np.full(n2_len, F2, dtype=np.float64)
    wave2 = bandlimited_square(freq2, F2, SAMPLE_RATE)

    env2 = np.empty(n2_len, dtype=np.float64)
    atk2 = int(round(0.001 * SAMPLE_RATE))
    hold2 = int(round(0.019 * SAMPLE_RATE))  # 1 ms attack + 18 ms gentle decay
    env2[:atk2] = np.linspace(0.0, 1.0, atk2, endpoint=False)
    env2[atk2:hold2] = np.linspace(1.0, 0.85, hold2 - atk2, endpoint=False)
    u = np.linspace(0.0, 1.0, n2_len - hold2, endpoint=True)
    env2[hold2:] = 0.85 * ((1.0 - u) ** 2.2)
    audio[n1_end:n2_end] = wave2 * env2

    # 155.0 ms to 160.0 ms stays exact 0.0 (zero reverb / zero echo)
    target_peak = 10.0 ** (TARGET_PEAK_DBFS / 20.0)
    peak = np.max(np.abs(audio))
    if peak > 0.0:
        audio *= target_peak / peak

    audio[n2_end:] = 0.0
    return audio


def write_wav(path: Path, samples: np.ndarray, sr: int) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    pcm = np.clip(np.round(samples * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())


def main() -> None:
    repo_root = Path(__file__).resolve().parents[2]
    out_path = repo_root / "Assets" / "Audio" / "bone-collect.wav"
    samples = generate_bone_collect()
    write_wav(out_path, samples, SAMPLE_RATE)
    print(f"Wrote {out_path} ({len(samples)} samples, {len(samples) / SAMPLE_RATE:.3f}s)")


if __name__ == "__main__":
    main()
