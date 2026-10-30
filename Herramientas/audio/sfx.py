"""Ambientes en bucle y efectos de sonido. Uso: python3 -I sfx.py <salida_dir>"""
import sys, os
import numpy as np
from scipy.io import wavfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from synth import *

OUT = sys.argv[1] if len(sys.argv) > 1 else "out"
os.makedirs(OUT, exist_ok=True)
R = np.random.default_rng(42)


def save(name, x, peak=0.85):
    x = np.asarray(x, dtype=float)
    if x.ndim == 1:
        x = x - x.mean()
        m = np.abs(x).max() + 1e-9
        x = x * (peak / m)
        data = (x * 32767).astype(np.int16)
    else:
        x = x - x.mean(axis=1, keepdims=True)
        m = np.abs(x).max() + 1e-9
        x = x * (peak / m)
        data = (x.T * 32767).astype(np.int16)
    wavfile.write(os.path.join(OUT, name + ".wav"), SR, data)
    print("ok", name, round(x.shape[-1] / SR, 2), "s")


def noise(n):
    return R.standard_normal(int(n))


def smooth_curve(n, rate, seed, lo=0.0, hi=1.0):
    """Curva lenta aleatoria (ráfagas) que hace bucle perfecto (suma de senos con periodos enteros)."""
    r = np.random.default_rng(seed)
    t = np.arange(n) / n
    y = np.zeros(n)
    for k in range(1, 7):
        cycles = max(1, int(rate * k * r.uniform(0.6, 1.4)))
        y += np.sin(2 * np.pi * cycles * t + r.uniform(0, 6)) / k
    y = (y - y.min()) / (y.max() - y.min() + 1e-9)
    return lo + (hi - lo) * y


def loop_xfade(x, L, xf):
    """x tiene L + xf muestras; mezcla el final sobre el inicio para bucle sin costura."""
    out = x[..., :L].copy()
    w = np.linspace(0, 1, xf)
    out[..., :xf] = x[..., :xf] * w + x[..., L:L + xf] * (1 - w)
    return out


# ================================================================= AMBIENTES
def viento(n, base=500, gust_rate=4, seed=1, whistle=0.0):
    g = smooth_curve(n, gust_rate, seed, 0.25, 1.0)
    w = np.zeros(n)
    nn = noise(n)
    # filtro "móvil" aproximado por mezcla de bandas según la ráfaga
    lo = lp(nn, base * 0.6)
    mid = bp(nn, base, base * 3)
    w = lo * (1.2 - g * 0.5) + mid * g * 0.9
    if whistle > 0:
        t = t_(n)
        f = base * 3.2 * (1 + 0.15 * smooth_curve(n, 2, seed + 9, -1, 1))
        ph = 2 * np.pi * np.cumsum(f) / SR
        w += bp(nn, base * 2.5, base * 5) * 0.0 + np.sin(ph) * 0.02 * whistle * g ** 3
    return w * g


def pajaro(seed):
    """Canto corto de ave de altura (chirrido FM descendente)."""
    r = np.random.default_rng(seed)
    out = []
    for _ in range(r.integers(2, 5)):
        d = r.uniform(0.06, 0.16)
        n = int(d * SR)
        t = t_(n)
        f0 = r.uniform(2800, 4600)
        f = f0 * (1 - r.uniform(0.1, 0.35) * t / d) * (1 + 0.04 * np.sin(2 * np.pi * r.uniform(30, 60) * t))
        y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / d) ** 1.5
        out.append(y)
        out.append(np.zeros(int(r.uniform(0.04, 0.12) * SR)))
    return np.concatenate(out) * 0.3


def amb_puna():
    L, xf = 40 * SR, 3 * SR
    n = L + xf
    buf = np.zeros((2, n))
    buf[0] += viento(n, 380, 3, 1) * 0.35
    buf[1] += viento(n, 400, 3, 2) * 0.35
    # pasto (ichu) que roza
    hiss = hp(noise(n), 4000) * smooth_curve(n, 5, 3, 0.05, 0.4)
    buf += np.vstack([hiss, np.roll(hiss, 900)]) * 0.12
    k = 1.5
    while k < 38:
        place(buf, pajaro(int(k * 100)), k * SR, R.uniform(0.25, 0.6), R.uniform(-0.8, 0.8))
        k += R.uniform(2.5, 7)
    save("amb_puna", loop_xfade(apply_reverb(buf, 0.25, 2.0)[:, :n], L, xf), 0.6)


def amb_laderas():
    L, xf = 40 * SR, 3 * SR
    n = L + xf
    buf = np.zeros((2, n))
    # arroyo de deshielo: ruido filtrado + burbujas resonantes
    for c in range(2):
        base = bp(noise(n), 250, 2500) * 0.35 + bp(noise(n), 2500, 7000) * 0.08
        buf[c] += base * smooth_curve(n, 6, 10 + c, 0.7, 1.0)
    for _ in range(900):
        f = R.uniform(400, 1600)
        d = R.uniform(0.01, 0.04)
        m = int(d * SR)
        t = t_(m)
        bub = np.sin(2 * np.pi * f * (1 + 2.5 * t / d) * t) * np.exp(-t / (d * 0.3))
        place(buf, bub, R.uniform(0, n / SR - 0.1) * SR, R.uniform(0.03, 0.12), R.uniform(-0.6, 0.6))
    buf[0] += viento(n, 450, 2, 4) * 0.15
    buf[1] += viento(n, 470, 2, 5) * 0.15
    k = 3.0
    while k < 37:
        place(buf, pajaro(int(k * 77)), k * SR, R.uniform(0.12, 0.3), R.uniform(-0.9, 0.9))
        k += R.uniform(6, 12)
    save("amb_laderas", loop_xfade(apply_reverb(buf, 0.2, 1.8)[:, :n], L, xf), 0.6)


def crujido_hielo(d=1.2, seed=0):
    r = np.random.default_rng(seed)
    n = int(d * SR)
    y = np.zeros(n)
    for _ in range(r.integers(25, 60)):
        p = int(r.uniform(0, d * 0.85) * SR)
        m = int(r.uniform(0.002, 0.02) * SR)
        y[p:p + m] += bp(r.standard_normal(m), r.uniform(150, 600), r.uniform(1200, 4000)) * r.uniform(0.2, 1)
    groan = np.sin(2 * np.pi * np.cumsum(r.uniform(60, 90) * (1 + 0.3 * np.sin(np.linspace(0, 3, n)))) / SR)
    y += groan * np.sin(np.pi * np.linspace(0, 1, n)) * 0.25
    return lp(y, 3500)


def amb_glaciar():
    L, xf = 40 * SR, 3 * SR
    n = L + xf
    buf = np.zeros((2, n))
    buf[0] += viento(n, 300, 5, 21, whistle=1.0) * 0.5
    buf[1] += viento(n, 320, 5, 22, whistle=1.0) * 0.5
    k = 4.0
    while k < 36:
        place(buf, crujido_hielo(R.uniform(0.8, 1.6), int(k * 13)), k * SR, R.uniform(0.15, 0.35), R.uniform(-0.8, 0.8))
        k += R.uniform(5, 11)
    for _ in range(25):   # goteo
        f = R.uniform(1200, 2600)
        m = int(0.08 * SR)
        t = t_(m)
        drop = np.sin(2 * np.pi * f * (1 + 0.6 * t / 0.08) * t) * np.exp(-t / 0.015)
        place(buf, drop, R.uniform(0, 40) * SR, R.uniform(0.04, 0.1), R.uniform(-0.7, 0.7))
    save("amb_glaciar", loop_xfade(apply_reverb(buf, 0.35, 3.5)[:, :n], L, xf), 0.6)


# ================================================================= EFECTOS
def paso(superficie, k):
    r = np.random.default_rng(100 + k + hash(superficie) % 1000)
    d = 0.32
    n = int(d * SR)
    t = t_(n)
    if superficie == "pasto":
        y = bp(r.standard_normal(n), 1500, 7000) * np.exp(-t / 0.06) * 0.8
        y += lp(r.standard_normal(n), 300) * np.exp(-t / 0.03) * 1.5
        for _ in range(10):
            p = int(r.uniform(0.0, 0.12) * SR); m = int(0.01 * SR)
            y[p:p + m] += hp(r.standard_normal(m), 3000) * 0.3
    elif superficie == "grava":
        y = lp(r.standard_normal(n), 250) * np.exp(-t / 0.025) * 2.0
        for _ in range(35):
            p = int(r.uniform(0.0, 0.16) * SR); m = int(r.uniform(0.002, 0.008) * SR)
            y[p:p + m] += bp(r.standard_normal(m), 1500, 6000) * r.uniform(0.3, 1)
    else:  # nieve: crujido comprimido
        y = lp(r.standard_normal(n), 220) * np.exp(-t / 0.03) * 1.5
        crunch = np.zeros(n)
        for _ in range(60):
            p = int(r.uniform(0.0, 0.2) * SR); m = int(r.uniform(0.001, 0.004) * SR)
            crunch[p:p + m] += r.uniform(-1, 1)
        y += bp(crunch, 800, 5000) * np.exp(-t / 0.12) * 1.2
    return y * env_adsr(n, 0.002, 0.05, 1, 0.08)


def tono(f, d, tipo='sin', dec=0.2, vib=0):
    n = int(d * SR)
    t = t_(n)
    ph = 2 * np.pi * f * t + vib * np.sin(2 * np.pi * 6 * t)
    if tipo == 'sin':
        y = np.sin(ph)
    elif tipo == 'tri':
        y = 2 / np.pi * np.arcsin(np.sin(ph))
    else:
        y = np.sin(ph) + 0.3 * np.sin(2 * ph) + 0.15 * np.sin(3 * ph)
    return y * np.exp(-t / dec) * env_adsr(n, 0.004, 0.02, 1, 0.02)


def secuencia(notas, paso_s, d=0.5, gain=1.0, tipo='bell', dec=0.25):
    n = int((paso_s * len(notas) + d + 0.3) * SR)
    y = np.zeros(n)
    for i, f in enumerate(notas):
        s = tono(hz(f), d, tipo, dec)
        p = int(i * paso_s * SR)
        y[p:p + len(s)] += s
    return y * gain


def stereo_rev(mono, wet=0.25, rt=1.2):
    return apply_reverb(np.vstack([mono, mono]), wet, rt)


def efectos():
    for sup in ("pasto", "grava", "nieve"):
        for k in range(4):
            save(f"paso_{sup}_{k + 1}", paso(sup, k), 0.8)
    # salto / aterrizaje
    n = int(0.35 * SR); t = t_(n)
    salto = bp(noise(n), 300, 2500) * np.exp(-t / 0.06) * 0.6 + lp(noise(n), 200) * np.exp(-t / 0.04)
    save("salto", salto, 0.6)
    n = int(0.5 * SR); t = t_(n)
    aterr = lp(noise(n), 180) * np.exp(-t / 0.07) * 2 + bp(noise(n), 800, 5000) * np.exp(-t / 0.05) * 0.5
    save("aterrizaje", aterr, 0.8)
    # residuos
    rec = secuencia(['E5', 'B5'], 0.06, 0.25, 1, 'tri', 0.08)
    n = int(0.25 * SR); t = t_(n)
    rus = bp(noise(n), 1500, 6000) * np.exp(-t / 0.05) * 0.3
    rec[:n] += rus
    save("recoger", stereo_rev(rec, 0.15, 0.6), 0.7)
    save("seleccionar", tono(1400, 0.08, 'tri', 0.03), 0.4)
    bien = secuencia(['C5', 'E5', 'G5', 'C6'], 0.07, 0.6, 1, 'bell', 0.3)
    save("depositar_bien", stereo_rev(bien, 0.25, 1.0), 0.7)
    n = int(0.45 * SR); t = t_(n)
    mal = (np.sign(np.sin(2 * np.pi * 180 * t)) * 0.3 + np.sin(2 * np.pi * 120 * t)) * np.exp(-t / 0.15)
    mal = lp(mal, 1800)
    mal2 = np.concatenate([mal[:int(0.18 * SR)], np.zeros(int(0.04 * SR)), mal])
    save("depositar_mal", mal2, 0.6)
    # hitos y zonas
    hito = secuencia(['A5', 'C6', 'E6', 'A6'], 0.09, 1.2, 1, 'bell', 0.5)
    hito += campana('E6', len(hito) / SR, 0.6)[:len(hito)]
    save("hito_descubierto", stereo_rev(hito, 0.35, 2.0), 0.7)
    n = int(2.6 * SR); t = t_(n)
    sweep = np.sin(2 * np.pi * np.cumsum(200 + 900 * (t / 2.6) ** 2) / SR) * np.sin(np.pi * t / 2.6) * 0.3
    whoosh = bp(noise(n), 400, 3000) * np.sin(np.pi * t / 2.6) ** 2 * 0.6
    portal = sweep + whoosh
    portal[int(1.6 * SR):int(1.6 * SR) + int(1.0 * SR)] += secuencia(['E5', 'A5', 'E6'], 0.08, 0.8, 0.8)[:int(1.0 * SR)]
    save("portal_zona", stereo_rev(portal, 0.4, 2.5), 0.75)
    # diálogo
    save("dialogo_letra", tono(620, 0.045, 'tri', 0.015), 0.35)
    n = int(0.35 * SR); t = t_(n)
    ab = bp(noise(n), 600, 3000) * np.sin(np.pi * t / 0.35) ** 2 * 0.5 + tono(880, 0.35, 'sin', 0.12) * 0.3
    save("dialogo_abrir", ab, 0.5)
    save("dialogo_cerrar", ab[::-1].copy(), 0.45)
    save("dialogo_avanzar", tono(990, 0.07, 'sin', 0.03), 0.35)
    # interfaz
    save("ui_hover", tono(1800, 0.05, 'sin', 0.015), 0.25)
    save("ui_click", tono(1100, 0.09, 'tri', 0.03) + np.concatenate([np.zeros(int(0.02 * SR)), tono(1650, 0.07, 'sin', 0.02)])[:int(0.09 * SR)], 0.5)
    pau = secuencia(['E5', 'C5'], 0.07, 0.3, 1, 'sin', 0.1)
    save("pausa", pau, 0.45)
    save("aviso", secuencia(['G5', 'G5'], 0.12, 0.25, 1, 'tri', 0.06), 0.4)
    # glaciar
    cru = crujido_hielo(1.6, 3)
    n = int(2.5 * SR); t = t_(n)
    splash = bp(noise(n), 300, 5000) * np.exp(-t / 0.4) * 0.8 + lp(noise(n), 150) * np.exp(-t / 0.2) * 1.5
    caida = np.concatenate([cru * 0.8, np.zeros(int(0.5 * SR)), splash])
    save("hielo_desprendimiento", stereo_rev(caida, 0.4, 3.0), 0.85)
    save("hielo_crujido", crujido_hielo(1.0, 8), 0.7)
    n = int(1.2 * SR); t = t_(n)
    fall = np.sin(2 * np.pi * np.cumsum(900 * np.exp(-t / 0.5)) / SR) * np.exp(-t / 0.6) * 0.4 + bp(noise(n), 300, 2000) * (t / 1.2) * 0.4
    fall = np.concatenate([fall, aterr])
    save("grieta_caida", stereo_rev(fall, 0.4, 2.0), 0.8)
    # respiración agitada (bucle 2 s)
    n = 2 * SR; t = t_(n)
    resp = bp(noise(n), 500, 2500) * (np.sin(2 * np.pi * 1.0 * t) ** 2) ** 1.5 * 0.7 + bp(noise(n), 900, 3500) * (np.cos(2 * np.pi * 1.0 * t) ** 2) ** 2 * 0.4
    save("respiracion", resp, 0.5)
    # cóndor lejano (silbido ronco)
    n = int(0.9 * SR); t = t_(n)
    cond = bp(noise(n), 700, 1600) * np.sin(np.pi * t / 0.9) * 0.6 + np.sin(2 * np.pi * np.cumsum(650 - 200 * t) / SR) * np.sin(np.pi * t / 0.9) * 0.15
    save("condor", stereo_rev(cond, 0.5, 3.0), 0.5)
    # índice: subida y bajada
    save("indice_sube", secuencia(['G5', 'C6'], 0.06, 0.3, 1, 'sin', 0.12), 0.4)
    save("indice_baja", secuencia(['E4', 'C4'], 0.08, 0.3, 1, 'sin', 0.15), 0.4)


if __name__ == "__main__":
    amb_puna(); amb_laderas(); amb_glaciar(); efectos()
