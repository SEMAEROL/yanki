# YANKI kod rehberi

Bu rehber, projeyi hocaya canlı anlatabilmen için yazıldı. Sırayla oku: önce genel yapı, sonra yapay zekâ, sonra diğer sistemler. Her bölümün sonunda açıp bakman gereken dosya var. En sonda sorulabilecek sorular ve elini alıştıracak küçük denemeler bulunur.

Yollar `Assets/Yanki/Scripts/` altındadır.

## 1. Genel yapı

Kod altı klasöre ayrılır:

| Klasör | Görevi |
|---|---|
| `Core` | Oyunun durumu, hedef sırası, konuşma sırası, söz hakkı, olaylar, ara sahneler |
| `Player` | Hareket, kamera, can, fener, taş, seslenme |
| `AI` | NPC duyuları, durum makinesi, Bekçi, Suskun, Elif, Nine, NPC'lerin konuşması |
| `World` | Hatıra (1971) alanı, su, dere, devrilen eşyalar |
| `Interaction` | Lamba, kapı, jeneratör, çan, toplanan eşyalar |
| `UI`, `Audio` | Göstergeler, harita, menüler, müzik ve ayak sesi |

Üç kural her yerde geçerlidir:

1. **Her bileşen tek iş yapar.** `PlayerMotor` yalnız bedeni yürütür, ses çıkarmayı ya da canı bilmez.
2. **Sistemler birbirini doğrudan çağırmaz, olay yayınlar.** `PlayerHealth` canın değiştiğini `GameEvents.RaiseHealth` ile duyurur. HUD bu olayı dinler. `PlayerHealth`, HUD'un var olduğunu bile bilmez.
3. **Sayılar kodda değil, ayar dosyalarındadır.** `Assets/Yanki/Data/` içindeki `Oyuncu`, `Bekci`, `Suskun` ve `Elif` birer `ScriptableObject`'tir. Hızı değiştirmek için kod derlemek gerekmez.

## 2. Oyun durumu

`Core/GameManager.cs` oyunun hangi aşamada olduğunu tutar:

```mermaid
stateDiagram-v2
    Menu --> Intro: Köye in
    Intro --> Playing: süre doldu ya da Esc
    Playing --> Paused: Esc
    Paused --> Playing: Esc
    Playing --> Map: M
    Map --> Playing: M ya da Esc
    Playing --> GameOver: can bitti ya da boğuldu
    GameOver --> Playing: son lambadan devam
    Playing --> Ending: işaret ateşi yandı
    Paused --> Menu: ana menüye dön
```

Bütün geçişler `SetState` metodundan geçer. Bu metot duraklatmada ve haritada zamanı durdurur (`Time.timeScale`), fare imlecini açar ya da kilitler ve `StateChanged` olayını yayınlar. Menüler, HUD ve müzik bu olayı dinleyip kendini ayarlar.

`Core/ObjectiveDirector.cs` hikâyenin sırasını bilir: beş lambanın listesi, her birinin hedef yazısı, ipucu yazısı ve replikleri. Bütün lambalar yanıp Elif bulununca kardeşlerin konuşmasının bitmesini bekler, seli başlatır ve kulenin ateşini kullanıma açar.

**Yol kapalıysa hedef değişir.** Her lamba adımında isteğe bağlı bir `gate` (kapı) ve `unlocker` (onu açan şey) vardır. Sıradaki hedef şöyle seçilir:

```mermaid
flowchart TD
    A[Yakılmamış ilk lamba] --> B{Önünde kilitli kapı var mı?}
    B -- evet --> C[Hedef: kapıyı açan şey<br/>jeneratör ya da anahtar]
    B -- hayır --> D{Son lamba ve Elif bulunmadı mı?}
    D -- evet --> E[Hedef: Elif]
    D -- hayır --> F[Hedef: lamba]
```

`CurrentTarget()` bu hedefin konumunu verir. Ekrandaki hedef yazısı, Q ile çıkan işaret (`UI/TargetMarkerView.cs`), haritadaki kırmızı halka, Elif'in yol göstermesi ve ninenin eliyle gösterdiği yön hep aynı metodu kullanır; bu yüzden birbirleriyle çelişmezler.

**Kayıt noktası:** Lamba yanınca `GameManager.OnLampLit` o lambanın yanındaki noktayı saklar. `ContinueFromCheckpoint` oyuncuyu oraya koyar, canını doldurur, suyu geri çeker ve NPC'leri başlangıç yerlerine yollar. Yanan lambalar sönmez.

## 3. Yapay zekâ

Projenin en önemli kısmı burasıdır (25 puan). Beş parçadan oluşur.

### 3.1 Durum makinesi (`AI/StateMachine.cs`)

Her davranış ayrı bir sınıftır ve üç metodu vardır: `Enter` (duruma girerken bir kez), `Tick` (her kare), `Exit` (çıkarken bir kez). `StateMachine` aynı anda tek durumu çalıştırır.

`Change` çağrıldığında geçiş hemen yapılmaz, `pending` alanında bekler ve bir sonraki `Tick` başında uygulanır. Böylece bir durum kendi `Tick`'inin ortasında silinmez.

### 3.2 Ortak gövde (`AI/NpcBrain.cs`)

Bekçi, Suskun, Elif ve Nine bu sınıftan türer. İçinde `NavMeshAgent`, duyular ve durum makinesi vardır. Her karede iki şey yapar:

- `Think()`: durumdan bağımsız, öncelikli kararlar. Örneğin bekçi hangi durumda olursa olsun yakınında Suskun görürse kaçar.
- `Machine.Tick()`: o anki durumun davranışı.

Durumlar yürümek için `GoTo`, durmak için `Halt`, dönmek için `Face` kullanır. `GoTo` hedefi önce `NavMesh.SamplePosition` ile yürünebilir en yakın noktaya çeker.

### 3.3 Duyular

**Görme** (`AI/VisionSensor.cs`) saniyede on kez şu sırayla denetler:

1. Oyuncu menzilde mi? Menzil `viewDistance * Visibility` kadardır. Eğilmek görünürlüğü yarıya indirir, yanan fener 1,7 katına çıkarır.
2. Görüş konisinin içinde mi? Bakış yönüyle oyuncuya giden yön arasındaki açı ölçülür (`Vector3.Angle`).
3. Arada duvar var mı? Göğse ve başa birer `Physics.Linecast` atılır.

Sonuç 0 ile 1 arasında bir güçtür. Yakın ve tam karşıdaki oyuncu yüksek değer verir.

**Farkındalık** (`Awareness`): Bekçi seni görür görmez kovalamaz. Görüş gücü biriktikçe gösterge dolar. 0,3'ü geçince şüphelenir, 1 olunca kovalar. Görmediğinde yavaşça boşalır. Başının üstündeki işaret bu değeri gösterir.

**Duyma** (`AI/NoiseSystem.cs`, `AI/HearingSensor.cs`): Gürültü çıkaran her şey `NoiseSystem.Emit(konum, yarıçap, tür, kaynak)` çağırır. Menzildeki kulaklar haber alır. Arada duvar varsa menzil %60'a düşer. Adımın yarıçapı eğilirken 1,6 m, yürürken 6,5 m, koşarken 15 m'dir.

**Haberleşme** (`AI/AlertNetwork.cs`): Bir bekçi seni bulunca düdük çalar, `alertRadius` içindeki diğer bekçilere yerini bildirir. Düdük aynı zamanda gürültüdür, yani Suskunları da çeker.

### 3.4 Bekçi: görerek avlanır (`AI/Guard/`)

```mermaid
stateDiagram-v2
    Patrol --> Suspicious: farkındalık > 0,3 ya da ses
    Suspicious --> Chase: farkındalık = 1
    Suspicious --> Investigate: emin olamadı
    Investigate --> Patrol: bir şey yok
    Investigate --> Chase: gördü
    Chase --> Attack: yeterince yakın
    Attack --> Chase: hamle bitti
    Chase --> Search: gözden kaybetti
    Search --> Chase: yeniden gördü
    Search --> Patrol: süre doldu
    Patrol --> Flee: Suskun gördü ya da su geliyor
    Flee --> Patrol: tehlike geçti
    Stagger --> Investigate: taş yedikten sonra
```

- **Attack** hazırlık süresiyle başlar (`attackWindup`, 0,5 sn). Oyuncu bu sürede uzaklaşırsa darbe boşa gider.
- **Chase** oyuncuyu gözden kaybettikten sonra 0,8 saniye boyunca yerini bilmeye devam eder; köşeyi döner dönmez iz kaybolmasın diye.

### 3.5 Suskun: duyarak avlanır (`AI/Suskun/`)

Suskun görmez (`viewDistance` 0'dır), onun yerine sesi izler.

```mermaid
stateDiagram-v2
    Dormant --> Investigate: yeterince yakın ses
    Wander --> Investigate: ses
    Wander --> Chase: çok yakın adım sesi
    Investigate --> Wander: ses kesildi
    Chase --> Attack: yakın
    Attack --> Chase: hamle bitti
    Chase --> Investigate: oyuncu sustu
    Wander --> Recoil: fener ışığı
    Recoil --> Investigate: ışık uzaklaştı
    Recoil --> Chase: cesaret doldu
    Wander --> Homecoming: yakında lamba yandı
    Homecoming --> Peace: lambaya vardı
```

- **Cesaret:** Fener Suskunu geri iter ama ışıkta kaldıkça `Courage` artar. 8 saniyede dolar ve Suskun ışığa rağmen saldırır. Bu yüzden fener kalıcı çözüm değildir.
- **Homecoming ve Peace:** Lamba yandığında yakındaki Suskunlar düşman olmaktan çıkar, 1971'deki gündelik işlerine döner. Oyunun ana fikri budur: düşmanı öldürmezsin, eve çağırırsın.
- **Konuşma:** `Homecoming`'e girerken yardım ister ("Kurtar beni... Çok karanlık."). Işığın sınırını geçtiği anda (`MemoryField.IsInMemory`) adını hatırlar ve balonunda adı yazar. `Peace` durumunda yanına gidip E ile konuşabilirsin.

### 3.6 Elif: yoldaş (`AI/Elif/`)

`Hidden` (okulda bekler), `Follow` (yanında yürür), `Lead` (6 saniye durursan hedefe doğru koşup el sallar), `Hide` (tehlikede arkana saklanır), `Panic` (su gelince kuleye koşar), `Reunion` (okul lambasında ablasına sarılır), `Farewell` (son sahne). 20 metreden geride kalırsa kameranın görmediği bir noktaya ışınlanır, böylece kaybolmaz.

### 3.7 Nine: anlatıcı ve rehber (`AI/Nine/`)

Nine Defne'nin büyükannesi, Elif'in ablasıdır. Beş lambanın her birinde bir `NineBrain` bekler. Hepsinin görünüşü ve sesi aynıdır, oyuncu tek bir kişi görür: aynı anda yalnız bir lambanın Nine'si konuşur, bir lambanın ışığından ötekine yürümesi gerekmez.

```mermaid
stateDiagram-v2
    Memory --> Arrive: lambası yandı
    Arrive --> Tell: Defne'nin yanına geldi
    Tell --> Guide: anlatacağı bitti
    Guide --> Wait: yönü eliyle gösterdi
    Wait --> Tell: E ile soruldu ya da Defne 45 sn oyalandı
    Memory --> Reunion: okul lambası yandı
    Reunion --> Guide: kardeşler konuştu
    Wait --> Farewell: işaret ateşi yandı
```

- **Memory:** Lamba yanmadan görünmez, çünkü malzemesi "1971" diye işaretlidir (bölüm 5). Q halkası üstünden geçerken bir an belirir.
- **Arrive:** Hedefi Defne'nin yanı değil, **ekranda görüneceği yerdir**. `InView` kameranın baktığı yönü alır, nine hangi yandan geliyorsa 24 derece o yana açar ve 2,4 m öteye bir nokta seçer. Hedef yarım saniyede bir yenilendiği için oyuncu dönerse nine de yolunu değiştirir.
- **Reunion:** Önce nine görünen bir yere, sonra Elif ona koşar. İkisi buluşmadan (ya da 14 saniye geçmeden) konuşma başlamaz.
- **Işıktan çıkamaz:** `InsideLight` gideceği her noktayı lambanın küresinin içine çeker (`Vector3.ClampMagnitude`). Hikâyedeki "Işık nerede biterse ben de orada biterim" cümlesinin koddaki karşılığı budur.
- **Hint:** Sorulunca `objectives.Blocked` değerine bakar. Yol kapalıysa jeneratörü ya da anahtarı, açıksa yolu tarif eder.

### 3.8 Konuşma

Altı parçadan oluşur:

| Bileşen | İşi |
|---|---|
| `Core/VoiceFloor.cs` | Söz hakkı. Konuşacak herkes önce buradan izin alır; aynı anda yalnız bir kişi konuşur |
| `Core/DialogueDirector.cs` | Hikâye repliklerinin sırası; sıradaki cümle öncekinin sesi bitince başlar |
| `AI/Speaker.cs` | Karakterin ağzı. Sesi 3B çalar ve çene kemiğini sesin o anki şiddetine göre döndürür (`AudioSource.GetOutputData`) |
| `AI/Barks.cs` | Kısa laflar ("Kim var orada?"). Durum yalnız `Say("kim")` der, hangi cümlenin seçileceğine `Barks` karar verir |
| `UI/SpeechBubble.cs` | Konuşanın başının üstündeki yazı |
| `Audio/AudioDirector.cs` | Biri konuşurken müziği ve dünya seslerini kısar |

- **Söz hakkı:** Oyunda konuşan beş ayrı yer vardır: hikâye, köylü ve bekçi lafları, mektubu okuyan ses, Q ile seslenme ve Elif'in cevabı. Hepsi konuşmadan önce `VoiceFloor.Allows(rütbe)` sorar, sonra `Take` ile sözü alır. Rütbeler küçükten büyüğe: `Letter` (mektup), `Chat` (sohbet, yalvarış), `Shout` (bekçinin bağırışı), `Story` (hikâye), `Urgent` (sel haberi).

  | Söz kimdeyken | Ne olur? |
  |---|---|
  | Köylü konuşuyor, hikâye başlayacak | Hikâye onun sözünü bitirmesini bekler |
  | Mektup okunuyor, bekçi bağırdı | Mektup susar, sonra kaldığı yerin yarım saniye gerisinden sürer (`JournalView.Update`) |
  | Hikâye sürerken Q'ya basıldı | Defne bağırmaz, yalnız halkanın sesi duyulur |
  | Sel geldi | O sırada konuşan herkes susar |

  Bekçinin telsizi, Suskun'un inlemesi (`NpcVoice`) ve Elif'in ninnisi söz sayılmaz ama biri konuşurken kısılır.
- **Kalabalıkta sıra:** Lamba yanınca birkaç köylü aynı anda konuşmak ister. `Barks.Rank` en yakındakini ve ekranda görüneni öne alır; ötekiler onun sözü bitene kadar bekler, sırası gecikirse vazgeçer.
- **Hikâyeye saygı:** `polite` işaretli laflar (selam, sohbet) `DialogueDirector.Busy` iken söylenmez.
- **İki cümle arasında söz:** `DialogueDirector` yeni cümleye geçmeden önce `Barks.SpeakBetweenLines()` ile sorar: "Kurtar beni!" diyen bir köylü ya da "Kim var orada?" diyen bir bekçi varsa nine susar, onu bekler, sonra anlatmaya devam eder. Her aralıkta en çok bir kişi konuşur.
- **Konuşma neden müziğin altında kalmıyor?** `Settings/Ses.mixer` dosyasında üç grup vardır: Konusma, Muzik, Dunya. Biri konuşurken `AudioDirector.MakeRoomForSpeech` müziği 14, dünya seslerini 13 desibel kısar (0,08 saniyede iner, 1,1 saniyede geri çıkar).
- **Uzaklaşınca hikâye kaybolmaz:** Ninenin sesi normalde 3B'dir. Defne 6 metreden uzaklaştıkça `Speaker.StoryBlend` sesi 2B'ye kaydırır; 16 metrede neredeyse kulağının dibindedir.
- **Yenilince:** Yarıda kalan cümle kuyruğun başına geri konur, Defne lambaya dönünce oradan sürer.
- Bütün sözler `Editor/World/StoryGen.cs` dosyasındadır. Menüdeki **Yanki > Geliştirici > Seslendirme metnini dışa aktar** komutu onları `Tools/voice_lines.json` dosyasına yazar, `Tools/cut_voices.py` uzun kayıtları cümlelere böler, cümle başındaki soluğu atar, bütün karakterlerin ses düzeyini eşitler, telsiz, hoparlör ve yankı etkilerini ekler. `Tools/make_voices.py` yalnız kaydı olmayan yeni bir cümle eklenirse geçici ses üretmek içindir; şu an oyunda onun ürettiği ses yoktur.
- **Söyleniş testi:** `Tools/check_voices.py` her ses dosyasını Whisper adlı konuşma tanıma modeliyle yazıya döker ve asıl cümleyle harf harf karşılaştırır. Kayıtlardan kesilen her parça oyuna konmadan önce böyle denetlendi.

### 3.9 Takılmama ve animasyon

`AI/StuckRecovery.cs` 0,8 saniyede bir bakar: NPC yürümek istiyor ama ilerlememişse önce yolu yeniden hesaplar, sonra yana kayar, en son en yakın boş noktaya alınır. `Recoveries` sayacı kaç kez gerektiğini gösterir.

**Sahnede kapalı ajanlar:** `NavMeshAgent` bileşenleri sahneye kapalı kaydedilir, `NpcBrain.Start` onları açar. Sebebi Windows sürümünde görülen bir hataydı: ajanlar NavMesh yüklenmeden uyanıyor, yere bağlanamıyor ve bütün NPC'ler duruyordu. Unity içinde bu sorun görünmez, yalnız build'de ortaya çıkar.

`AI/NpcAnimator.cs` yürüyüş karışımına (blend tree) istenen hızı değil, `agent.velocity` ile **gerçek** hızı verir. Ayakların kaymaması bundandır. Uzanma ve yüz kapama hareketleri hazır animasyon değildir, `OnAnimatorIK` içinde ters kinematikle yapılır.

## 4. Oyuncu

- `PlayerInputReader`: Input System'dan tuşları okuyan tek sınıf. Diğerleri buradan alır.
- `PlayerMotor`: `CharacterController` ile hareket. Yön kameraya göre hesaplanır. **Yokuş:** hız, zeminin normaline yansıtılır (`Vector3.ProjectOnPlane`), böylece yokuş aşağı sekmez; `slopeLimit`'ten dik yüzeyde kayar. **Coyote time:** kenardan düştükten sonra 0,12 saniye daha zıplayabilirsin.
- `CameraRig`: Fareyle yalnız hedef noktayı döndürür. Duvara girmeyi Cinemachine'in `ThirdPersonFollow` bileşenindeki engel çözücü önler. Nişanda yaklaşır, koşarken uzaklaşır. `KeepPlayerVisible` kamera ile Defne'nin arasına giren karakteri gizler, yalnız gölgesi kalır (`ShadowsOnly`). Giriş sınırı 0,45 m, çıkış sınırı 0,65 m'dir; aradaki fark, sınırda duran birinin yanıp sönmesini önler.
- `PlayerInteractor`: Çevredeki `IInteractable` nesneler arasından mesafe ve bakış yönüne göre en uygununu seçer.
- `EchoCaller` (Q): Hatıra halkasını başlatır, 24 metre yarıçaplı gürültü çıkarır ve hedefin yönünden Elif'in cevabını çalar. Ekranda hedefin yeri ve uzaklığı birkaç saniye görünür. Yardım ister ama yerini de ele verir.
- `StoneThrower`: Atışın yayını adım adım hesaplayıp `Linecast` ile düşeceği yeri bulur.

## 5. Hatıra sistemi: 1971 nasıl görünüyor?

Sahnede köyün iki hâli de üst üste durur: yıkık bugün ve sağlam 1971. Hangisinin görüneceğine her piksel için ekran kartı karar verir.

1. `World/MemoryField.cs` yanan lambaların konumunu ve yarıçapını tutar, her karede `Shader.SetGlobalVectorArray` ile bütün shader'lara gönderir.
2. `Shaders/YankiMemory.hlsl` pikselin en yakın küreye uzaklığını hesaplar. İçerideyse bugünün yüzeyini, dışarıdaysa 1971'in yüzeyini siler (`clip`). Sınırdaki turuncu parıltı aynı uzaklıktan gelir, dalgalı kenar gürültü eklemekle oluşur.
3. `World/TimeSolid.cs` fiziği buna uydurur. Köprünün orta açıklığının çarpışması yalnız hatıranın içindeyken açılır. `NavMeshObstacle` da aynı anda kalkar, NPC'ler köprüyü o zaman kullanabilir.
4. `World/PastObject.cs`, hiçbir kürenin değmediği 1971 nesnelerinin çizimini kapatır. Performans için gereklidir.

### 5.1 Ninenin haritası (M ve köşedeki küçük harita)

Harita hazır bir resim değildir, köyün kendi verisinden çizilir. `Editor/World/MapGen.cs` arazi yüksekliğini, sokakları, evleri, duvarları ve ağaçları okur, iki resim üretir: bu gecenin mürekkepli hâli ve 1971'in renkli hâli. Köyde bir ev taşınırsa bölüm yeniden kurulunca harita da değişir.

- **Yanan lambanın çevresi neden renkleniyor?** `Shaders/Harita.shader` de dünyadaki yüzeylerle aynı lamba listesini (`_YankiLamps`) okur. Her noktanın lambalara uzaklığını ölçer, içerideyse 1971 resmini gösterir. Bunun için ayrıca C# kodu gerekmez.
- **Konum nasıl bulunuyor?** `UI/MapSheet.cs` dünyadaki (x, z) konumunu kâğıttaki noktaya çevirir: `(konum - köşe) × metre başına nokta`.
- **Küçük harita nasıl dönüyor?** `UI/MiniMapView.cs` oku ortada sabit tutar, kâğıdı oyuncunun altında kaydırır ve kameranın açısı kadar döndürür. Hedef çemberin dışındaysa `Vector2.ClampMagnitude` onu kenara çeker.
- **Büyük harita** (`UI/MapView.cs`) açılınca oyun durumu `Map` olur ve zaman durur. İşaretler bu yüzden `Time.unscaledTime` ile kıpırdar. `Fit()` sayfayı ekranın oranına göre küçültür, kâğıt hiçbir ekranda kesilmez. Altyazı ve bildirim harita açıkken çekilir, kapanınca kaldığı yerden döner.
- Bekçiler ve Suskunlar haritada gösterilmez; gizlilik oyununda onları görmek oyuncunun işidir.

## 6. Su, dere ve fizik

- `RisingWater`: Suyun yüksekliğini bir eğriyle artırır. `RisingWater.DepthAt(nokta)` herkesin ortak ölçüsüdür: oyuncu yavaşlar, boğulur, Elif kaçar.
- `RiverCurrent`: Dereye giren oyuncuyu sürükler, bir can alır ve son bastığı kuru yere bırakır.
- `NoisyProp`: İtilebilen kova, tabure ve tencereler. Sert çarparsa `NoiseSystem` üzerinden ses yayar.
- `ThrownStone`: Rigidbody taş. İlk çarpmada gürültü çıkarır, `IDamageable` bir şeye çarptıysa sersemletir.

## 7. Bölüm nasıl kuruldu?

Sahne elle dizilmedi. `Assets/Yanki/Editor/World/LevelBuilder.cs` menüdeki **Yanki > Geliştirici > Köyü koddan yeniden üret** komutuyla araziyi, evleri, kuleyi, bitkileri, oynanış nesnelerini ve NavMesh'i üretir. Bu kod yalnız Editor'de çalışır, oyunun içinde yoktur.

> Dikkat: Bu komut oyunu başlatmaz, sahneyi sıfırdan kurar. Sahnede elle yaptığın değişiklik varsa silinir. Oynamak için **Yanki > Oyunu oyna** seçeneğini kullan. Küçük ayarları `Data` dosyalarından yap.

**Yarıda kalırsa ne olur?** Üretim, eski modelleri silerek başlar. Unity o sırada kapanırsa zemin, evler ve iskele olmadan yalnız göl kalırdı. Bunun için `BuildBackup` önce üretilen dosyaların kopyasını `Library/YankiYedek` klasörüne alır ve oraya `yarim.txt` işaretini koyar. İş bitince işaret silinir. Hata çıkarsa kopya hemen, Unity kapanırsa bir sonraki açılışta geri yüklenir.

### 7.1 Blender'da yapılan evler

Köydeki 17 evin harabesi Blender'da, elle değil Python betiğiyle modellenir. Sıra şöyledir:

1. Unity'de **Yanki → Geliştirici → Blender: ev listesini yaz** menüsü, evlerin ölçülerini, kapı yerlerini ve içindeki eşyaların yerini `Tools/Blender/evler.json` dosyasına yazar.
2. `Tools/Blender/tas_haritasi.py` duvar fotoğrafının kabartma haritasını okur ve her taşın sınırını bulur.
3. `Tools/Blender/ev.py` bu taşları tek tek öne çıkarır. Duvarın yıkık kenarında taşlar bütün hâlde kopar, bu yüzden kenar basamak gibi değil, kırık taş gibi görünür. Sıvayı, kirişleri, döşemeyi ve molozu da ekler. Kirişleri kapıya, pencereye, eşyaya ve yürüme yoluna koymaz. Sonra üçgen sayısını azaltır ve `Assets/Yanki/Art/Blender/` içine evin FBX dosyasını yazar.
4. **Blender: evleri yerleştir** menüsü (`BlenderHouses.PlaceAll`) sahnedeki eski harabeyi yenisiyle değiştirir. Köy baştan kurulurken aynı işi `HouseGen.BlenderModel` yapar: FBX dosyasını bulursa onu koyar, bulamazsa evi eskisi gibi kodla kurar.

Tek bir evi yeniden yapmak için proje klasöründe: `blender -b --factory-startup -P Tools/Blender/ev.py -- NineninEvi`. Betik ayrıca Blender'da açıp bakabileceğin `Tools/Blender/blend/NineninEvi.blend` dosyasını bırakır.

Çarpışma kutuları, yürüme ağı (NavMesh) ve evlerin 1971'deki hâli değişmez, yani oynanış aynıdır. FBX dosyaları silinip köy yeniden üretilirse eski evler geri gelir.

**Bu kadar ayrıntı oyunu neden yavaşlatmıyor?** Eski ev yaklaşık 2 bin üçgendi, yenisi 96–243 bin. Üç önlem var:

- **Kademeli sadeleşme (Mesh LOD):** Unity her evin gittikçe sade kopyalarını kendisi üretir ve uzaktaki eve sade olanı çizer. `meshLodSelectionBias = 1` ile evler bir kademe daha erken sadeleşir.
- **Sade gölge gövdesi:** Gölge veren her ışık evi bir kez daha çizdirir. Göz ayrıntılı taşları görür, gölgeyi ise aynı FBX içindeki `Golge` adlı sade gövde düşürür. `ev.py` bu gövdeyi görünen taşların 5 cm içinde kurar (`golge_govdesi`). İlk denemede evin kendi sade kopyası kullanılmıştı; yer yer taştan dışarı taştığı için Ninenin evindeki lambanın çevresinde koyu lekeler yapıyordu.
- **Bellekte tek kopya:** `ArtImporter` bu modellerde okuma iznini (`isReadable`) kapatır, model yalnız ekran kartında durur.

17 ev ilk konduğunda yukarı köyde kare hızı 126'dan 104'e düşmüştü. İlk iki önlem bu ölçümden sonra eklendi. Şimdi 16 ölçüm noktasının ortalaması saniyede 133–138 kare, eski evlerle 136–141 idi. En çok fark Ninemin lambası yanarken: 126 yerine 115.

**Neden köşe sırası ters yazılıyor?** Unity sol elli, Blender sağ elli koordinat kullanır. Birinden ötekine geçmek ayna çevirmesidir ve yüzlerin önü ile arkasını değiştirir. İlk denemede ışık bu yüzden duvarın yanlış yüzüne vurdu, taş ıslak metal gibi parladı.

**`kenar_isigi` ne yapıyor?** Dökülen sıvanın ince kırık kenarı duvarın arkasından gelen ay ışığını alıyor ve gölgedeki duvarda beyaz kıymık gibi parlıyordu. Bu işlev o kenarların ışık yönünü (normalini) duvarın yönüne eşitler.

## 8. Sorulabilecek sorular

**Neden davranış ağacı değil durum makinesi?** Davranış sayısı az ve geçişler belli. Her durum ayrı sınıf olduğu için okumak ve hata ayıklamak kolay.

**Olaylar yerine doğrudan çağırsan ne olurdu?** `PlayerHealth` HUD'a, sese ve ekran efektine bağlanırdı. Birini kaldırınca kod derlenmezdi.

**`OnEnable`/`OnDisable` içinde neden abone olup çıkıyorsun?** Sahne yeniden yüklenince yok olmuş nesneler olay almaya devam ederse hata oluşur.

**`Linecast` neden iki kez atılıyor?** Göğüs siperin arkasındayken baş görünebilir. İkisi de kapalıysa oyuncu gerçekten saklıdır.

**`CharacterController` neden, `Rigidbody` neden değil?** Üçüncü şahıs yürüyüşünde anında tepki ve yokuş denetimi istenir. Fizik gerektiren nesneler (taş, eşyalar) Rigidbody kullanır.

**NPC takılırsa ne olur?** `StuckRecovery` üç aşamalı kurtarma yapar (bölüm 3.9).

**Konuşma sesleri nereden geldi?** 160 ses dosyasının hepsi yapaydır: ElevenLabs (elevenlabs.io) ile hazırlanan 30 uzun kayıttan `Tools/cut_voices.py` ile kesildi. Oyun çalışırken yapay zekâ çalışmaz, yalnız hazır `.ogg` dosyaları çalınır.

**Seslerin anlaşıldığını nasıl test ettin?** İki yoldan. Önce dosyalar tek tek yazıya döküldü (bölüm 3.8). Sonra oyun baştan sona oynanırken hoparlöre giden ses kaydedildi ve her konuşmanın arka plandan kaç desibel yüksek olduğu ölçüldü. İlk ölçümde fark yalnız 1 desibeldi; mikser eklenince 14 desibele çıktı.

**İki karakter aynı anda konuşursa?** Konuşamaz. Söz hakkı tek bir yerdedir (`VoiceFloor`, bölüm 3.8). Test: oyun baştan sona oynanırken 87 konuşmanın (260 sn) hiçbiri ötekiyle çakışmadı. Mektup okurken lamba yakıp Q'ya basılan ikinci denemede her karede çalan konuşma kaynakları sayıldı: 106 saniyenin 92'sinde biri konuşuyordu, iki ses birden çalan kare yoktu.

**Ninenin ağzı nasıl oynuyor?** Hazır animasyon yok. `Speaker.LateUpdate` sesin son 256 örneğinin şiddetini ölçer, çene kemiğini o kadar açar. `LateUpdate` olması önemlidir: Animator kemikleri `Update`'ten sonra yerleştirir, çene onun üstüne eklenir. Göz kırpma da aynı yerdedir: üst kapak kemiği birkaç saniyede bir alt kapağın yerine iner ve geri çıkar.

**Mektup nasıl kapanıyor?** E, Esc ya da Tab ile. `JournalView.open` mektubun açık olup olmadığını tutar. E'yi `OnInteract` dinler; mektubu yerden aldıran basış onu hemen kapatmasın diye ilk 0,4 saniye sayılmaz. Esc önce `MenuController.OnPause`'a gelir: mektup açıksa onu kapatır, değilse oyunu duraklatır. Harita açılınca kâğıt gizlenir, kapanınca geri gelir.

**Oyuncu jeneratörü bulamazsa?** Aynı bilgi altı yoldan verilir: hedef yazısı ve harita, kapıdaki uyarı levhası ve kırmızı ışık, kapıdan jeneratöre giden ampullü kablo, meydandaki tabela, ninenin sözü ve Q ile çıkan işaret.

**Kare hızını nasıl ölçtün?** `YANKI.exe -benchmark` ile oyun köyü kendi kendine gezer, her lambanın önceki ve sonraki kare sürelerini `benchmark.txt` dosyasına yazar (`Core/Benchmark.cs`). Dosya `%USERPROFILE%\AppData\LocalLow\CSE4213\YANKI` klasöründedir. Sunumdan önce Unity'nin Profiler penceresiyle de bir kez bak: Window > Analysis > Profiler.

**İlk lamba yanınca neden takılmıyor?** 1971 nesneleri oyun açılırken altı kare boyunca görünmez biçimde çizdirilir, ekran kartı doku ve gölgelendiricileri o sırada yükler (`MemoryField.Update`).

**Performans için ne yaptın?** 1971 nesneleri yalnız gerektiğinde çizilir, görme denetimi her karede değil saniyede on kez yapılır, ses taraması ayırmasız çalışır, görüntü kalitesi menüden üç kademeli ayarlanır.

## 9. Elini alıştıracak denemeler

Bunları sunumdan önce kendin yap. Kodu gerçekten öğrenmenin en kısa yolu budur.

1. `Data/Suskun` dosyasında `hearing` değerini 1,35'ten 2,5'e çıkar. Oyun nasıl değişti?
2. `Data/Bekci` içinde `viewAngle` değerini 95'ten 180'e çıkar, sahnede bekçiyi seçip çizilen koniye bak.
3. `GuardSearch` içindeki arama yarıçapını (`8f`) `NpcConfig`'e yeni bir alan olarak taşı.
4. `SuskunWander`'a yeni bir kural ekle: su yükseliyorsa kuleye doğru yürüsün.
5. `NoiseKind`'a yeni bir ses türü ekle ve onu çıkaran bir `IInteractable` yaz.
   Ardından bir köylünün `Barks` bileşenine yeni bir laf havuzu ekle ve `SuskunPeace` içinden `Say` ile çağır.
6. Kendi durumunu yaz: bekçi, arkadaşı sersemlemişse yanına gitsin (`GuardHelp`).

3, 4 ve 6 numaralı denemeler NPC kodunun bir bölümünü kendi emeğin hâline getirir. Rubrik NPC mantığını senin yazmanı istediği için bunları yapıp ayrı ayrı commit etmen önemlidir.
