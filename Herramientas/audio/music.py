"""Composición de la música del juego. Uso: python3 -I music.py <salida_dir>"""
import sys, os
import numpy as np
from scipy.io import wavfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from synth import *

OUT = sys.argv[1] if len(sys.argv) > 1 else "out"
os.makedirs(OUT, exist_ok=True)

CHORDS = {
    'Am': ['A3', 'C4', 'E4'], 'G': ['G3', 'B3', 'D4'], 'C': ['C4', 'E4', 'G4'], 'Em': ['E3', 'G3', 'B3'],
    'D': ['D4', 'F#4', 'A4'], 'F': ['F3', 'A3', 'C4'], 'Dm': ['D3', 'F3', 'A3'], 'Bb': ['Bb2', 'D3', 'F3'],
    'Gm': ['G3', 'Bb3', 'D4'], 'A': ['A3', 'C#4', 'E4'], 'Bm': ['B3', 'D4', 'F#4'],
}
ROOT = {'Am': 'A2', 'G': 'G2', 'C': 'C3', 'Em': 'E2', 'D': 'D3', 'F': 'F2', 'Dm': 'D2', 'Bb': 'Bb2', 'Gm': 'G2', 'A': 'A2', 'Bm': 'B2'}


def up(note, k=1):
    return note[:-1] + str(int(note[-1]) + k)


def melody(buf, notes, start_beat, spb, inst='quena', gain=1.0, pan=0.0, octave=0):
    b = start_beat
    for n, d in notes:
        if n is not None:
            nn = up(n, octave) if octave else n
            if inst == 'quena':
                sig = quena(nn, d * spb * 0.97, vel=1.0)
            else:
                sig = charango(nn, max(0.6, d * spb + 0.4))
            place(buf, sig, b * spb * SR, gain, pan)
        b += d
    return b


def arpeggio(buf, chord, start_beat, beats, spb, pattern=(0, 1, 2, 1), step=0.5, gain=0.5, pan=-0.35, octave=1):
    notes = [up(n, octave) for n in CHORDS[chord]]
    k = 0
    b = start_beat
    while b < start_beat + beats - 1e-6:
        idx = pattern[k % len(pattern)]
        place(buf, charango(notes[idx], 1.4, vel=0.9 + 0.2 * rng.random()), (b + rng.normal(0, 0.006)) * spb * SR, gain, pan)
        b += step
        k += 1


def strum(buf, chord, beat, spb, gain=0.5, down=True, pan=-0.3, octave=1):
    notes = [up(n, octave) for n in CHORDS[chord]] + [up(CHORDS[chord][0], octave + 1)]
    if not down:
        notes = notes[::-1]
    for i, n in enumerate(notes):
        place(buf, charango(n, 1.2, 0.8 + 0.1 * i), beat * spb * SR + i * 0.012 * SR, gain, pan)


def save(name, stereo, loop=True):
    path = os.path.join(OUT, name + ".wav")
    wavfile.write(path, SR, (stereo.T * 32767).astype(np.int16))
    print("ok", name, round(stereo.shape[1] / SR, 1), "s")


# =================================================================== MENÚ
def menu():
    bpm = 80; spb = 60 / bpm; bars = 16; beats = bars * 4
    L = int(beats * spb * SR)
    buf = np.zeros((2, L + 8 * SR))
    prog = ['Am', 'Am', 'G', 'G', 'C', 'C', 'Em', 'Em', 'Am', 'Am', 'G', 'G', 'C', 'G', 'Am', 'Am']
    for i, ch in enumerate(prog):
        b = i * 4
        place(buf, pad(CHORDS[ch], 4 * spb, 0.3), b * spb * SR, 0.55, 0)
        place(buf, bajo(ROOT[ch], 3.8 * spb), b * spb * SR, 0.7, 0)
        arpeggio(buf, ch, b, 4, spb, pattern=(0, 1, 2, 1, 2, 1, 0, 1), gain=0.42)
        if i >= 8:
            place(buf, bombo(0.9), b * spb * SR, 0.55, 0.05)
            place(buf, bombo(0.6), (b + 2.5) * spb * SR, 0.45, 0.05)
            place(buf, golpe_aro(0.8), (b + 1) * spb * SR, 0.4, 0.2)
            place(buf, golpe_aro(0.8), (b + 3) * spb * SR, 0.4, 0.2)
    mel = [('E5', 1.5), ('D5', .5), ('C5', 1), ('A4', 1), ('C5', 1), ('D5', 1), ('E5', 2),
           ('G5', 1.5), ('E5', .5), ('D5', 2), (None, 1), ('D5', .5), ('E5', .5), ('G5', 1), ('A5', 1),
           ('A5', 1.5), ('G5', .5), ('E5', 1), ('G5', 1), ('E5', 1), ('D5', 1), ('C5', 2),
           ('E5', 1), ('G5', 1), ('E5', 1), ('D5', 1), ('E5', 4),
           ('A5', 1.5), ('G5', .5), ('E5', 1), ('D5', 1), ('C5', 1), ('D5', 1), ('E5', 2),
           ('D5', 1.5), ('C5', .5), ('A4', 1), ('G4', 1), ('A4', 1), ('C5', 1), ('D5', 2),
           ('E5', 1.5), ('G5', .5), ('A5', 1), ('G5', 1), ('E5', 1), ('D5', 1), ('C5', 1), ('D5', 1),
           ('C5', 1.5), ('D5', .5), ('C5', 1), ('A4', 1), ('A4', 4)]
    melody(buf, mel, 0, spb, 'quena', 0.95, 0.15)
    wet = apply_reverb(buf, 0.3, 2.8)
    save("musica_menu", master(loopify(eq_master(wet), L), eq=False, rms_target=0.13))


# =================================================================== ZONA 1 PUNA
def puna():
    bpm = 72; spb = 60 / bpm; bars = 16; beats = bars * 4
    L = int(beats * spb * SR)
    buf = np.zeros((2, L + 8 * SR))
    prog = ['Am', 'Am', 'C', 'C', 'G', 'G', 'Am', 'Am', 'Am', 'Am', 'C', 'C', 'G', 'Em', 'Am', 'Am']
    for i, ch in enumerate(prog):
        b = i * 4
        place(buf, pad(CHORDS[ch], 4 * spb, 0.22), b * spb * SR, 0.6, 0)
        place(buf, bajo(ROOT[ch], 3.8 * spb, 0.8), b * spb * SR, 0.55, 0)
        arpeggio(buf, ch, b, 4, spb, pattern=(0, 2, 1, 2), step=1.0, gain=0.38, pan=-0.45)
        place(buf, bombo(0.5), b * spb * SR, 0.3, 0)
    phrases = {
        2: [(None, 1), ('E5', 1), ('G5', 1.5), ('E5', .5), ('D5', 1), ('C5', 1), ('D5', 2)],
        6: [(None, 1), ('C5', 1), ('D5', 1), ('E5', 1), ('A4', 4)],
        10: [(None, 1), ('A5', 1), ('G5', 1), ('E5', 1), ('G5', 1.5), ('E5', .5), ('D5', 2)],
        14: [(None, 1), ('E5', 1), ('D5', 1), ('C5', 1), ('A4', 4)],
    }
    for bar, ph in phrases.items():
        melody(buf, ph, bar * 4, spb, 'quena', 0.85, 0.25)
    wet = apply_reverb(buf, 0.38, 3.5, 3500)
    save("musica_zona1_puna", master(loopify(eq_master(wet), L), eq=False, rms_target=0.11))


# =================================================================== ZONA 2 LADERAS (huayno)
def laderas():
    bpm = 104; spb = 60 / bpm; bars = 48; beats = bars * 2
    L = int(beats * spb * SR)
    buf = np.zeros((2, L + 8 * SR))
    prog2 = ['Em', 'Em', 'D', 'D', 'G', 'G', 'Em', 'Em', 'C', 'C', 'D', 'D', 'Em', 'D', 'Em', 'Em']
    scale = ['E4', 'G4', 'A4', 'B4', 'D5', 'E5', 'G5', 'A5', 'B5']
    r = np.random.default_rng(11)
    mel_bars = {}
    # motivo de huayno: corchea + dos semicorcheas, corchea + corchea (2/4)
    rhythm = [0.5, 0.25, 0.25, 0.5, 0.5]
    for k in range(16):
        ch = prog2[k]
        tones = [n for n in scale if n[:-1] in [c[:-1] for c in CHORDS[ch]]]
        pos = r.integers(2, 6)
        notes = []
        for j, d in enumerate(rhythm):
            if j in (0, 3):
                target = tones[r.integers(0, len(tones))]
                pos = scale.index(target)
            else:
                pos = int(np.clip(pos + r.choice([-1, 1]), 0, len(scale) - 1))
            notes.append((scale[pos], d))
        mel_bars[k] = notes
    for i in range(bars):
        k = i % 16
        ch = prog2[k]
        b = i * 2
        place(buf, bombo(1.0), b * spb * SR, 0.6, 0)
        place(buf, bombo(0.55), (b + 1.5) * spb * SR, 0.45, 0)
        place(buf, golpe_aro(1.0), (b + 1) * spb * SR, 0.35, 0.25)
        if i % 2 == 1:
            place(buf, chajchas(0.8), (b + 1) * spb * SR, 0.35, 0.5)
        strum(buf, ch, b, spb, 0.33, True)
        strum(buf, ch, b + 0.75, spb, 0.22, False)
        strum(buf, ch, b + 1, spb, 0.3, True)
        strum(buf, ch, b + 1.5, spb, 0.22, False)
        place(buf, bajo(ROOT[ch], 0.9 * spb), b * spb * SR, 0.6, 0)
        place(buf, bajo(up(ROOT[ch]), 0.4 * spb), (b + 1.5) * spb * SR, 0.4, 0)
        if 8 <= i < 40:   # la quena entra tras la introducción
            melody(buf, mel_bars[k], b, spb, 'quena', 0.8, 0.2)
            if i >= 24:   # segunda voz a la tercera inferior aproximada (una octava abajo, más suave)
                melody(buf, mel_bars[k], b, spb, 'quena', 0.35, -0.3, octave=-1)
    wet = apply_reverb(buf, 0.22, 2.2)
    save("musica_zona2_laderas", master(loopify(eq_master(wet), L), eq=False, rms_target=0.13))


# =================================================================== ZONA 3 GLACIAR
def glaciar():
    bpm = 60; spb = 60 / bpm; bars = 16; beats = bars * 4
    L = int(beats * spb * SR)
    buf = np.zeros((2, L + 10 * SR))
    prog = ['Dm', 'Dm', 'Bb', 'Bb', 'Gm', 'Gm', 'A', 'A', 'Dm', 'Dm', 'Bb', 'Bb', 'Gm', 'Gm', 'A', 'A']
    for i, ch in enumerate(prog):
        b = i * 4
        place(buf, pad(CHORDS[ch], 4 * spb, 0.18, 1.0), b * spb * SR, 0.7, 0)
        place(buf, bajo(ROOT[ch], 3.9 * spb, 0.9), b * spb * SR, 0.55, 0)
    t = t_(L + 10 * SR)
    drone = (np.sin(2 * np.pi * hz('D2') * t) + 0.5 * np.sin(2 * np.pi * hz('A2') * t * 1.001)) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.05 * t))
    buf += lp(drone, 300) * 0.06
    r = np.random.default_rng(5)
    pent = ['D5', 'F5', 'G5', 'A5', 'C6', 'D6', 'F6']
    b = 0.5
    while b < beats - 2:
        place(buf, campana(pent[r.integers(0, len(pent))], 4.5, 0.6 + 0.4 * r.random()), b * spb * SR, 0.45, r.uniform(-0.7, 0.7))
        b += r.choice([1.5, 2, 2.5, 3, 4])
    ph1 = [(None, 1), ('A4', 2), ('C5', 1), ('D5', 3), ('F5', 1), ('E5', 2), ('D5', 2), ('A4', 4)]
    ph2 = [(None, 1), ('D5', 1.5), ('F5', .5), ('G5', 2), ('F5', 1), ('D5', 1), ('C5', 2), ('D5', 4)]
    melody(buf, ph1, 16, spb, 'quena', 0.6, -0.3)
    melody(buf, ph2, 48, spb, 'quena', 0.6, 0.3)
    wet = apply_reverb(buf, 0.5, 5.0, 3000)
    save("musica_zona3_glaciar", master(loopify(eq_master(wet), L), eq=False, rms_target=0.10))


# =================================================================== FINALES
def final_bueno():
    bpm = 92; spb = 60 / bpm
    buf = np.zeros((2, int(26 * SR)))
    prog = ['C', 'G', 'Am', 'F', 'C', 'G', 'F', 'C']
    for i, ch in enumerate(prog):
        b = i * 4
        place(buf, pad(CHORDS[ch], 4 * spb, 0.4), b * spb * SR, 0.55, 0)
        place(buf, bajo(ROOT[ch] if ch in ROOT else 'C3', 3.8 * spb), b * spb * SR, 0.6, 0)
        for s in range(4):
            strum(buf, ch, b + s, spb, 0.28 if s % 2 else 0.36, s % 2 == 0)
        place(buf, bombo(0.9), b * spb * SR, 0.5, 0)
        place(buf, bombo(0.6), (b + 2) * spb * SR, 0.4, 0)
    mel = [('E5', 1), ('G5', 1), ('A5', 2), ('G5', 1.5), ('E5', .5), ('D5', 2), ('C5', 1), ('D5', 1), ('E5', 2),
           ('C5', 1), ('A4', 1), ('C5', 2), ('E5', 1), ('G5', 1), ('A5', 1), ('C6', 1), ('A5', 1.5), ('G5', .5), ('E5', 2),
           ('G5', 1), ('E5', 1), ('D5', 1), ('C5', 1), ('C5', 4)]
    melody(buf, mel, 0, spb, 'quena', 1.0, 0.1)
    place(buf, campana('C6', 5, 0.8), 32 * spb * SR, 0.35, 0.3)
    wet = apply_reverb(buf, 0.3, 3.0)
    save("musica_final_bueno", master(fade(wet, 0, 3.0), rms_target=0.13))


def final_triste():
    bpm = 66; spb = 60 / bpm
    buf = np.zeros((2, int(26 * SR)))
    prog = ['Am', 'F', 'Dm', 'Em', 'Am', 'F', 'Em', 'Am']
    for i, ch in enumerate(prog[:6]):
        b = i * 4
        place(buf, pad(CHORDS[ch], 4 * spb, 0.2), b * spb * SR, 0.6, 0)
        place(buf, bajo(ROOT[ch], 3.8 * spb), b * spb * SR, 0.5, 0)
        arpeggio(buf, ch, b, 4, spb, pattern=(0, 1, 2, 1), step=1.0, gain=0.3)
    mel = [(None, 1), ('E5', 1.5), ('D5', .5), ('C5', 1), ('A4', 2), ('C5', 1), ('D5', 1), ('E5', 2), ('D5', 1.5), ('C5', .5),
           ('A4', 2), ('G4', 2), ('A4', 4)]
    melody(buf, mel, 4, spb, 'quena', 0.9, 0.1)
    wet = apply_reverb(buf, 0.4, 4.0)
    save("musica_final_triste", master(fade(wet, 0, 4.0), rms_target=0.11))


if __name__ == "__main__":
    which = sys.argv[2:] or ["menu", "puna", "laderas", "glaciar", "final_bueno", "final_triste"]
    for w in which:
        globals()[w]()
