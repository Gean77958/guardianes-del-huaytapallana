"""Barro fino derivado de texturas CC0 que ya están en el proyecto (Poly Haven rocky_trail): se quita la grava con
un desenfoque periódico (mantiene el mosaico), se conserva la variación grande del suelo, se añade grano fino atenuado
y se colorea en pardo húmedo. La normal se calcula del mismo relieve suavizado. Sin descargas."""
import numpy as np
from PIL import Image
T = "/mnt/user-data/uploads/guardianes-del-huaytapallana/Assets/_Proyecto/Terceros/PolyHaven/Texturas/"
d = np.asarray(Image.open(T + "ph_rocky_trail_diff_2k.jpg").convert("RGB"), np.float32) / 255
lum = d @ np.array([0.299, 0.587, 0.114], np.float32)
H, W = lum.shape
ky = np.fft.fftfreq(H)[:, None]; kx = np.fft.fftfreq(W)[None, :]
def blur(a, sigma):   # gaussiano periódico (FFT): la textura sigue siendo repetible
    return np.real(np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * sigma) ** 2 * (kx ** 2 + ky ** 2))))
grande = blur(lum, 16)                       # forma general del suelo, sin piedras
grano = lum - blur(lum, 1.6)                 # grano fino
rng = np.random.default_rng(7); ruido = rng.standard_normal((H, W)).astype(np.float32)
terrones = blur(ruido, 22); terrones /= terrones.std()
medio = blur(rng.standard_normal((H, W)).astype(np.float32), 6); medio /= medio.std()
fino = blur(rng.standard_normal((H, W)).astype(np.float32), 2.2); fino /= fino.std()
alt = (grande - grande.mean()) / (grande.std() + 1e-6) * 0.45 + terrones * 0.45 + medio * 0.30 + fino * 0.16 + grano / (grano.std() + 1e-6) * 0.10
alt = (alt - alt.min()) / (alt.max() - alt.min())
bajo = np.array([46, 34, 24], np.float32); alto = np.array([104, 80, 58], np.float32)
t = np.clip((alt - 0.15) / 0.75, 0, 1) ** 0.9
col = bajo[None, None] * (1 - t[..., None]) + alto[None, None] * t[..., None]
# matiz: algo más rojizo en lo alto, más oliva en las depresiones (agua estancada con algas)
col[..., 0] += 6 * (t - 0.5); col[..., 1] += 3 * (0.5 - t) * (terrones > 0.8)
Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).save("T_Barro_Fino_BaseColor.png")
# normal (OpenGL, +Y) del relieve suavizado
h = blur(alt, 1.0) * 28.0
gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5
n = np.dstack([-gx, gy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save("T_Barro_Fino_Normal.png")
print("color medio", col.reshape(-1, 3).mean(0).round(1), "inclinación media normal", float(np.degrees(np.arccos(n[..., 2])).mean()))
