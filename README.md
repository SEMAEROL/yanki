# YANKI

**CSE 4213 Game Programming, dönem projesi · 3B parkur · Unity 6.3 LTS (6000.3.31f1), HDRP**

1971'de baraj suyu altında kalan Yankı köyü, su bir geceliğine çekilince ortaya çıkar. Defne, ninesinin son isteği için köye iner: beş lambayı yakacak, elli yıldır orada bekleyen küçük Elif'i bulacak ve su geri gelmeden saat kulesine çıkacaktır. Yanan her lambanın çevresinde dünya 1971'e döner: evler onarılır, ot biter, güneş açar. Işıkta ninesi de vardır: hikâyeyi o anlatır, yolu o gösterir.

Üçüncü şahıs gizlilik ve keşif oyunu. Yolu bilen biri yaklaşık 6 dakikada bitirir; ilk oynayışta 8–12 dakika sürmesi beklenir.

## Çalıştırma

- **Oyun:** [Releases](https://github.com/SEMAEROL/yanki/releases/latest) bölümünden `YANKI-Windows.zip` dosyasını indir, bir klasöre çıkar ve `YANKI.exe` dosyasını çalıştır (Windows 64 bit).
- **Proje:** Unity Hub'da klasörü 6000.3.31f1 ile aç, `Assets/Yanki/Scenes/Yanki.unity` sahnesini oynat. Dokular Git LFS ile saklanır; klonladıktan sonra `git lfs pull` gerekir.
- **Kod anlatımı:** [KOD_REHBERI.md](KOD_REHBERI.md)

## Kontroller

| Tuş | İş |
|---|---|
| W A S D, fare | Yürü, bak |
| Shift | Koş (gürültülü) |
| Ctrl veya C | Eğil (sessiz) |
| Boşluk | Zıpla |
| E (basılı tut) | Lamba yak, kapı aç, eşya al, konuş |
| F | Feneri aç, kapat (Suskunları ürkütür, Bekçiler görür) |
| Q | Seslen: birkaç saniye 1971'i gösterir, hedefi ekranda işaretler, herkes duyar |
| Sağ fare tuşu (basılı tut, bırak) | Taş at |
| M | Ninenin haritası (oyun durur). Küçük harita sağ üst köşededir |
| Tab | Mektuplar. E, Esc ya da Tab kapatır, sağ ve sol ok öteki mektuplara geçer |
| Esc | Duraklat |

## Oynanış

1. Lambaları yak. Her lamba aynı zamanda kayıt noktasıdır ve içinde canın yenilenir. **Ninen** ışıkta yanına gelir, hikâyeyi anlatır ve gidilecek yönü gösterir. Takılırsan yanına dönüp E ile konuş: duruma göre ipucu verir.
2. **Suskunlar** görmez, duyar. Eğil, taşla şaşırt ya da fenerle geri it. Işık onlara değince yardım ister, adlarını hatırlar ve 1971'deki hayatlarına dönerler.
3. **Bekçiler** duymaktan çok görür. Suskunlardan korkarlar; ikisini birbirine düşürebilirsin.
4. Köprü yalnız 1971'de sağlamdır; önce yanındaki lamba yanmalıdır.
5. Yukarı mahallenin kapısı elektrikle kilitlidir. Ampullü kablo kapıdan bekçi kampındaki jeneratöre gider; jeneratör susunca kapı açılır. Ninenin evi solda, kapısında fener yanan evdir. İçindeki anahtar okulun kapısını açar.
6. Elif'i bul, son lambayı yak, sudan önce kulenin tepesine çık ve işaret ateşini yak.

**Kazanma:** işaret ateşini yakmak. **Kaybetme:** üç canı bitirmek ya da boğulmak.

## Rubrik karşılıkları

Yollar `Assets/Yanki/Scripts/` altındadır.

| Ölçüt | Projedeki karşılığı | Dosyalar |
|---|---|---|
| **NPC ve düşman yapay zekâsı (25)** | Dört NPC türü, hepsi `NavMeshAgent`. Bekçi 8 durum (Patrol, Suspicious, Investigate, Chase, Attack, Search, Flee, Stagger), Suskun 9 durum, Elif 7 durum, Nine 7 durum. Görüş konisi ve `Linecast` ile görme, gürültü sistemiyle duyma, alarmla haberleşme, takılma kurtarma. Yürüyüş animasyonu ajanın gerçek hızını izler | `AI/` |
| **Oyuncu ve kamera (15)** | Input System, `CharacterController`; yürüme, koşma, eğilme, zıplama, yokuş ve kayma. Cinemachine üçüncü şahıs kamera, duvar çözücü, nişan ve koşu mesafesi | `Player/PlayerMotor.cs`, `Player/CameraRig.cs`, `Data/Kontroller.inputactions` |
| **Oyun döngüsü (10)** | Ana menü, giriş, oyun, duraklatma, yenilgi, son; kayıt noktasından devam ve baştan başlama tek yöneticiden geçer | `Core/GameManager.cs`, `Core/ObjectiveDirector.cs` |
| **Bölüm tasarımı (10)** | Tek kesintisiz bölüm: iskele ve göl dibi, dere ve köprü, meydan, bekçi kampı, yukarı mahalle, okul, saat kulesi. Lambalar yolu gösterir, NavMesh köyün tamamını ve kule merdivenini kapsar | `Scenes/Yanki.unity`, `Editor/World/` |
| **Fizik ve etkileşim (8)** | Rigidbody taş; itilince devrilip ses çıkaran 17 eşya (Suskunlar duyar), tetik alanları, katmanlar, ışın sorguları. Etkileşimler: lamba, kapı, jeneratör, çan, anahtar, mektup, gaz, taş, işaret ateşi. Dere akıntısı ve yükselen su | `Interaction/`, `World/NoisyProp.cs`, `World/RiverCurrent.cs`, `World/RisingWater.cs` |
| **Arayüz (7)** | Olaylarla güncellenen HUD, hedef ve nasıl ulaşılacağı, hedef işareti, köyün verisinden çizilen harita ve küçük harita (yanan lambaların çevresi renklenir), NPC başı üstü göz ve etkileşim ipucu dünya uzayında, konuşma balonları, ayarlar, mektup defteri | `UI/` |
| **Animasyon ve geri bildirim (8)** | Blend tree yürüyüş, eylem durumları, ters kinematik (uzanma, yüz kapama, bakış), hasar sarsıntısı, kıvılcım, alev, post-process hacimleri | `AI/NpcAnimator.cs`, `Player/PlayerAnimator.cs`, `UI/ScreenEffects.cs` |
| **Ses (5)** | Duruma göre geçişen müzik katmanları, 3B ses kaynakları, zemine göre ayak sesi, ses ve müzik ayarı. 160 seslendirilmiş Türkçe cümle: konuşanın ağzından 3B gelir, çene sesle oynar, aynı anda yalnız bir kişi konuşur, konuşma sırasında mikser müziği ve dünya seslerini kısar | `Audio/`, `Core/VoiceFloor.cs`, `Core/DialogueDirector.cs`, `AI/Speaker.cs`, `AI/Barks.cs` |
| **Kod mimarisi (7)** | Küçük bileşenler, `ScriptableObject` ayarları, `GameEvents` olayları, arayüzler (`IInteractable`, `IDamageable`, `IAlertable`), adımları izlenebilen Git geçmişi | hepsi |
| **Build ve performans (5)** | Windows build; ölçümler aşağıda | `World/QualityController.cs` |

Denge sayıları kod değişmeden Inspector'dan ayarlanır: `Assets/Yanki/Data/` içindeki `Oyuncu`, `Bekci`, `Suskun`, `Elif` dosyaları.

## Performans

Windows sürümü, 1920×1080, varsayılan kalite, RTX 3060 Laptop (6 GB) ve i7-12700H ile ölçüldü. Ölçümü oyunun kendisi yapar: `YANKI.exe -benchmark`.

| Yer | Ortalama | En yavaş %1 |
|---|---|---|
| Ana menü | 110 fps | 98 fps |
| Beş lamba, gece | 131–157 fps | 81–103 fps |
| Beş lamba, 1971 görünümü | 106–142 fps | 71–93 fps |

- En uzun tek kare, ilk lamba yandığı anda 171 ms'dir. Diğer duraklarda 20 ms'yi geçmez.
- En yüksek bellek kullanımı yaklaşık 1,1 GB'tır.
- Aynı ölçümde 27 NPC'nin tamamı NavMesh üzerindeydi, takılan olmadı ve günlükte hata çıkmadı.

## Yapay zekâ kullanımı

Bu projede yapay zekâ kullanıldı ve bunu açıkça belirtiyorum. Oynanış kodu, **NPC yapay zekâsı dahil**, bölüm kurucu araçlar, evleri Blender'da modelleyen betik, shader'lar ve ses betikleri Claude (Anthropic) ile yazıldı. **Oyundaki 160 konuşma sesinin hepsi yapaydır:** [ElevenLabs](https://elevenlabs.io) (elevenlabs.io) ile hazırlanan 30 kayıttan kesildi: Nine 38, köylüler 33, bekçiler 27, Defne 24, Elif 22, Rıza Kaptan 10, köyde bulunan yazılar 6. Söylenişleri [Whisper](https://huggingface.co/openai/whisper-large-v3-turbo) (OpenAI, MIT) konuşma tanıma modeliyle denetlendi; bu model oyunun içinde yoktur. Hikâye, "Karasu: Su Çekilince" adlı tarayıcı oyunundan (maymunakli.com/oyunlar/karasu-opus) esinlenir; ondan kod, görsel ya da ses alınmadı. Kodun nasıl çalıştığı [KOD_REHBERI.md](KOD_REHBERI.md) dosyasında anlatılır.

## Kullanılan varlıklar

| Varlık | Kaynak | Lisans |
|---|---|---|
| Modeller, yüzey dokuları, gökyüzü (`qwantani_moonrise_puresky`) | [Poly Haven](https://polyhaven.com) | CC0 |
| Karakterler ve hareket kayıtları | [Microsoft Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox) | MIT (`Art/Characters/ROCKETBOX_LICENSE.md`) |
| Konuşma sesleri (`Audio/Voice/`) | [ElevenLabs](https://elevenlabs.io) (elevenlabs.io) ile üretildi, `Tools/cut_voices.py` ile cümlelere bölündü | [ElevenLabs koşulları](https://elevenlabs.io/docs/help-center/legal/can-i-publish-the-content-i-generate-on-the-platform): ticari olmayan kullanım, kaynak belirtilir |
| Alegreya, Barlow Condensed yazı tipleri | [Google Fonts](https://fonts.google.com) | SIL OFL 1.1 (`Art/Fonts/`) |
| Unity paketleri: HDRP, Cinemachine, AI Navigation, Input System, TextMesh Pro | Unity | Unity Companion License |

Poly Haven modelleri: Assets/Yanki/Art/Models klasöründeki her klasör, sitedeki aynı adlı varlıktır. Dokular da dosya adlarıyla aynıdır.

Hazır şablon veya oyun kiti kullanılmadı. Arazi, evlerin 1971'deki hâli, kule, köprü, çeşme, sandal, ağaçlar ve otlar `Assets/Yanki/Editor/World/` içindeki kodla; evlerin bu geceki harabeleri [Blender](https://www.blender.org) içinde çalışan `Tools/Blender/ev.py` betiğiyle (yüzeyleri yine Poly Haven dokularıdır); bütün efekt ve müzik `Tools/make_audio.py` ile; konuşmalar kayıtlardan `Tools/cut_voices.py` ile (söylenişleri `Tools/check_voices.py` denetler); ninenin yaşlı yüzü ve kumaşları `Tools/make_nine.py`, Elif'in önlüğü ve saç rengi `Tools/make_elif.py` ile (ikisi de Rocketbox karakterlerinden türetildi); harita `Editor/World/MapGen.cs` ile, tabelalar `Tools/make_signs.py` ile; alev ve arayüz simgeleri `Tools/make_flame.py` ve `Tools/make_icons.py` ile üretildi.
