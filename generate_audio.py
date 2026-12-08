import math
import struct
import wave
from pathlib import Path

OUT = Path(__file__).parent
SR = 22050

# Original, quiet Nordic ambient loop: warm bowed-string-like pads, low choir-like
# harmonics, and very restrained frame-drum pulses. No samples or borrowed melody.
def make_ambience():
    duration = 32.0
    total = int(SR * duration)
    chords = [
        [73, 110, 147, 185, 220],
        [65, 98, 131, 165, 196],
        [87, 131, 175, 208, 262],
        [55, 82, 110, 139, 165],
    ]
    phase_offsets = [0.17, 1.11, 2.04, 0.73, 2.91]
    samples = []
    for i in range(total):
        t = i / SR
        bar = int(t // 8.0) % 4
        within = t % 8.0
        next_bar = (bar + 1) % 4
        cross = max(0.0, min(1.0, (within - 7.15) / 0.85))
        cross = cross * cross * (3.0 - 2.0 * cross)
        value = 0.0
        for ci, weight in ((bar, 1.0 - cross), (next_bar, cross)):
            if weight <= 0:
                continue
            chord = chords[ci]
            for j, freq in enumerate(chord):
                trem = 1.0 + 0.012 * math.sin(2 * math.pi * (0.13 + j * 0.017) * t)
                fundamental = math.sin(2 * math.pi * freq * t + phase_offsets[j])
                octave = math.sin(2 * math.pi * freq * 2.003 * t + phase_offsets[j] * 0.6)
                fifth = math.sin(2 * math.pi * freq * 3.01 * t + phase_offsets[j] * 1.3)
                gain = [0.040, 0.027, 0.022, 0.013, 0.008][j]
                value += weight * trem * gain * (fundamental + 0.22 * octave + 0.08 * fifth)
        # A soft pulse on each bar, kept well below the sustained texture.
        pulse = t % 8.0
        if pulse < 1.0:
            env = math.exp(-pulse * 5.3)
            value += 0.075 * env * math.sin(2 * math.pi * (49 - 8 * pulse) * t)
            value += 0.018 * env * math.sin(2 * math.pi * 96 * t)
        # Sparse high, bell-like glints every four seconds.
        bell_pos = t % 4.0
        if bell_pos < 2.0:
            env = math.exp(-bell_pos * 2.6)
            value += 0.012 * env * (math.sin(2 * math.pi * 587 * t) + 0.35 * math.sin(2 * math.pi * 881 * t))
# Short seam smoothing for the looping ambient track.
        seam = min(t / 0.18, (duration - t) / 0.18, 1.0)
        value *= max(0.0, seam)
        value = max(-0.8, min(0.8, value))
        samples.append(int(value * 32767))
    write_wav(OUT / 'runas_ambience.wav', samples)

def write_wav(path, samples):
    with wave.open(str(path), 'wb') as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(b''.join(struct.pack('<h', s) for s in samples))

make_ambience()
print('Generated the original ambience track.')
