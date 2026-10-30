"""Síntesis de instrumentos andinos y utilidades de mezcla (Guardianes del Huaytapallana).
Todo el audio se genera por código: licencia propia del proyecto."""
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve

SR = 44100
NOTES = {'C': -9, 'C#': -8, 'Db': -8, 'D': -7, 'D#': -6, 'Eb': -6, 'E': -5, 'F': -4, 'F#': -3,
         'Gb': -3, 'G': -2, 'G#': -1, 'Ab': -1, 'A': 0, 'A#': 1, 'Bb': 1, 'B': 2}


def hz(name):
    if isinstance(name, (int, float)):
        return float(name)
    p, o = name[:-1], int(name[-1])
    return 440.0 * 2 ** ((NOTES[p] + 12 * (o - 4)) / 12)


def t_(n):
    return np.arange(int(n)) / SR


def lp(x, f, order=2):
    return sosfilt(butter(order, min(f, SR / 2 * 0.95), 'low', fs=SR, output='sos'), x)


def hp(x, f, order=2):
    return sosfilt(butter(order, f, 'high', fs=SR, output='sos'), x)


def bp(x, f1, f2, order=2):
    return sosfilt(butter(order, [f1, min(f2, SR / 2 * 0.95)], 'band', fs=SR, output='sos'), x)


def env_adsr(n, a=0.01, d=0.1, s=0.7, r=0.2, sus_len=None):
    a_n, d_n, r_n = int(a * SR), int(d * SR), int(r * SR)
    if sus_len is None:
        sus_len = max(0, n - a_n - d_n - r_n)
    e = np.concatenate([np.linspace(0, 1, max(a_n, 1)), np.linspace(1, s, max(d_n, 1)),
                        np.full(int(sus_len), s), np.linspace(s, 0, max(r_n, 1))])
    out = np.zeros(n)
    m = min(n, len(e))
    out[:m] = e[:m]
    return out


def place(buf, sig, start, gain=1.0, pan=0.0):
    """Suma sig (mono) en buf estéreo (2, N) desde la muestra start con paneo -1..1."""
    s = int(start)
    if s < 0:
        sig = sig[-s:]
        s = 0
    if s >= buf.shape[1] or len(sig) == 0:
        return
    e = min(buf.shape[1], s + len(sig))
    seg = sig[:e - s] * gain
    l = np.cos((pan + 1) * np.pi / 4)
    r = np.sin((pan + 1) * np.pi / 4)
    buf[0, s:e] += seg * l
    buf[1, s:e] += seg * r


rng = np.random.default_rng(7)


# ------------------------------------------------------------------ instrumentos
def quena(freq, dur, vel=1.0, vib=1.0, breath=1.0):
    """Quena: tono casi senoidal con vibrato retardado, scoop de afinación y soplo filtrado."""
    f0 = hz(freq)
    n = int((dur + 0.25) * SR)
    t = t_(n)
    scoop = 1 - 0.018 * np.exp(-t / 0.05)                     # entra un poco bajo
    vdepth = 0.0045 * vib * np.clip((t - 0.25) / 0.4, 0, 1)
    fm = f0 * scoop * (1 + vdepth * np.sin(2 * np.pi * 5.3 * t + rng.uniform(0, 6)))
    ph = 2 * np.pi * np.cumsum(fm) / SR
    tone = np.sin(ph) + 0.28 * np.sin(2 * ph + 0.3) + 0.09 * np.sin(3 * ph) + 0.03 * np.sin(4 * ph)
    noise = bp(rng.standard_normal(n), f0 * 1.2, f0 * 4.5) * 0.10 * breath
    chiff = bp(rng.standard_normal(n), 2000, 7000) * np.exp(-t / 0.03) * 0.25 * breath
    env = env_adsr(n, a=0.06, d=0.15, s=0.85, r=0.18, sus_len=max(0, dur * SR - 0.21 * SR))
    swell = 1 + 0.08 * np.sin(np.pi * np.clip(t / max(dur, 0.1), 0, 1))
    y = (tone * (0.9 + 0.1 * np.sin(2 * np.pi * 0.7 * t)) + noise) * env * swell + chiff
    return lp(y, 7000) * 0.32 * vel


def ks_string(freq, dur, bright=0.5, decay=0.996):
    """Cuerda pulsada Karplus-Strong."""
    f0 = hz(freq)
    n = int(dur * SR)
    p = int(SR / f0)
    buf = rng.uniform(-1, 1, p)
    buf = lp(buf, 1500 + 7000 * bright, 1)
    out = np.zeros(n)
    idx = 0
    b = buf.copy()
    for i in range(n):
        out[i] = b[idx]
        nxt = (idx + 1) % p
        b[idx] = decay * 0.5 * (b[idx] + b[nxt])
        idx = nxt
    return out


_ks_cache = {}


def charango(freq, dur=1.6, vel=1.0):
    """Charango: órdenes dobles (dos cuerdas levemente desafinadas), brillante."""
    key = (round(hz(freq), 2), round(dur, 2))
    if key not in _ks_cache:
        f0 = hz(freq)
        a = ks_string(f0 * 2 ** (3 / 1200), dur, 0.95, 0.997)
        b = ks_string(f0 * 2 ** (-3 / 1200), dur, 0.85, 0.9965)
        y = (a + b) * 0.5
        pick = hp(rng.standard_normal(len(y)), 3000) * np.exp(-t_(len(y)) / 0.004) * 0.35
        y = hp(y, 180) + pick
        body = bp(y, 400, 3500) * 0.5
        _ks_cache[key] = (y + body) * env_adsr(len(y), 0.002, 0.05, 1.0, 0.08)
    return _ks_cache[key] * 0.45 * vel


def bombo(vel=1.0):
    n = int(0.9 * SR)
    t = t_(n)
    f = 58 + 45 * np.exp(-t / 0.04)
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.28)
    skin = lp(rng.standard_normal(n), 900) * np.exp(-t / 0.02) * 0.6
    return np.tanh((body + skin) * 1.4) * 0.8 * vel


def golpe_aro(vel=1.0):
    n = int(0.15 * SR)
    t = t_(n)
    y = bp(rng.standard_normal(n), 1200, 4500) * np.exp(-t / 0.025) + np.sin(2 * np.pi * 820 * t) * np.exp(-t / 0.03) * 0.5
    return y * 0.35 * vel


def chajchas(vel=1.0):
    """Sonajero de pezuñas: ráfaga de clics."""
    n = int(0.25 * SR)
    y = np.zeros(n)
    for _ in range(14):
        p = int(rng.uniform(0, 0.12) * SR)
        m = int(0.012 * SR)
        y[p:p + m] += bp(rng.standard_normal(m), 2500, 9000) * np.exp(-np.arange(m) / (0.003 * SR)) * rng.uniform(0.3, 1)
    return y * 0.25 * vel


def pad(freqs, dur, bright=0.35, vel=1.0):
    """Colchón cálido: sierras desafinadas filtradas con ataque lento."""
    n = int((dur + 1.5) * SR)
    t = t_(n)
    y = np.zeros(n)
    for f in freqs:
        f0 = hz(f)
        for det in (-7, 0, 6):
            ff = f0 * 2 ** (det / 1200)
            ph = rng.uniform(0, 1)
            saw = 2 * ((ff * t + ph) % 1) - 1
            y += saw
    y /= max(1, len(freqs) * 3)
    y = lp(y, 500 + 2500 * bright, 2)
    lfo = 1 + 0.12 * np.sin(2 * np.pi * 0.15 * t)
    return y * lfo * env_adsr(n, 1.2, 0.5, 0.8, 1.5, sus_len=max(0, dur * SR - 1.7 * SR)) * 0.5 * vel


def campana(freq, dur=4.0, vel=1.0, ratio=3.5, index=2.0):
    """Campana de cristal (FM): para el glaciar."""
    f0 = hz(freq)
    n = int(dur * SR)
    t = t_(n)
    mod = np.sin(2 * np.pi * f0 * ratio * t) * index * np.exp(-t / 0.6)
    y = np.sin(2 * np.pi * f0 * t + mod) * np.exp(-t / (dur * 0.35))
    y += 0.3 * np.sin(2 * np.pi * f0 * 2.01 * t) * np.exp(-t / (dur * 0.18))
    return y * env_adsr(n, 0.003, 0.1, 1, 0.3) * 0.25 * vel


def bajo(freq, dur, vel=1.0):
    n = int((dur + 0.3) * SR)
    t = t_(n)
    f0 = hz(freq)
    y = np.sin(2 * np.pi * f0 * t) + 0.3 * np.sin(4 * np.pi * f0 * t)
    return lp(y, 600) * env_adsr(n, 0.02, 0.2, 0.7, 0.25, sus_len=max(0, dur * SR - 0.22 * SR)) * 0.35 * vel


# ------------------------------------------------------------------ mezcla
def reverb_ir(rt=2.5, predelay=0.02, damp=4000, seed=1):
    r = np.random.default_rng(seed)
    n = int(rt * SR)
    t = t_(n)
    ir = np.zeros((2, n + int(predelay * SR)))
    for c in range(2):
        noise = r.standard_normal(n) * np.exp(-6.9 * t / rt)
        # el brillo decae con el tiempo
        lo = lp(noise, damp * 0.4)
        hi = noise - lp(noise, damp)
        blend = np.exp(-t / (rt * 0.25))
        x = lo + (noise - lo) * blend * 0.6 - hi * 0.2
        ir[c, int(predelay * SR):] = x
    ir /= np.sqrt((ir ** 2).sum(axis=1, keepdims=True)) + 1e-9
    return ir


def apply_reverb(dry, wet=0.25, rt=2.5, damp=4000):
    ir = reverb_ir(rt, damp=damp)
    out = np.zeros((2, dry.shape[1] + ir.shape[1] - 1))
    for c in range(2):
        out[c] = fftconvolve(dry[c], ir[c])
    res = out * wet
    res[:, :dry.shape[1]] += dry * (1 - wet * 0.5)
    return res


def loopify(stereo, loop_len):
    """Envuelve la cola (reverb/sostenidos) sobre el inicio para un bucle perfecto."""
    L = int(loop_len)
    out = stereo[:, :L].copy()
    tail = stereo[:, L:]
    k = 0
    while k < tail.shape[1]:
        m = min(L, tail.shape[1] - k)
        out[:, :m] += tail[:, k:k + m]
        k += m
    return out


def eq_master(x, air=1.2, sub_cut=0.6):
    """EQ de mezcla: limpia sub-graves y da presencia/aire."""
    y = np.empty_like(x)
    for c in range(x.shape[0]):
        s = hp(x[c], 32, 2)
        s = s - sub_cut * lp(s, 70, 2)
        s = s + air * hp(s, 2500, 2) + 0.4 * bp(s, 1800, 4500, 2)
        y[c] = s
    return y


def master(x, peak=0.89, rms_target=None, eq=True):
    x = x - x.mean(axis=-1, keepdims=True)
    if eq:
        x = eq_master(x)
    if rms_target is not None:
        r = np.sqrt((x ** 2).mean()) + 1e-9
        x = x * (rms_target / r)
    x = np.tanh(x * 1.1) / np.tanh(1.1) if np.abs(x).max() > 0.7 else x
    m = np.abs(x).max() + 1e-9
    if m > peak:
        x = x * (peak / m)
    return x


def fade(x, fin=0.0, fout=0.0):
    x = x.copy()
    n = x.shape[-1]
    if fin > 0:
        k = int(fin * SR)
        x[..., :k] *= np.linspace(0, 1, k)
    if fout > 0:
        k = int(fout * SR)
        x[..., n - k:] *= np.linspace(1, 0, k)
    return x
