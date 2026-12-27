"""YANKI'nin konuşma sesleri. Metin: Tools/voice_lines.json (Unity menüsü: Yanki/Geliştirici).

Motor: Chatterbox Multilingual V3 (Resemble AI, MIT), bilgisayarda çevrimdışı çalışır.
Hiçbir gerçek kişinin sesi kopyalanmaz: modelin kendi hazır sesinden Türkçe bir örnek üretilir, sesin perdesi ve
gırtlak boyu (formant) değiştirilerek her karaktere yeni bir ses verilir, sonra model o sesle konuşturulur.

  python Tools/make_voices.py refs             karakter seslerini hazırla
  python Tools/make_voices.py lines [ad ...]   eksik ya da değişmiş cümleleri üret (ad verilirse yalnız onları)
  python Tools/make_voices.py fix ad ...       adı verilen cümleler için TAKES deneme üret, Whisper'a dinlet, en doğru söyleneni seç

Şu an oyundaki bütün sesler kayıtlardan kesilir (Tools/cut_voices.py); bu betik yalnız kaydı olmayan yeni bir cümle eklenirse gerekir.
Cümleler toplu üretilir (aynı anda BATCH tane). Her cümle K kez denenir; metni eksiksiz okuyan, süresi doğal
olan deneme kendiliğinden seçilir. Betik internete çıkmaz.
"""
import hashlib, json, os, random, re, sys, time
from pathlib import Path

HOME = Path(os.environ.get("YANKI_SES", Path.home() / "yanki_ses"))
os.environ.update(HF_HOME=str(HOME / "hf"), HF_HUB_OFFLINE="1", HTTP_PROXY="http://127.0.0.1:9", HTTPS_PROXY="http://127.0.0.1:9")      # ağ kapalı
import numpy as np, torch, librosa, soundfile as sf
import torch.nn.functional as F
from scipy.signal import butter, sosfilt, fftconvolve
from safetensors.torch import load_file
import cut_voices

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Assets/Yanki/Audio/Voice"
REFS = HOME / "refs"
SR = 24000
ALL = os.environ.get("HEPSI") == "1"                                 # fix: karakterin sesi değiştiyse eskiyle karşılaştırma, hepsini yenile
K, BATCH, ROOM = 4, 32, int(os.environ.get("ROOM", "8600"))        # Unity açıkken ROOM=4800
DEV, HALF = "cuda", torch.bfloat16

# ad: (perde Hz, formant oranı, canlılık, metne bağlılık, sıcaklık, konuşma hızı)   formant 1.0 = modelin hazır sesi
VOICES = {
    "defne":  (205, 1.16, 0.55, 0.5, 0.75, 1.00), "elif":   (285, 1.34, 0.70, 0.5, 0.80, 1.00),
    "nine":   (178, 1.10, 0.45, 0.35, 0.72, 1.00),
    "riza":   (96, 0.94, 0.45, 0.5, 0.75, 0.96),  "muhtar": (122, 0.96, 0.45, 0.5, 0.75, 1.00),
    "koylu0": (108, 0.98, 0.70, 0.5, 0.80, 0.98), "koylu1": (138, 1.04, 0.70, 0.5, 0.80, 1.00),
    "koylu2": (190, 1.13, 0.70, 0.5, 0.80, 1.00), "bekci0": (118, 0.97, 0.75, 0.5, 0.80, 1.04),
    "bekci1": (146, 1.05, 0.75, 0.5, 0.80, 1.04),
}
# Aynı kişinin başka yerden gelen sesi
ALIAS = {"telsiz": "bekci1", "rizatelsiz": "riza", "duyuru": "bekci0", "saatci": "koylu0"}
SAMPLE = "Bu köyde büyüdüm ben. Sabahları göl sisle kaplanır, öğlene doğru yavaş yavaş dağılır. Çocukken kıyıda oturur, suyun altındaki evleri düşünürdüm."
SAY = [("14 Eylül 1971", "on dört Eylül bin dokuz yüz yetmiş bir"), ("1971'de", "bin dokuz yüz yetmiş birde"), ("1971", "bin dokuz yüz yetmiş bir"), ("14 çay", "on dört çay"), ("3 kahve", "üç kahve"), ("22 çay", "yirmi iki çay"), ("6 çay", "altı çay"),
       ("01.10  ", "Bir on. "), ("02.05  ", "İki sıfır beş. "), ("02.40  ", "İki kırk. "), ("03.17  ", "Üç on yedi. "), ("03.17.", "Üçü on yedi geçe."), ("\"", "")]


RECORDED = {key for table in cut_voices.VOICES.values() for key in table}      # bu cümleler üretilmez, kayıttan kesilir
OLD = {"nine"}           # yaşlı biri acele etmez: her cümleyi ayrı söyler, arada soluk alır (ses sonradan yavaşlatılmaz)


def spoken(t):
    for a, b in SAY:
        t = t.replace(a, b)
    return re.sub(r"[ \t]+", " ", t).strip()


# ---------------------------------------------------------------- model
def load():
    """Modeli yalnız diskteki dosyalardan kurar; hiçbir parça ağa çıkmaz."""
    t0 = time.time()
    import torch.nn.init as init
    for f in ("kaiming_uniform_", "kaiming_normal_", "xavier_uniform_", "xavier_normal_", "normal_", "uniform_", "trunc_normal_", "orthogonal_"):
        setattr(init, f, lambda t, *a, **k: t)                                 # ağırlıklar zaten dosyadan gelecek; rastgele doldurmak boşa zaman
    from chatterbox.models.tokenizers import tokenizer as tk
    tk.ChineseCangjieConverter = lambda *_: None                               # Çince sözlük indirmeye kalkıyor; bize gerekmez
    from chatterbox.mtl_tts import ChatterboxMultilingualTTS, Conditionals
    from chatterbox.models.t3 import T3
    from chatterbox.models.t3.modules.t3_config import T3Config
    from chatterbox.models.s3gen import S3Gen
    from chatterbox.models.voice_encoder import VoiceEncoder
    print(f"kitaplıklar {time.time() - t0:.0f} sn", flush=True)
    m = HOME / "model"
    t3 = T3(T3Config.multilingual()); t3.load_state_dict(load_file(m / "t3_mtl23ls_v3.safetensors")); t3 = t3.eval().to(DEV, HALF)
    ve = VoiceEncoder(); ve.load_state_dict(load_file(m / "ve.safetensors"))
    s3 = S3Gen(); s3.load_state_dict(load_file(m / "s3gen_v3.safetensors"), strict=False)
    conds = Conditionals.load(m / "conds.pt", map_location="cpu")
    tts = ChatterboxMultilingualTTS(t3, s3.eval().to(DEV), ve.eval().to(DEV), tk.MTLTokenizer(str(m / "grapheme_mtl_merged_expanded_v1.json")), DEV, conds=conds.to(DEV))
    print(f"model {time.time() - t0:.0f} sn, ekran kartı {torch.cuda.memory_allocated() / 2**30:.1f} GB", flush=True)
    return tts


def small(t):
    """Türkçe küçük harf: Python 'I' harfini 'i' yapar, 'ışık' yerine 'işık' okunurdu."""
    return t.replace("İ", "i").replace("I", "ı").lower()


def text_tokens(tts, text):
    from chatterbox.mtl_tts import punc_norm
    t = tts.tokenizer.text_to_tokens(small(punc_norm(text)), language_id="tr")
    hp = tts.t3.hp
    return F.pad(F.pad(t, (1, 0), value=hp.start_text_token), (0, 1), value=hp.stop_text_token)[0].long().to(DEV)


def prefix(tts, cond, text, exaggeration):
    """Ses kimliği + duygu + metin: üretimin başladığı girdi. İkinci satır metinsiz halidir (yönlendirme için)."""
    from chatterbox.models.t3.modules.cond_enc import T3Cond
    t3 = tts.t3; tt = text_tokens(tts, text)
    c = T3Cond(speaker_emb=cond.speaker_emb.to(DEV, HALF), cond_prompt_speech_tokens=cond.cond_prompt_speech_tokens.to(DEV), emotion_adv=torch.full((1, 1, 1), exaggeration, device=DEV, dtype=HALF))
    who = t3.prepare_conditioning(c)[0]; te = t3.text_emb(tt[None])[0]; pos = t3.text_pos_emb(tt[None]); pos = pos[0] if pos.dim() == 3 else pos
    return torch.cat([who, te + pos]), torch.cat([who, pos]), len(who), tt


@torch.inference_mode()
def speak_batch(tts, jobs, seed):
    """jobs: [(cond, metin, canlılık, cfg, sıcaklık)] -> [(simgeler, uyum)]. Hepsi aynı anda üretilir.

    uyum: seçilen simgelerin metinli olasılığı, metinsiz olasılığından simge başına ne kadar yüksek (nat)."""
    t3, hp = tts.t3, tts.t3.hp; torch.manual_seed(seed); n = len(jobs)
    pre = [prefix(tts, c, t, e) for c, t, e, _, _ in jobs]; seqs = [p[0] for p in pre] + [p[1] for p in pre]
    bos = (t3.speech_emb(torch.tensor([[hp.start_speech_token]], device=DEV)) + t3.speech_pos_emb.get_fixed_embedding(0))[0]
    L = max(len(s) for s in seqs) + 1; x = torch.zeros(2 * n, L, seqs[0].shape[-1], device=DEV, dtype=HALF); mask = torch.zeros(2 * n, L, dtype=torch.long, device=DEV)
    for i, s in enumerate(seqs): x[i, L - 1 - len(s):L - 1] = s; x[i, L - 1:] = bos; mask[i, L - 1 - len(s):] = 1
    cfg = torch.tensor([[j[3]] for j in jobs], device=DEV); temp = torch.tensor([[j[4]] for j in jobs], device=DEV)
    want = torch.tensor([expected(j[1]) * 25 for j in jobs], device=DEV); limit = int(want.max() * 1.8 + 40)
    seen = torch.zeros(n, hp.speech_tokens_dict_size, dtype=torch.bool, device=DEV); seen[:, hp.start_speech_token] = True
    out, gain = [], torch.zeros(n, device=DEV); alive = torch.ones(n, dtype=torch.bool, device=DEV); count = torch.zeros(n, device=DEV)
    cache = room(len(t3.tfmr.layers), L + limit + 1)
    r = t3.tfmr(inputs_embeds=x, attention_mask=mask, position_ids=(mask.cumsum(1) - 1).clamp(min=0), past_key_values=cache, use_cache=True)
    for step in range(limit):
        lg = t3.speech_head(r.last_hidden_state[:, -1]).float(); a, b = lg[:n], lg[n:]
        l = a + cfg * (a - b); l = torch.where(seen, torch.where(l < 0, l * 2.0, l / 2.0), l)
        l[step < want * 0.35, hp.stop_speech_token] = -1e9
        p = torch.softmax(l / temp, -1); p = p * (p >= 0.05 * p.max(-1, keepdim=True).values); t = torch.multinomial(p, 1)
        t[~alive] = hp.stop_speech_token; stop = t[:, 0] == hp.stop_speech_token
        d = (torch.log_softmax(a, -1) - torch.log_softmax(b, -1)).gather(1, t)[:, 0]; gain += d * alive; count += alive
        out.append(t); alive = alive & ~stop; seen.scatter_(1, t, True)
        if step % 10 == 9 and not alive.any(): break
        e = (t3.speech_emb(t) + t3.speech_pos_emb.get_fixed_embedding(step + 1)).to(HALF); mask = F.pad(mask, (0, 1), value=1)
        r = t3.tfmr(inputs_embeds=torch.cat([e, e]), attention_mask=mask, position_ids=(mask.cumsum(1) - 1)[:, -1:], past_key_values=cache, use_cache=True)
    out = torch.cat(out, 1).cpu(); res = []
    for i in range(n):
        s = out[i]; s = s[s != hp.stop_speech_token]; res.append((s[s < 6561], (gain[i] / count[i]).item()))
    return res


@torch.inference_mode()
def reading(tts, job, tokens):
    """Ses simgeleri metnin üstünde nasıl geziyor? (atlanan harf oranı, geri dönüş sayısı, bittikten sonra kalan süre, bittiği simge)."""
    t3, hp = tts.t3, tts.t3.hp; c, text, ex, _, _ = job; full, _, k, tt = prefix(tts, c, text, ex); m = len(tt); sp = torch.cat([torch.tensor([hp.start_speech_token]), tokens]).to(DEV)
    e = t3.speech_emb(sp[None])[0] + t3.speech_pos_emb.get_fixed_embedding(torch.arange(len(sp), device=DEV)[None])[0]
    got, hooks = [], []
    for layer, head in ((9, 2), (12, 15), (13, 11)): hooks.append(t3.tfmr.layers[layer].self_attn.register_forward_hook(lambda mod, i, o, h=head: got.append(o[1][0, h, -len(sp):, k:k + m].float())))
    old = t3.tfmr.config._attn_implementation; t3.tfmr.config._attn_implementation = "eager"
    try: t3.tfmr(inputs_embeds=torch.cat([full, e.to(HALF)])[None], use_cache=False)
    finally:
        t3.tfmr.config._attn_implementation = old
        for h in hooks: h.remove()
    A = torch.stack(got).mean(0)[1:, 3:-1].cpu().numpy()                       # [START][tr] ve [STOP] dışarıda
    if A.shape[0] < 4: return 1.0, 9, 0.0, len(tokens), []
    A = np.apply_along_axis(lambda v: np.convolve(v, np.ones(3) / 3, "same"), 0, A); path = A.argmax(1); n = A.shape[1]
    hit = np.zeros(n, bool)
    for q in path: hit[max(0, q - 1):q + 2] = True
    # Metnin sonuna varıp orada kaldığı ilk an: model bundan sonra bazen uğultu uydurur, orası kesilecek
    done = next((q for q in np.where(path >= n - 2)[0] if np.median(path[q:q + 12]) >= n - 5), len(path))
    top = np.maximum.accumulate(path[:done + 1]); back = int(((top - path[:done + 1]) > max(6, n * 0.2)).sum())
    # Üç noktaların okunduğu an: orada es verilecek
    dots = [len(text_tokens(tts, text[:q.start()])) - 5 for q in re.finditer(r"\.\.\.(?= )", text)]
    rests = [next((q for q in range(len(path)) if path[q] >= c), None) for c in dots]
    return 1 - hit.mean(), back, (len(path) - done) / 25, done, [q for q in rests if q]


@torch.inference_mode()
def to_wave(tts, take, gen):
    tk = take["tk"][:take["end"] + 45].to(DEV); w, _ = tts.s3gen.inference(speech_tokens=tk, ref_dict=gen); y = w.squeeze(0).float().cpu().numpy()
    # Son hece bittikten sonraki ilk sessizlikte kes
    hop = 240; e = librosa.feature.rms(y=y, frame_length=720, hop_length=hop)[0]; a = int(take["end"] * 960 / hop); quiet = e < np.percentile(e[:a + 8], 90) * 0.10; run = 0
    for i in range(a, len(e)):
        run = run + 1 if quiet[i] else 0
        if run >= 15: return rest(y[:(i - 9) * hop], take["rests"])
    return rest(y[:(a + 55) * hop], take["rests"])


def rest(y, frames, pause=0.42):
    """Üç noktanın geçtiği yerde, en sessiz ana bir es koyar."""
    for q in sorted(frames, reverse=True):
        a, b = max(0, int((q / 25 - 0.22) * SR)), min(len(y), int((q / 25 + 0.45) * SR)); e = np.convolve(y[a:b] ** 2, np.ones(480) / 480, "same") if b - a > 2400 else None
        if e is None: continue
        loud = np.percentile(y ** 2, 95); m = a + int(e.argmin())
        if e.min() > loud * 0.05: continue                                              # orada nefes yok; kelimeyi bölme
        gap = int((e < loud * 0.02).sum()); add = max(0, int(pause * SR) - gap); n = 240; L, R = y[:m].copy(), y[m:].copy()
        if len(L) > n and len(R) > n: L[-n:] *= np.linspace(1, 0, n); R[:n] *= np.linspace(0, 1, n)
        y = np.concatenate([L, np.zeros(add, y.dtype), R])
    return y


def room(layers, size):
    """Konuşma geçmişi için baştan ayrılan yer: her adımda büyütmek ekran kartı belleğini parçalayıp taşırıyordu."""
    from transformers.cache_utils import DynamicCache, DynamicLayer
    class Room(DynamicLayer):
        def update(self, k, v, *a, **kw):
            if not self.is_initialized:
                self.K, self.V = (torch.empty(*x.shape[:2], size, x.shape[3], dtype=x.dtype, device=x.device) for x in (k, v)); self.n = 0; self.is_initialized = True
            m = self.n + k.shape[2]; self.K[:, :, self.n:m] = k; self.V[:, :, self.n:m] = v; self.n = m
            self.keys, self.values = self.K[:, :, :m], self.V[:, :, :m]
            return self.keys, self.values
    c = DynamicCache(); c.layers = [Room() for _ in range(layers)]
    return c


@torch.inference_mode()
def voice_of(tts, wav):
    tts.prepare_conditionals(str(wav), exaggeration=0.5); return tts.conds


def expected(text): return max(0.7, len(text) / 14.5)


def takes_of(tts, jobs, takes, seed, most):
    """Her cümleyi 'takes' kez dener ve notlar: eksiksiz okuyan, süresi doğal, metne uygun olan yüksek not alır."""
    order = sorted(range(len(jobs)), key=lambda i: len(jobs[i][1])); flat = [i for i in order for _ in range(takes)]; got = {i: [] for i in order}; t0 = time.time()
    b = 0
    while b < len(flat):
        # Kısa cümlelerden çok, uzunlardan az: ekran kartı belleği taşmasın
        size = lambda k: len(jobs[flat[k]][1]) + expected(jobs[flat[k]][1]) * 45 + 140
        batch = most
        while batch > 4 and size(min(b + batch, len(flat)) - 1) * batch > ROOM: batch -= 1
        part = flat[b:b + batch]
        for i, (tk, fit) in zip(part, speak_batch(tts, [jobs[i] for i in part], seed + b)):
            if len(tk) < 6: continue
            skip, back, tail, end, rests = reading(tts, jobs[i], tk); dur = min(len(tk), end + 5) / 25; off = abs(np.log(dur / expected(jobs[i][1])))
            got[i].append(dict(tk=tk, score=fit - 6 * skip - 0.12 * min(back, 20) - 1.5 * max(0, off - 0.4) - 0.08 * tail, fit=fit, skip=skip, back=back, tail=tail, dur=dur, end=end, rests=rests))
        b += len(part)
        print(f"  {b}/{len(flat)}  {time.time() - t0:.0f} sn  bellek {torch.cuda.max_memory_reserved() / 2**30:.1f} GB", flush=True)
    return [sorted(got[i], key=lambda d: -d["score"]) for i in range(len(jobs))]


def best_of(*a): return [t[0] for t in takes_of(*a)]


# ---------------------------------------------------------------- ses işleme
def f0(y):
    p, v, _ = librosa.pyin(y, fmin=65, fmax=500, sr=SR, frame_length=2048)
    p = p[~np.isnan(p)]
    return float(np.median(p)) if len(p) else 0.0


def reshape_voice(y, pitch, formant):
    """Perdeyi 'pitch', gırtlak rezonanslarını 'formant' oranında, birbirinden bağımsız değiştirir."""
    z = librosa.effects.pitch_shift(y, sr=SR, n_steps=12 * np.log2(pitch), res_type="soxr_vhq")
    S = librosa.stft(z, n_fft=1024, hop_length=160)
    L = np.log(np.abs(S) + 1e-6); c = np.fft.irfft(L, axis=0); q = 34
    c[q:-q] = 0; env = np.fft.rfft(c, axis=0).real                            # yumuşak zarf
    f = np.arange(env.shape[0]); src = np.clip(f * pitch / formant, 0, len(f) - 1); i = src.astype(int); j = np.minimum(i + 1, len(f) - 1); k = (src - i)[:, None]
    gain = np.clip(env[i] * (1 - k) + env[j] * k - env, -3.0, 3.0)
    return librosa.istft(S * np.exp(gain), hop_length=160, length=len(z))


def band(y, lo, hi, order=4):
    return sosfilt(butter(order, [lo, hi], btype="band", fs=SR, output="sos"), y)


def trim(y):
    y = y - y.mean(); e = librosa.feature.rms(y=y, frame_length=1024, hop_length=256)[0]; on = np.where(e > max(0.004, e.max() * 0.045))[0]
    if len(on) == 0: return y
    a, b = max(0, on[0] * 256 - 700), min(len(y), on[-1] * 256 + 3000); y = y[a:b].copy()
    n = min(480, len(y) // 4); y[:n] *= np.linspace(0, 1, n); m = min(1800, len(y) // 4); y[-m:] *= np.linspace(1, 0, m) ** 1.5
    return y


def level(y, db=-19.5):
    e = librosa.feature.rms(y=y, frame_length=2048, hop_length=512)[0]; act = e[e > e.max() * 0.12]
    y = y * (10 ** (db / 20) / (np.sqrt((act ** 2).mean()) + 1e-9)); lim = 0.89
    return np.where(np.abs(y) > 0.6, np.sign(y) * (0.6 + (lim - 0.6) * np.tanh((np.abs(y) - 0.6) / (lim - 0.6))), y)


def hall(y, seconds, wet, dark, seed=1):
    n = int(SR * seconds); r = np.random.default_rng(seed).normal(size=n) * np.exp(-6.9 * np.arange(n) / n)
    r = sosfilt(butter(2, dark, fs=SR, output="sos"), r); r[: int(0.012 * SR)] = 0; r /= np.sqrt((r ** 2).sum())
    d = np.concatenate([y, np.zeros(int(n * 0.6))]); w = fftconvolve(d, r)[: len(d)]
    return d * (1 - wet) + w * wet


def radio(y, seed):
    g = np.random.default_rng(seed); y = np.tanh(band(level(y), 380, 3000) * 3.2) * 0.5; pad = int(0.10 * SR); y = np.concatenate([np.zeros(pad), y, np.zeros(pad)])
    hiss = band(g.normal(size=len(y)), 500, 3400) * 0.016; click = band(g.normal(size=int(0.045 * SR)), 700, 3200) * 0.22; y = y + hiss; y[: len(click)] += click; y[-len(click):] += click
    return y


def echoes(y, times, gain, dark):
    out = np.concatenate([y, np.zeros(int(SR * (times[-1] + 0.6)))]); w = y
    for i, t in enumerate(times):
        w = sosfilt(butter(2, dark * 0.8 ** i, fs=SR, output="sos"), w); a = int(t * SR); out[a:a + len(w)] += w * gain ** (i + 1)
    return out


def finish(y, voice, key, speed, seed):
    y = sosfilt(butter(2, 70, btype="high", fs=SR, output="sos"), trim(y))
    if abs(speed - 1) > 0.01: y = librosa.effects.time_stretch(y, rate=speed)
    if voice in ("telsiz", "rizatelsiz"): y = radio(y, seed)
    if voice == "duyuru": y = hall(np.tanh(band(level(y), 300, 3600) * 2.4) * 0.5, 0.9, 0.22, 2600)
    y = level(y)
    if "_kurtar" in key: y = level(hall(sosfilt(butter(1, 4800, fs=SR, output="sos"), y), 1.2, 0.20, 2200), -19.5)      # suyun dibinden gelir gibi
    if key.startswith("Seslen_"): y = level(echoes(y, (0.62, 1.22, 1.85), 0.30, 2600), -18)                                # dağ cevap verir
    if key.startswith("Cevap_"): y = level(hall(echoes(sosfilt(butter(1, 4000, fs=SR, output="sos"), y), (0.7, 1.4), 0.32, 2200), 1.5, 0.24, 2200), -21)
    return y.astype(np.float32)


def write(path, y):
    path.parent.mkdir(parents=True, exist_ok=True)
    with sf.SoundFile(str(path), "w", SR, 1, format="OGG", subtype="VORBIS") as f:
        for i in range(0, len(y), 8192): f.write(y[i:i + 8192])


# ---------------------------------------------------------------- karakter sesleri
def make_refs(names):
    REFS.mkdir(exist_ok=True); tts = load(); base_file = REFS / "_taban.wav"
    t = best_of(tts, [(tts.conds.t3, SAMPLE, 0.5, 0.0, 0.7)], 6, 11, 6)[0]                # hazır ses Türkçe konuşsun
    base = trim(to_wave(tts, t, tts.conds.gen)); sf.write(base_file, base, SR); b0 = f0(base); print("hazır ses perdesi", round(b0), "Hz", {k: round(v, 2) for k, v in t.items() if k != "tk"}, flush=True)
    conds = {}
    for n in names:
        hz, form, *_ = VOICES[n]; sf.write(REFS / f"{n}_0.wav", level(reshape_voice(base, hz / b0, form)), SR)
        conds[n] = voice_of(tts, REFS / f"{n}_0.wav")
    # İkinci tur: model, değiştirilmiş sesi kendi temiz sesiyle yeniden söyler; asıl örnek bu olur
    for n in OLD & set(names): old_ref(tts, n, conds[n])
    names = [n for n in names if n not in OLD]
    if not names: return
    best = best_of(tts, [(conds[n].t3, SAMPLE, 0.5, 0.5, 0.7) for n in names], 3, 100, 12)
    for n, d in zip(names, best):
        y = trim(to_wave(tts, d, conds[n].gen)); off = VOICES[n][0] / f0(y)
        if abs(off - 1) > 0.04: y = reshape_voice(y, off, 1.0)                                 # perde kaydıysa hedefe geri çek, tını kalsın
        y = level(y); sf.write(REFS / f"{n}.wav", y, SR)
        print(f"{n:8} hedef {VOICES[n][0]:3} Hz  çıkan {f0(y):3.0f} Hz  {len(y) / SR:4.1f} sn  parlaklık {librosa.feature.spectral_centroid(y=y, sr=SR).mean():.0f}  uyum {d['fit']:.2f} atlama {d['skip']:.2f} geri {d['back']}", flush=True)


def old_ref(tts, name, cond):
    """Yaşlı ses en doğal hâliyle: model örneği iki kez kendi ağzıyla söyler, perdesi hedefe en yakın deneme kalır.
    Çıkan sese hiçbir efekt uygulanmaz; titreme, yavaşlatma ya da perde kaydırma sesi robotlaştırır."""
    text = "Gel yavrum, otur şöyle yanıma. " + SAMPLE
    for turn in (1, 2):
        best = None
        for d in takes_of(tts, [(cond.t3, text, 0.4, 0.4, 0.7)], 6, 40 * turn, 8)[0][:3]:
            y = level(trim(to_wave(tts, d, cond.gen))); note = d["score"] - 4 * abs(np.log2(f0(y) / VOICES[name][0]))
            if best is None or note > best[0]: best = (note, y)
        sf.write(REFS / f"{name}.wav", best[1], SR); cond = voice_of(tts, REFS / f"{name}.wav"); print(f"{name} {turn}. tur {f0(best[1]):.0f} Hz", flush=True)


# ---------------------------------------------------------------- cümleler
def pieces(line):
    """Mektuplar cümle cümle okunur; aradaki sessizlik satır sonuna göre değişir."""
    key, text = line["id"], line["text"]
    if not key.startswith("Mektup_"):
        if line["voice"] not in OLD: return [(spoken(text), 0.0)]
        return [(p.replace("...", ","), 0.34) for p in re.split(r"(?<=[.!?]) +(?=[A-ZÇĞİÖŞÜ])", spoken(text))]
    out = []
    for block in text.split("\n"):
        block = spoken(block)
        if not block: continue
        cur = ""
        for s in re.split(r"(?<=[.!?:]) +", block):
            if cur and len(cur) + len(s) > 150: out.append((cur, 0.28)); cur = s
            else: cur = (cur + " " + s).strip()
        out.append((cur, 0.55))
    return out


def make_lines(names):
    script = json.load(open(ROOT / "Tools/voice_lines.json", encoding="utf8"))["lines"]; mf = HOME / "manifest.json"; done = json.load(open(mf)) if mf.exists() else {}
    seed0 = int(os.environ.get("SEED", "0")); todo = []
    for l in script:
        if l["id"] in RECORDED: continue
        h = hashlib.md5(f"{l['voice']}|{l['text']}|{VOICES[ALIAS.get(l['voice'], l['voice'])]}".encode()).hexdigest()
        if (names and any(l["id"].startswith(n) for n in names)) or (not names and (done.get(l["id"], {}).get("hash") != h or not (OUT / f"{l['id']}.ogg").exists())): todo.append((l, h))
    print(len(todo), "cümle üretilecek", flush=True)
    if not todo: return
    tts = load(); conds = {}
    for v in {ALIAS.get(l["voice"], l["voice"]) for l, _ in todo}:
        conds[v] = voice_of(tts, REFS / f"{v}.wav")
    jobs, where = [], []
    for i, (l, _) in enumerate(todo):
        v = ALIAS.get(l["voice"], l["voice"]); _, _, ex, cfg, temp, _ = VOICES[v]
        for text, gap in pieces(l): jobs.append((conds[v].t3, text, ex, cfg, temp)); where.append((i, gap))
    t0 = time.time(); best = best_of(tts, jobs, K, seed0 * 1000, BATCH); print(f"konuşma simgeleri {time.time() - t0:.0f} sn", flush=True)
    tts.t3.to("cpu"); torch.cuda.empty_cache()                                             # yer aç: dalga üretimi hızlansın
    for i, (l, h) in enumerate(todo):
        v = ALIAS.get(l["voice"], l["voice"]); mine = [(best[j], where[j][1]) for j in range(len(jobs)) if where[j][0] == i]; ys = []
        for d, gap in mine: ys += [trim(to_wave(tts, d, conds[v].gen)), np.zeros(int(gap * SR))]
        y = np.concatenate(ys[:-1]); y = tts.watermarker.apply_watermark(y.astype(np.float32), sample_rate=SR)      # yapay ses damgası
        y = finish(y, l["voice"], l["id"], VOICES[v][5], i); write(OUT / f"{l['id']}.ogg", y); w = min((d for d, _ in mine), key=lambda d: d["score"])
        done[l["id"]] = {"hash": h, "sure": round(len(y) / SR, 2), **{k: round(float(w[k]), 2) for k in ("score", "fit", "skip", "back", "tail")}}
        if i % 20 == 19: print(f"  ses {i + 1}/{len(todo)}  {time.time() - t0:.0f} sn", flush=True)
        json.dump(done, open(mf, "w"), indent=0)
    print(f"bitti {time.time() - t0:.0f} sn", flush=True)
    text = {l["id"]: l["text"] for l, _ in todo}
    for k, d in sorted(((l["id"], done[l["id"]]) for l, _ in todo), key=lambda x: x[1]["score"])[:16]: print("  zayıf?", k, {a: b for a, b in d.items() if a != "hash"}, text[k][:60])


def fix_lines(names):
    """Seçimi kulağa bırakır: denemeler yazıya dökülür, asıl cümleye en yakın olan kalır. Eski dosya daha iyiyse ona dokunulmaz."""
    from check_voices import Ear, difference, echo
    script = [l for l in json.load(open(ROOT / "Tools/voice_lines.json", encoding="utf8"))["lines"] if l["id"] not in RECORDED and any(l["id"].startswith(n) for n in names)]
    takes, keep, seed = int(os.environ.get("TAKES", "12")), int(os.environ.get("KEEP", "7")), int(os.environ.get("SEED", "1")); tts = load(); t0 = time.time()
    who = lambda l: ALIAS.get(l["voice"], l["voice"]); conds = {v: voice_of(tts, REFS / f"{v}.wav") for v in {who(l) for l in script}}
    jobs, where = [], []
    for i, l in enumerate(script):
        v = who(l); _, _, ex, cfg, temp, _ = VOICES[v]
        for text, gap in pieces(l): jobs.append((conds[v].t3, text, ex, cfg, temp)); where.append((i, gap))
    # Denemelerin yarısı karakterin kendi ayarıyla, yarısı daha sakin ve metne daha bağlı söylenir
    calm = [(c, t, ex * 0.75, cfg + 0.25, temp - 0.12) for c, t, ex, cfg, temp in jobs]; pool = [a + b for a, b in zip(takes_of(tts, jobs, takes - takes // 2, seed * 1000, BATCH), takes_of(tts, calm, takes // 2, seed * 1000 + 500, BATCH))]
    pool = [sorted(p, key=lambda d: -d["score"]) for p in pool]
    tts.t3.to("cpu"); torch.cuda.empty_cache(); print(f"{len(jobs)} parça, {takes} deneme: {time.time() - t0:.0f} sn", flush=True)
    waves, texts, back = [], [], []
    for j, ts in enumerate(pool):
        l = script[where[j][0]]; v = who(l)
        for t in ts[:keep]:
            t["y"] = trim(to_wave(tts, t, conds[v].gen)); dry = l["id"].startswith(("Seslen_", "Cevap_"))
            y = level(t["y"]) if dry else finish(t["y"], l["voice"], l["id"], VOICES[v][5], where[j][0])      # oyunda duyulacak hâliyle dinlenir
            waves.append(librosa.resample(y.astype(np.float32), orig_sr=SR, target_sr=16000)); texts.append(jobs[j][1]); back.append(t)
    who_is = lambda y: (lambda e: e / np.linalg.norm(e))(tts.ve.embeds_from_wavs([y], sample_rate=16000).mean(0)); owner = {v: who_is(librosa.load(REFS / f"{v}.wav", sr=16000)[0]) for v in conds}
    for t, w, l in zip(back, waves, [script[where[j][0]] for j, ts in enumerate(pool) for _ in ts[:keep]]): t["like"] = float(who_is(w) @ owner[who(l)])
    print(f"{len(waves)} deneme seslendirildi: {time.time() - t0:.0f} sn", flush=True); mark = tts.watermarker; gen = tts.s3gen.to("cpu"); torch.cuda.empty_cache()
    ear = Ear(); order = sorted(range(len(waves)), key=lambda k: len(waves[k])); heard = {}
    for i in range(0, len(order), 8): heard.update(zip(order[i:i + 8], ear.hear([waves[k] for k in order[i:i + 8]])))
    for k, d in enumerate(ear.doubt(waves, texts)): back[k].update(h=heard[k], fark=difference(texts[k], heard[k]), note=d + 3 * difference(texts[k], heard[k]) - 0.05 * back[k]["score"] + 2 * max(0, 0.80 - back[k]["like"]))
    print(f"dinlendi: {time.time() - t0:.0f} sn", flush=True); new = 0
    for i, l in enumerate(script):
        v = who(l); mine = [(min(pool[j][:keep], key=lambda t: t["note"]), where[j][1]) for j in range(len(jobs)) if where[j][0] == i]; ys = []
        for d, gap in mine: ys += [d["y"], np.zeros(int(gap * SR))]
        y = mark.apply_watermark(np.concatenate(ys[:-1]).astype(np.float32), sample_rate=SR); y = finish(y, l["voice"], l["id"], VOICES[v][5], i)
        path = OUT / f"{l['id']}.ogg"; a, b = librosa.load(path, sr=16000)[0] if path.exists() else np.zeros(16000, np.float32), librosa.resample(y, orig_sr=SR, target_sr=16000); text = spoken(l["text"])
        if len(a) > 29 * 16000 or len(b) > 29 * 16000: ha, hb = ear.hear_long(a), ear.hear_long(b); da = db = 0.0
        else: (ha, hb), (da, db) = ear.hear([a, b]), ear.doubt([a, b], [text, text])
        gap = echo if l["id"].startswith(("Seslen_", "Cevap_")) else difference; fa, fb = gap(l["text"], ha), gap(l["text"], hb); sa, sb = float(who_is(a) @ owner[v]), float(who_is(b) @ owner[v]); far = lambda s: 2 * max(0, 0.80 - s); better = ALL or not path.exists() or db + 3 * fb + far(sb) < da + 3 * fa + far(sa) - 0.02
        if better: write(path, y); new += 1
        print(f"{'YENI' if better else 'eski'} {l['id']:18} fark {fa:.2f}->{fb:.2f}  suphe {da:.2f}->{db:.2f}  benzerlik {sa:.2f}->{sb:.2f}  {(hb if better else ha)[:80]}", flush=True)
    print(f"{new}/{len(script)} cümle yenilendi, {time.time() - t0:.0f} sn", flush=True)


if __name__ == "__main__":
    what, names = (sys.argv[1] if len(sys.argv) > 1 else "lines"), sys.argv[2:]
    {"refs": lambda: make_refs(names or list(VOICES)), "fix": lambda: fix_lines(names), "lines": lambda: make_lines(names)}[what]()
