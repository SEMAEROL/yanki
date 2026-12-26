"""Duvar fotografindan iki harita cikarir: yukseklik (normal haritasindan) ve tas numaralari.
Blender betigi (ev.py) bunlarla her tasi gercek geometriye cevirir ve yikik kenari tas tas koparir."""
import sys, numpy as np
from PIL import Image
from scipy import ndimage as nd
src, out = sys.argv[1:3]; N = 1024
n = np.asarray(Image.open(src + "_N.jpg").convert("RGB").resize((N, N), Image.LANCZOS), float) / 127.5 - 1
nx, ny, nz = n[..., 0], n[..., 1], np.clip(n[..., 2], 0.15, 1)
gx, gy = -nx / nz, ny / nz                       # OpenGL normali: yesil yukari; satir asagi arttigi icin isaret ters
kx = np.fft.fftfreq(N) * 2 * np.pi; ky = kx[:, None]; k2 = kx**2 + ky**2; k2[0, 0] = 1
H = np.fft.ifft2((-1j * kx * np.fft.fft2(gx) - 1j * ky * np.fft.fft2(gy)) / k2).real
H -= nd.gaussian_filter(H, 60, mode="wrap"); H /= np.percentile(np.abs(H), 98); H = np.clip(H, -1, 1)
# Derz: cevresinden alcak ve egimi sert olan yerler. Kalan adalar tas sayilir, derzler en yakin tasa katilir.
rel = H - nd.gaussian_filter(H, 14, mode="wrap")
edge = nd.gaussian_filter(np.hypot(gx, gy), 1.2, mode="wrap")
core = (rel > np.percentile(rel, 33)) & (edge < np.percentile(edge, 72))
core = nd.binary_opening(core, np.ones((5, 9)))
W, V = 8, 2                                     # duvarlar 8 x 2 karoluk (17,6 x 4,4 m) kesintisiz bir haritadan okunur
core = core[::2, ::2]; h2 = H.reshape(N//2, 2, N//2, 2).mean((1, 3)); N //= 2
T = np.tile(core, (V + 1, W + 1)); L, c = nd.label(T)
size = nd.sum(T, L, range(1, c + 1)); L[np.isin(L, np.flatnonzero(size < 65) + 1)] = 0
idx = nd.distance_transform_edt(L == 0, sampling=(1.6, 1), return_distances=False, return_indices=True); L = L[tuple(idx)]
L = L[N//2:N//2 + V*N, N//2:N//2 + W*N]          # kenari kesilmis taslar disarida kalsin
u, lab = np.unique(L, return_inverse=True); lab = np.roll(lab.reshape(L.shape), 0).astype(np.int32)
np.savez_compressed(out, h=np.roll(h2, (-(N//2), -(N//2)), (0, 1)).astype(np.float32), lab=lab, shift=N//2)
print(out, "tas", len(u), "ortanca px", int(np.median(np.bincount(lab.ravel()))), lab.shape)
