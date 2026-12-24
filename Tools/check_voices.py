"""Konuşma seslerinin söyleniş testi: her ses dosyası yazıya dökülür, asıl cümleyle harf harf karşılaştırılır.

Motor: Whisper large-v3-turbo (OpenAI, MIT), bilgisayarda çevrimdışı çalışır; ses dışarı çıkmaz.
Tanıyıcıya cümle gösterilmez, yalnız dilin Türkçe olduğu söylenir. Fark oranı 0 = harfi harfine aynı.

  python Tools/check_voices.py [ad ...]        ad verilirse yalnız o adla başlayanlar
"""
import json, os, re, sys, time
from pathlib import Path

HOME = Path(os.environ.get("YANKI_SES", Path.home() / "yanki_ses"))
os.environ.update(HF_HOME=str(HOME / "hf"), HF_HUB_OFFLINE="1", HF_HUB_DISABLE_PROGRESS_BARS="1", TRANSFORMERS_VERBOSITY="error", HTTP_PROXY="http://127.0.0.1:9", HTTPS_PROXY="http://127.0.0.1:9")      # ağ kapalı
import librosa, numpy as np, torch

ROOT = Path(__file__).resolve().parent.parent
VOICE = ROOT / "Assets/Yanki/Audio/Voice"
BATCH, LIMIT = int(os.environ.get("BATCH", "8")), 0.10
sys.path.insert(0, str(ROOT / "Tools"))


ONES, TENS = "sıfır bir iki üç dört beş altı yedi sekiz dokuz".split(), " on yirmi otuz kırk elli altmış yetmiş seksen doksan".split(" ")


def words(n):
    """1971 -> bin dokuz yüz yetmiş bir (tanıyıcı sayıları rakamla yazar)."""
    out = []
    for size, name in ((1000, "bin"), (100, "yüz")):
        if n >= size: out += ([] if n // size == 1 else [words(n // size)]) + [name]; n %= size
    if n >= 10: out.append(TENS[n // 10]); n %= 10
    return " ".join(out + ([ONES[n]] if n or not out else []))


def plain(t):
    """Yalnız harfler: büyük-küçük, noktalama ve şapka farkı sayılmaz."""
    t = re.sub(r"\b(\d{1,2})[.:]0(\d)\b", r"\1 0 \2", t); t = re.sub(r"\b(\d{1,2})[.:](\d\d)\b", r"\1 \2", t)
    t = re.sub(r"\d+", lambda m: words(int(m[0])), t).replace("İ", "i").replace("I", "ı").lower()
    for a, b in ("âa", "îi", "ûu"): t = t.replace(a, b)
    return re.sub(r"\s+", " ", re.sub(r"[^a-zçğıöşü0-9 ]+", " ", t.replace("'", "").replace("’", ""))).strip()


def distance(a, b):
    p = list(range(len(b) + 1))
    for i, x in enumerate(a, 1):
        q = [i]
        for j, y in enumerate(b, 1): q.append(min(p[j] + 1, q[-1] + 1, p[j - 1] + (x != y)))
        p = q
    return p[-1]


def difference(want, got):
    a, b = plain(want).replace(" ", ""), plain(got).replace(" ", "")
    return distance(a, b) / max(1, len(a))


def echo(want, got):
    """Dağdan dönen yankı aynı sözü tekrar yazdırır; ilk söyleyiş sayılır."""
    a, b = plain(want).replace(" ", ""), plain(got).replace(" ", "")
    return min(distance(a, b[:n]) for n in range(max(1, len(a) - 2), len(a) + 3)) / len(a)


class Ear:
    def __init__(self):
        from transformers import WhisperForConditionalGeneration, WhisperProcessor
        from transformers.utils import logging
        logging.disable_progress_bar()
        m = str(HOME / "whisper"); self.p = WhisperProcessor.from_pretrained(m)
        self.m = WhisperForConditionalGeneration.from_pretrained(m, dtype=torch.float16).to("cuda").eval()

    @torch.inference_mode()
    def hear(self, waves):
        f = self.p.feature_extractor(waves, sampling_rate=16000, return_tensors="pt").input_features.to("cuda", torch.float16)
        most = int(max(len(w) for w in waves) / 16000 * 9) + 12                       # konuşulabilecekten çoğunu yazmasın (kısa seste aynı sözü döndürüyor)
        ids = self.m.generate(f, language="tr", task="transcribe", num_beams=3, max_new_tokens=min(most, 400))
        return [t.strip() for t in self.p.batch_decode(ids, skip_special_tokens=True)]

    @torch.inference_mode()
    def doubt(self, waves, texts):
        """Asıl cümle bu sese ne kadar uzak? Harf parçası başına ortalama şaşırma (nat) ile en kötü parçanın karışımı; küçük iyidir."""
        tk = self.p.tokenizer; head = tk.convert_tokens_to_ids(["<|startoftranscript|>", "<|tr|>", "<|transcribe|>", "<|notimestamps|>"]); out = []
        for i in range(0, len(waves), BATCH):
            part = [head + tk(" " + t.replace("\n", " "), add_special_tokens=False).input_ids + [tk.eos_token_id] for t in texts[i:i + BATCH]]; L = max(map(len, part))
            ids = torch.tensor([p + [tk.eos_token_id] * (L - len(p)) for p in part], device="cuda")
            f = self.p.feature_extractor(waves[i:i + BATCH], sampling_rate=16000, return_tensors="pt").input_features.to("cuda", torch.float16)
            lp = torch.log_softmax(self.m(input_features=f, decoder_input_ids=ids[:, :-1]).logits.float(), -1).gather(2, ids[:, 1:, None])[..., 0]
            for p, l in zip(part, lp):
                d = -l[len(head) - 1:len(p) - 1]; out.append((d.mean() + 0.15 * d.max()).item())
        return out

    def hear_long(self, y):
        """30 saniyeden uzun kayıt, sessiz yerlerinden bölünür."""
        parts, n = [], 27 * 16000
        while len(y) > 29 * 16000:
            e = librosa.feature.rms(y=y[n - 10 * 16000:n], frame_length=3200, hop_length=800)[0]; c = n - 10 * 16000 + int(e.argmin()) * 800
            parts.append(y[:c]); y = y[c:]
        return " ".join(self.hear(parts + [y]))


def main(names):
    from make_voices import spoken
    lines = [l for l in json.load(open(ROOT / "Tools/voice_lines.json", encoding="utf8"))["lines"] if not names or any(l["id"].startswith(n) for n in names)]
    t0 = time.time(); ear = Ear(); print(f"model {time.time() - t0:.0f} sn", flush=True)
    wave = {l["id"]: librosa.load(VOICE / f"{l['id']}.ogg", sr=16000)[0] for l in lines}; heard = {}
    short = sorted((k for k in wave if len(wave[k]) <= 29 * 16000), key=lambda k: len(wave[k]))
    for i in range(0, len(short), BATCH):
        part = short[i:i + BATCH]; heard.update(zip(part, ear.hear([wave[k] for k in part])))
        if i % (BATCH * 5) == 0: print(f"  {len(heard)}/{len(wave)}  {time.time() - t0:.0f} sn", flush=True)
    for k in wave:
        if k not in heard: heard[k] = ear.hear_long(wave[k])
    texts = {l["id"]: spoken(l["text"]) for l in lines}; doubt = dict(zip(short, ear.doubt([wave[k] for k in short], [texts[k] for k in short]))); out = []
    for l in lines:
        h = heard[l["id"]]; d = min(difference(l["text"], h), difference(spoken(l["text"]), h))
        if l["id"].startswith(("Seslen_", "Cevap_")): d = echo(l["text"], h)
        out.append(dict(id=l["id"], voice=l["voice"], fark=round(d, 3), suphe=round(doubt.get(l["id"], 0), 2), sure=round(len(wave[l["id"]]) / 16000, 1), metin=l["text"], duyulan=h))
    out.sort(key=lambda x: -x["fark"]); f = ROOT / "TestOutput/voice_check.json"; f.parent.mkdir(exist_ok=True)
    old = json.load(open(f, encoding="utf8")) if names and f.exists() else []; ids = {o["id"] for o in out}
    json.dump(sorted([o for o in old if o["id"] not in ids] + out, key=lambda x: -x["fark"]), open(f, "w", encoding="utf8"), ensure_ascii=False, indent=1)
    bad = [o for o in out if o["fark"] > LIMIT]
    print(f"{len(out)} ses, {time.time() - t0:.0f} sn. Harfi harfine aynı: {sum(o['fark'] == 0 for o in out)}, yüzde {LIMIT * 100:.0f}'ten çok farklı: {len(bad)}, ortalama fark yüzde {100 * np.mean([o['fark'] for o in out]):.1f}")
    for o in out:
        if o["fark"] > 0.04: print(f"{o['fark']:.2f} {o['suphe']:.2f} {o['id']} ({o['voice']})\n     yazılan : {spoken(o['metin'])}\n     duyulan : {o['duyulan']}")


if __name__ == "__main__": main(sys.argv[1:])
