"""Kayıttan gelen sesler: uzun kayıtları cümlelere böler, her cümleyi oyundaki adıyla Audio/Voice klasörüne yazar.

Kayıtlar ElevenLabs ile hazırlandı ve projede durmaz (varsayılan yer: ~/yanki_ses/nine_kayit, defne_kayit, elif_kayit,
riza_kayit, bekci_kayit, koylu_kayit, yazi_kayit). Aşağıdaki çizelgeler, her cümlenin hangi kaydın hangi saniyeleri
arasında olduğunu söyler. Bir cümle iki parçadan da kurulabilir; aradaki sayı sessizliğin süresidir. Cümle başındaki ve
sonundaki soluklar atılır, cümlenin içindekiler kalır.

  python Tools/cut_voices.py nine|defne|elif|riza|bekci|koylu|yazi [klasör]        klasör verilirse oraya yazar (denemek için)
"""
import os, sys
from pathlib import Path
import librosa, numpy as np, soundfile as sf
from scipy.signal import butter, fftconvolve, sosfilt

HOME = Path(os.environ.get("YANKI_SES", Path.home() / "yanki_ses"))
OUT = Path(__file__).resolve().parent.parent / "Assets/Yanki/Audio/Voice"
SR, HOP = 44100, 220

NINE = {
    # Dosya adları yer değiştirmiş: hikâye "lamba_tekrarsorunca", ipucu "lamba" kaydındadır
    "Nine1_0": ("lamba_tekrarsorunca", 0.00, 3.75), "Nine1_2": ("lamba_tekrarsorunca", 3.80, 10.20),
    "Nine1_3": ("lamba_tekrarsorunca", 10.25, 15.42), "Nine1_4": ("lamba_tekrarsorunca", 15.45, 22.22),
    "Nine1_5": ("lamba_tekrarsorunca", 22.25, 28.58), "Nine1_6": ("lamba_tekrarsorunca", 28.60, 32.29),
    "Nine1Ipucu_0": ("lamba", 0.00, 6.82), "Nine1Ipucu_1": ("lamba", 6.85, 11.89),
    "Nine2_0": ("kopru+kopru_tekrarsorunca", 0.00, 4.48), "Nine2_2": ("kopru+kopru_tekrarsorunca", 4.50, 9.80),
    "Nine2_3": ("kopru+kopru_tekrarsorunca", 9.85, 15.62), "Nine2_4": ("kopru+kopru_tekrarsorunca", 15.64, 22.40),
    "Nine2_5": ("kopru+kopru_tekrarsorunca", 23.20, 29.33), "Nine2Ipucu_0": ("kopru+kopru_tekrarsorunca", 29.35, 34.12),
    "Nine2Ipucu_1": ("kopru+kopru_tekrarsorunca", 34.13, 39.39),
    "Nine3_0": ("meydan", 0.00, 4.30), "Nine3_1": ("meydan", 5.40, 10.08), "Nine3_2": ("meydan", 10.10, 18.50),
    "Nine3_4": ("meydan", 18.50, 24.10), "Nine3_5": ("meydan", 24.10, 29.18), "Nine3_6": ("meydan", 29.20, 36.62),
    "Nine3_7": ("meydan", 36.65, 40.91),
    "Nine3Jenerator_0": ("meydan_tekrarsorunca", 1.18, 7.85), "Nine3Ipucu_0": ("meydan_tekrarsorunca", 8.99, 16.20),
    "Nine4_0": ("nineninevi", 0.00, 5.72), "Nine4_2": ("nineninevi", 5.75, 10.42), "Nine4_3": ("nineninevi", 10.45, 19.38),
    "Nine4_4": ("nineninevi", 19.40, 24.24), "Nine4_5": ("nineninevi", 24.25, 32.82), "Nine4_6": ("nineninevi", 32.85, 39.00),
    "Nine4Anahtar_0": ("nineninevi_tekrarsorunca", 2.70, 9.20),
    # "İçeri girdiğinde torunumun" çıkarıldı: Elif ninenin torunu değil kardeşi
    "Nine4Ipucu_0": ("nineninevi_tekrarsorunca", 9.40, 18.30, 0.38, 21.14, 23.66),
    "Nine5_1": ("okul+tekrarsorunca", 0.00, 7.48), "Nine5_3": ("okul+tekrarsorunca", 7.50, 9.78),
    "Nine5_5": ("okul+tekrarsorunca", 9.80, 15.98), "Nine5Ipucu_0": ("okul+tekrarsorunca", 16.00, 21.47),
    "Son2_2": ("sonsahne", 0.00, 6.24),
    "Mektup_6": ("extra_nine", 0.00, 21.47),
}

DEFNE = {
    "Giris_2": ("defneses_1", 0.00, 7.75), "Lamba1_0": ("defneses_1", 7.80, 12.30), "Nine1_1": ("defneses_1", 13.30, 18.14),
    "Camur_0": ("defneses_1", 18.15, 21.40), "Camur_1": ("defneses_1", 21.41, 22.80), "Kopru_0": ("defneses_1", 22.81, 25.60),
    "Kopru_1": ("defneses_1", 25.62, 30.12), "Lamba2_0": ("defneses_1", 30.13, 35.75), "Nine2_1": ("defneses_1", 35.76, 39.20),
    "Lamba3_0": ("defneses_2", 0.00, 4.50), "Nine3_3": ("defneses_2", 4.51, 7.10), "KapiKilitli_0": ("defneses_2", 7.11, 10.93),
    "KapiKilitli_1": ("defneses_2", 10.94, 14.55), "Kamp_1": ("defneses_2", 14.56, 17.35), "JeneratorSustu_0": ("defneses_2", 17.36, 21.72),
    "Lamba4_0": ("defneses_2", 21.73, 25.40),
    "Nine4_1": ("defneses_3", 0.00, 4.85), "AnahtarBulundu_0": ("defneses_3", 5.70, 9.02), "ElifBulundu_1": ("defneses_3", 9.03, 14.05),
    "Son1_1": ("defneses_3", 14.06, 16.75), "Son2_0": ("defneses_3", 16.76, 17.65), "Seslen_0": ("defneses_3", 17.66, 18.55),
    "Seslen_1": ("defneses_3", 18.56, 20.40), "Seslen_2": ("defneses_3", 20.41, 22.30),
}

ELIF = {
    "Cevap_0": ("elifses_1", 0.00, 0.75), "Cevap_1": ("elifses_1", 0.76, 1.80), "Cevap_2": ("elifses_1", 0.00, 1.80),
    "ElifBulundu_0": ("elifses_1", 1.85, 5.40), "ElifBulundu_2": ("elifses_1", 5.42, 9.65), "ElifBulundu_3": ("elifses_1", 10.70, 13.90),
    "Nine5_0": ("elifses_1", 13.92, 16.80), "Nine5_2": ("elifses_1", 16.82, 20.30), "Nine5_4": ("elifses_2", 0.00, 2.55),
    "Elif_dikkat_0": ("elifses_2", 2.55, 3.85), "Elif_dikkat_1": ("elifses_2", 3.95, 4.90), "Elif_dikkat_2": ("elifses_2", 4.95, 6.85),
    "Elif_gel_0": ("elifses_2", 6.95, 8.15), "Elif_gel_1": ("elifses_2", 8.16, 9.55), "Sel_2": ("elifses_2", 9.60, 10.85),
    "Elif_su_0": ("elifses_2", 10.85, 12.42), "Elif_su_1": ("elifses_2", 12.43, 15.02),
    # 15.1 ile 16.1 arasında "son sahne" deniyor, oyunda yok
    "Son1_0": ("elifses_2", 16.20, 18.78), "Son1_2": ("elifses_2", 18.80, 21.10), "Son1_3": ("elifses_2", 21.12, 23.98),
    "Son2_1": ("elifses_2", 24.00, 25.90), "Mektup_7": ("elifses_3", 0.00, 26.40),
}

# İki parçalı olanlarda cümle ortasındaki uzun iç çekiş atlanır. Bekçinin vardiya defterini de (Mektup_5) aynı ses okur.
RIZA = {
    "Giris_0": ("riza_acilis", 0.00, 4.40), "Giris_1": ("riza_acilis", 4.42, 6.75, 0.45, 7.70, 11.45),
    "Riza1_0": ("riza_iskele", 0.00, 1.75, 0.45, 3.45, 7.28), "Riza2_0": ("riza_iskele", 7.30, 13.02), "Riza2_1": ("riza_iskele", 13.03, 16.12),
    "Riza3_0": ("riza_iskele", 16.13, 17.95, 0.45, 18.90, 22.05), "Riza3_1": ("riza_iskele", 22.07, 26.45), "Riza4_0": ("riza_iskele", 26.47, 31.50),
    "Sel_0": ("riza_telsiz", 0.00, 0.80, 0.25, 1.85, 4.48), "Sel_1": ("riza_telsiz", 4.50, 5.60, 0.35, 6.15, 8.80),
    "Mektup_5": ("vardiya_defteri", 0.00, 21.20),
}

# İki bekçi takımı da aynı sesle konuşur. Kamp_0 aynı bekçinin telsizden gelen sesidir.
BEKCI = {
    "Bekci0_kim_0": ("bekcisesi_1", 0.00, 1.00), "Bekci1_kim_0": ("bekcisesi_1", 1.05, 2.45), "Bekci0_kim_1": ("bekcisesi_1", 2.50, 3.65),
    "Bekci1_kim_1": ("bekcisesi_1", 3.66, 4.95), "Bekci0_yakala_0": ("bekcisesi_1", 4.96, 6.60), "Bekci1_yakala_0": ("bekcisesi_1", 6.61, 8.25),
    "Bekci0_yakala_1": ("bekcisesi_1", 8.26, 9.50), "Bekci1_yakala_1": ("bekcisesi_1", 9.50, 10.45), "Bekci0_nerede_0": ("bekcisesi_1", 10.50, 11.64),
    "Bekci1_nerede_0": ("bekcisesi_1", 11.65, 12.92), "Bekci0_nerede_1": ("bekcisesi_1", 12.95, 14.80), "Bekci1_nerede_1": ("bekcisesi_1", 15.45, 16.70),
    "Bekci0_vazgec_0": ("bekcisesi_1", 16.75, 17.95), "Bekci1_vazgec_0": ("bekcisesi_1", 18.60, 20.70), "Bekci0_vazgec_1": ("bekcisesi_1", 20.72, 22.48),
    "Bekci1_vazgec_1": ("bekcisesi_1", 22.50, 24.00),
    "Bekci0_kac_0": ("bekcisesi_2", 0.00, 1.32), "Bekci1_kac_0": ("bekcisesi_2", 1.33, 3.40), "Bekci0_kac_1": ("bekcisesi_2", 3.50, 5.40),
    "Bekci1_kac_1": ("bekcisesi_2", 5.41, 7.50), "Bekci0_su_0": ("bekcisesi_2", 7.55, 9.78), "Bekci1_su_0": ("bekcisesi_2", 9.79, 12.00),
    "Bekci0_telsiz_0": ("bekcisesi_2", 12.10, 14.00), "Bekci1_telsiz_0": ("bekcisesi_2", 14.05, 16.80), "Bekci0_telsiz_1": ("bekcisesi_2", 17.90, 22.20),
    "Bekci1_telsiz_1": ("bekcisesi_2", 22.30, 25.60), "Kamp_0": ("bekcisesi_2", 25.70, 30.40),
}

# Kayıtlar 1'den, oyundaki köylüler 0'dan başlar: koylu_1 = Koylu0
KOYLU = {
    "Koylu0_kurtar_0": ("koylu_1", 0.00, 2.15), "Koylu0_kurtar_1": ("koylu_1", 2.20, 3.95), "Koylu0_kurtar_2": ("koylu_1", 4.00, 6.62),
    "Koylu0_huzur_0": ("koylu_1", 6.65, 9.75), "Koylu0_huzur_1": ("koylu_1", 10.45, 13.08), "Koylu0_huzur_2": ("koylu_1", 13.10, 15.60),
    "Koylu0_selam_0": ("koylu_1", 15.65, 17.10), "Koylu0_selam_1": ("koylu_1", 17.12, 18.58),
    "Koylu0_sohbet_0": ("koylu_1", 18.60, 23.12), "Koylu0_sohbet_1": ("koylu_1", 23.15, 29.05), "Koylu0_sohbet_2": ("koylu_1", 30.10, 35.00),
    "Koylu1_kurtar_0": ("koylu_2", 0.00, 2.25), "Koylu1_kurtar_1": ("koylu_2", 2.40, 3.60), "Koylu1_kurtar_2": ("koylu_2", 3.65, 5.88),
    "Koylu1_huzur_0": ("koylu_2", 5.90, 8.05), "Koylu1_huzur_1": ("koylu_2", 8.08, 9.80), "Koylu1_huzur_2": ("koylu_2", 9.82, 12.05),
    "Koylu1_selam_0": ("koylu_2", 12.08, 13.48), "Koylu1_selam_1": ("koylu_2", 13.50, 15.42),
    "Koylu1_sohbet_0": ("koylu_2", 15.44, 19.85), "Koylu1_sohbet_1": ("koylu_2", 19.88, 24.55), "Koylu1_sohbet_2": ("koylu_2", 24.57, 27.95),
    "Koylu2_kurtar_0": ("koylu_3", 0.55, 2.15), "Koylu2_kurtar_1": ("koylu_3", 2.17, 3.90), "Koylu2_kurtar_2": ("koylu_3", 3.95, 6.15),
    "Koylu2_huzur_0": ("koylu_3", 6.20, 9.15), "Koylu2_huzur_1": ("koylu_3", 9.17, 11.53), "Koylu2_huzur_2": ("koylu_3", 11.55, 13.05),
    "Koylu2_selam_0": ("koylu_3", 13.08, 14.75), "Koylu2_selam_1": ("koylu_3", 14.77, 17.20),
    "Koylu2_sohbet_0": ("koylu_3", 17.25, 21.90), "Koylu2_sohbet_1": ("koylu_3", 21.95, 26.42), "Koylu2_sohbet_2": ("koylu_3", 26.45, 31.30),
}

# Defne'nin bulduğu yazılar baştan sona okunur
YAZI = {
    "Mektup_1": ("anons", 0.00, 16.45), "Mektup_2": ("balikci", 0.00, 18.95), "Mektup_3": ("veresiye", 0.00, 15.10),
    "Mektup_4": ("muhtar", 0.00, 20.40), "Mektup_8": ("saatci", 0.00, 18.15),
}
RADIO = {"Kamp_0", "Sel_0", "Sel_1"}          # telsizden gelenler
VOICES = {"nine": NINE, "defne": DEFNE, "elif": ELIF, "riza": RIZA, "bekci": BEKCI, "koylu": KOYLU, "yazi": YAZI}


def loud(y): return 20 * np.log10(librosa.feature.rms(y=y, frame_length=882, hop_length=HOP)[0] + 1e-6)


def speech(y):
    """İlk ve son sözün yeri. Soluk, sözden en az 15 desibel sessizdir; ilk güçlü andan geriye yalnız bir ünsüz kadar gidilir."""
    db = loud(y); n = len(db); top = np.percentile(db, 95); on = np.where(db > top - 14)[0]; a, b = on[0], on[-1]; step = SR / HOP
    lead, tail = a, b
    while lead > 0 and a - lead < 0.17 * step and db[lead - 1] > top - 32: lead -= 1
    while tail < n - 1 and tail - b < 0.32 * step and db[tail:tail + int(0.09 * step)].max() > top - 40: tail += 1
    return max(0, lead * HOP - int(0.02 * SR)), min(len(y), tail * HOP + int(0.06 * SR))


def fade(y, a, b):
    y = y.copy(); a, b = int(a * SR), int(b * SR); y[:a] *= np.linspace(0, 1, a); y[-b:] *= np.linspace(1, 0, b) ** 1.5
    return y


def level(y, db=-19.5):
    """Öteki karakterlerle aynı ses düzeyi (make_voices.level ile aynı ölçü)."""
    e = librosa.feature.rms(y=y, frame_length=3763, hop_length=940)[0]; act = e[e > e.max() * 0.12]
    y = y * (10 ** (db / 20) / np.sqrt((act ** 2).mean())); lim = 0.89
    return np.where(np.abs(y) > 0.6, np.sign(y) * (0.6 + (lim - 0.6) * np.tanh((np.abs(y) - 0.6) / (lim - 0.6))), y)


def band(y, lo, hi): return sosfilt(butter(4, [lo, hi], btype="band", fs=SR, output="sos"), y)


# Aşağıdaki etkiler make_voices.py içindekilerle aynıdır; orada örnekleme hızı 24000, burada 44100
def echoes(y, times, gain, dark):
    """Dağdan dönen yankı: her dönüş daha geç, daha kısık ve daha boğuk."""
    w = y; out = np.concatenate([y, np.zeros(int(SR * (times[-1] + 0.6)))])
    for i, t in enumerate(times):
        w = sosfilt(butter(2, dark * 0.8 ** i, fs=SR, output="sos"), w); a = int(t * SR); out[a:a + len(w)] += w * gain ** (i + 1)
    return out


def hall(y, seconds, wet, dark):
    """Uzaktan gelen sesin çevrede dağılması."""
    n = int(SR * seconds); r = np.random.default_rng(1).normal(size=n) * np.exp(-6.9 * np.arange(n) / n)
    r = sosfilt(butter(2, dark, fs=SR, output="sos"), r); r[:int(0.012 * SR)] = 0; r /= np.sqrt((r ** 2).sum())
    d = np.concatenate([y, np.zeros(int(n * 0.6))])
    return d * (1 - wet) + fftconvolve(d, r)[:len(d)] * wet


def radio(y):
    """Telsiz: dar ses aralığı, hafif hışırtı, başta ve sonda düğme tıkırtısı."""
    g = np.random.default_rng(1); pad = np.zeros(int(0.10 * SR))
    y = np.concatenate([pad, np.tanh(band(level(y), 380, 3000) * 3.2) * 0.5, pad]); y += band(g.normal(size=len(y)), 500, 3400) * 0.016
    click = band(g.normal(size=int(0.045 * SR)), 700, 3200) * 0.22; y[:len(click)] += click; y[-len(click):] += click
    return y


def loudspeaker(y):
    """Köy meydanındaki hoparlör: dar, hafif bozuk ve çevrede dağılan ses."""
    return hall(np.tanh(band(level(y), 300, 3600) * 2.4) * 0.5, 0.9, 0.22, 2600)


def build(key, cut, takes, source):
    name, a, b, *more = cut
    if name not in takes: takes[name] = librosa.load(source / f"{name}.mp3", sr=SR)[0]
    y = takes[name]; part = y[int(a * SR):int(b * SR)]
    if more:
        gap, c, d = more; s, _ = speech(part); q = y[int(c * SR):int(d * SR)]; _, t = speech(q)
        part = np.concatenate([fade(part[s:], 0.008, 0.03), np.zeros(int(gap * SR), np.float32), fade(q[:t], 0.04, 0.05)])
    else:
        s, t = speech(part); part = fade(part[s:t], 0.008 if s else 0.02, 0.05 if t < len(part) else 0.08)      # bitişik söylenen sözler daha yumuşak kesilir
    y = sosfilt(butter(2, 70, btype="high", fs=SR, output="sos"), part)
    y = level(radio(y) if key in RADIO else loudspeaker(y) if key == "Mektup_1" else y)
    if "_kurtar" in key: y = level(hall(sosfilt(butter(1, 4800, fs=SR, output="sos"), y), 1.2, 0.10, 2200))                    # suyun dibinden gelir gibi; daha güçlüsü sözü bozuyor
    if key.startswith("Seslen_"): y = level(echoes(y, (0.62, 1.22, 1.85), 0.30, 2600), -18)                                # Defne seslenir, dağ geri verir
    if key.startswith("Cevap_"): y = level(hall(echoes(sosfilt(butter(1, 4000, fs=SR, output="sos"), y), (0.7, 1.4), 0.32, 2200), 1.5, 0.24, 2200), -21)      # Elif uzaktan cevap verir
    return y.astype(np.float32)


def main(who, out):
    takes = {}; out.mkdir(parents=True, exist_ok=True); total = 0
    for key, cut in VOICES[who].items():
        y = build(key, cut, takes, HOME / f"{who}_kayit"); total += len(y) / SR
        with sf.SoundFile(str(out / f"{key}.ogg"), "w", SR, 1, format="OGG", subtype="VORBIS") as f:
            for i in range(0, len(y), 8192): f.write(y[i:i + 8192])
        print(f"{key:18}{len(y) / SR:6.2f} sn", flush=True)
    print(f"{len(VOICES[who])} cümle, {total:.0f} sn -> {out}")


if __name__ == "__main__": main(sys.argv[1], Path(sys.argv[2]) if len(sys.argv) > 2 else OUT)
