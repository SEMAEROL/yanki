using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>Hikâye metinlerini ve ayar dosyalarını (ScriptableObject) üretir. Sonradan Inspector'dan değiştirilebilir.</summary>
    public static class StoryGen
    {
        const string Data = "Assets/Yanki/Data/";

        static T Asset<T>(string name) where T : ScriptableObject
        {
            string p = Data + name + ".asset";
            var a = AssetDatabase.LoadAssetAtPath<T>(p);
            if (a) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, p);
            return a;
        }

        /// <summary>
        /// Bir konuşma dizisi üretir. Konuşan adı "TELSİZ|rizatelsiz" gibi yazılırsa çizgiden sonrası ses kimliğidir.
        /// Sesler Tools/cut_voices.py ile kayıtlardan kesilir ve Audio/Voice/[dizi]_[sıra].ogg olarak bağlanır.
        /// </summary>
        public static SubtitleSequence Lines(string name, params (string who, string text)[] lines)
        {
            var s = Asset<SubtitleSequence>("Diyalog_" + name);
            s.urgent = false;
            s.lines = new SubtitleLine[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                var who = lines[i].who.Split('|');
                string text = lines[i].text, id = $"{name}_{i}", voice = who.Length > 1 ? who[1] : DefaultVoice(who[0]);
                script.Add(new VoiceLine { id = id, voice = voice, text = text });
                s.lines[i] = new SubtitleLine { speaker = who[0], text = text, seconds = Mathf.Clamp(1.4f + text.Length * 0.062f, 2.2f, 7f), voice = Voice(id) };
            }
            EditorUtility.SetDirty(s);
            return s;
        }

        static string DefaultVoice(string who) => who switch { D => "defne", R => "riza", E => "elif", T => "telsiz", _ => "anlatici" };

        static AudioClip Voice(string id) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Yanki/Audio/Voice/{id}.ogg");

        [System.Serializable] public class VoiceLine { public string id, voice, text; }
        [System.Serializable] class VoiceScript { public List<VoiceLine> lines; }
        static readonly List<VoiceLine> script = new();
        const string D = "DEFNE", R = "RIZA KAPTAN", E = "ELİF", T = "TELSİZ", N = "NİNE";

        /// <summary>Seslendirilecek bütün cümleleri Tools/voice_lines.json dosyasına yazar.</summary>
        [MenuItem("Yanki/Geliştirici/Seslendirme metnini dışa aktar", priority = 121)]
        public static string ExportVoiceScript()
        {
            Build();
            System.IO.File.WriteAllText("Tools/voice_lines.json", JsonUtility.ToJson(new VoiceScript { lines = script }, true));
            AssetDatabase.SaveAssets();
            int missing = script.FindAll(l => !Voice(l.id)).Count;
            return $"{script.Count} cümle, {missing} tanesinin sesi yok";
        }

        static LetterData Letter(string id, string voice, string title, string origin, string body)
        {
            var l = Asset<LetterData>("Mektup_" + id);
            l.title = title; l.origin = origin; l.body = body;
            script.Add(new VoiceLine { id = "Mektup_" + id, voice = voice, text = body });
            l.voice = Voice("Mektup_" + id);
            EditorUtility.SetDirty(l);
            return l;
        }

        public class Story
        {
            public SubtitleSequence intro, lamp1, lamp2, lamp3, lamp4, elif, flood, ending, farewell, mud, camp, bridge, gateLocked, generatorOff, keyFound, calls, replies;
            public SubtitleSequence[] riza;
            public NineTalk[] nine;
            public Dictionary<string, SubtitleSequence>[] villagers, guards;     // ses başına laf havuzları
            public Dictionary<string, SubtitleSequence> elifBarks;
            public List<LetterData> letters;
        }

        /// <summary>Ninenin bir lambadaki sözleri: hikâyesi, yol kapalıyken ve açıkken vereceği ipucu.</summary>
        public class NineTalk { public SubtitleSequence tale, hintBlocked, hintOpen; }

        static Dictionary<string, SubtitleSequence> Pools(string name, string voice, params (string key, string[] lines)[] pools)
        {
            var d = new Dictionary<string, SubtitleSequence>();
            foreach (var (key, lines) in pools) d[key] = Lines($"{name}_{key}", System.Array.ConvertAll(lines, l => ("|" + voice, l)));
            return d;
        }

        public static Story Build()
        {
            script.Clear();
            const string NN = N + "|nine";
            var story = new Story
            {
                intro = Lines("Giris",
                    (R, "Kırk yıldır bu gölde kürek çekerim. Dibini ilk kez görüyorum."),
                    (R, "Barajı bir geceliğine boşalttılar. Sabaha kapaklar kapanır, köy yine suya gömülür."),
                    (D, "Bir gece yeter. Ninem giderken tek bir şey söyledi: \"Elif'i bul. Beş lambayı yak, yolu görsün.\"")),
                riza = new[]
                {
                    Lines("Riza1", (R, "İskelenin lambasını yak. Bu köyde lambası yanan evin kapısı açıktır derlerdi.")),
                    Lines("Riza2", (R, "Suskun derler onlara. Gözleri görmez ama kulakları keskindir. Eğilerek yürü."), (R, "Fenerden de çekinirler. Ama uzun süre değil.")),
                    Lines("Riza3", (R, "Yukarıda baraj bekçileri var. Sesin duyulmasa da fenerin uzaktan seçilir."), (R, "Kampta bir jeneratör çalışıyor. Yukarı mahallenin kapısı da ona bağlı.")),
                    Lines("Riza4", (R, "Telsizin başındayım. Sular yükselirse saat kulesine çık. Orada buluşuruz.")),
                },
                // ---- Defne'nin ışık açılınca söyledikleri; ardından Nine gelir ----
                lamp1 = Lines("Lamba1", (D, "Güneş... Çiçekler... Burası 1971.")),
                lamp2 = Lines("Lamba2", (D, "Köprü yerinde! Geçmişte sağlamsa, şimdi de taşır beni.")),
                lamp3 = Lines("Lamba3", (D, "Bana saldıranlar... Çınarın altında çay içiyorlar.")),
                lamp4 = Lines("Lamba4", (D, "Ninemin evi. Çıkrığı hâlâ pencerenin önünde.")),
                nine = new[]
                {
                    new NineTalk
                    {
                        tale = Lines("Nine1",
                            (NN, "Defne... Lambayı yaktın demek."),
                            (D, "Nine? Ama sen... Biz seni geçen ay toprağa verdik."),
                            (NN, "Verdiniz yavrum, doğru. Ama burası 1971. Burada daha kimse ölmedi."),
                            (NN, "Bu köyü suya verdiler. Baraj dediler, bir gecede kapattılar kapakları."),
                            (NN, "Kardeşim Elif içeride kaldı. Dokuz yaşındaydı. Elli yıldır birinin onu çağırmasını bekliyor."),
                            (NN, "Işık nerede biterse ben de orada biterim. Sen ışıktan ışığa yürü. Köprüde beni bul."),
                            (NN, "Yolunu şaşırırsan seslen. Köy sana cevap verir.")),
                        hintOpen = Lines("Nine1Ipucu",
                            (NN, "Köprü yukarıda, dere yatağının üstünde. Yolu izle, lambası orada."),
                            (NN, "Çamurdakilerin yanından eğilerek geç. Görmezler ama duyarlar.")),
                    },
                    new NineTalk
                    {
                        tale = Lines("Nine2",
                            (NN, "Yerinde ya. Bu köprüden gelin de geçirdik, cenaze de."),
                            (D, "Nine, sen... Az önce aşağıdaydın."),
                            (NN, "Işık nerede yanarsa ben oradayım yavrum. Elif'i bulana kadar yanındayım."),
                            (NN, "Karanlıkta gezenler var ya, hani Suskunlar... Onlar bizim komşularımızdı."),
                            (NN, "Adlarını anan kalmayınca sesleri de gitti. Korkarsan kork, ama kızma onlara."),
                            (NN, "Köprüyü geç, sokağı izle. Meydanda, çınarın altında beklerim seni.")),
                        hintOpen = Lines("Nine2Ipucu",
                            (NN, "Köprüyü geç, sokaktan yukarı yürü. Meydandaki lambayı yak."),
                            (NN, "Işık değen komşu sana dokunmaz. Lambayı yak, onları da kurtar.")),
                    },
                    new NineTalk
                    {
                        tale = Lines("Nine3",
                            (NN, "Canavar değiller Defne. Yalnızca unutulmuşlar."),
                            (NN, "O sabah çan üç kere çaldı. Herkes kamyonlara koştu."),
                            (NN, "Ben Elif'i okulda sandım. Okuldakiler benim yanımda sandı. Kamyon kalkınca saydık. Bir kişi eksiktik."),
                            (D, "Bunu bize hiç anlatmadın."),
                            (NN, "Anlatamadım. İnsan bazı şeyleri ancak ışıkta söyleyebiliyor."),
                            (NN, "Evim yukarı mahallede. Ama bekçiler kapıyı elektrikle kilitledi."),
                            (NN, "Projektörlerin orada bir jeneratör var. Ampullü kabloyu izle, onu sustur. Kapı kendiliğinden açılır."),
                            (NN, "Fenerini söndür, eğil. Bekçiler ışığı uzaktan görür.")),
                        hintBlocked = Lines("Nine3Jenerator",
                            (NN, "Bekçi kampında, projektörlerin hemen arkasında. Ampullü kabloyu takip et, seni oraya götürecektir.")),
                        hintOpen = Lines("Nine3Ipucu",
                            (NN, "Ah, sonunda kapı açıldı. Benim evim yukarıda, soldaki. Kapısında fener yanan ev, onu göreceksin.")),
                    },
                    new NineTalk
                    {
                        tale = Lines("Nine4",
                            (NN, "Evime hoş geldin Defne. Kusura bakma, biraz su almış."),
                            (D, "Nine, bu ev... Çocukken bana anlattığın gibi."),
                            (NN, "Öyledir yavrum. Bak hele, sen benim gençliğime benziyorsun."),
                            (NN, "O gün on dokuz yaşındaydım. Geri döndüm, su bahçeye gelmişti. Elif diye bağırdım. Bir tek dağ cevap verdi."),
                            (NN, "Meğer defterini almaya okula dönmüş. Kapıyı da üstüne kilitlemişler."),
                            (NN, "Okulun anahtarı evde, masanın üstünde. Elli yıl sakladım. Elim bir kere bile varmadı."),
                            (NN, "Al onu, okula git. Elif'e de ki: Ablan seni bırakmadı. Her gece saydı.")),
                        hintBlocked = Lines("Nine4Anahtar", (NN, "Anahtar içeride evladım, masanın üstünde duruyor. Benim mektubumun hemen yanında.")),
                        hintOpen = Lines("Nine4Ipucu", (NN, "Okul mu? Ah evet, kahvenin arkasındaki o eski yol var ya, işte onun sonunda. Demir kapıyı anahtarla açarsın. Ninnisini söylerken duyarsın zaten.")),
                    },
                    new NineTalk
                    {
                        tale = Lines("Nine5",
                            (E, "Abla! Sen ne kadar büyümüşsün."),
                            (NN, "Büyüdüm ya. Elli yıl seni bekledim. Geç kaldım Elif'im, çok geç kaldım."),
                            (E, "Geç kalmadın ki. Zil daha yeni çaldı."),
                            (NN, "O sabah saçını bile örmemiştim."),
                            (E, "Defterimi aldım bak. Hepsini yazdım."),
                            (NN, "Defne, onu yukarı çıkar. Suyun yetişemeyeceği yere. Bu sefer kimse geride kalmasın.")),
                        hintOpen = Lines("Nine5Ipucu", (NN, "Saat kulesine çıkın. Tepesinde bir ateş yeri var. Işığı gören eve döner.")),
                    },
                },
                bridge = Lines("Kopru", (D, "Köprü yıkılmış. Karşıya geçemem."), (D, "Şurada bir lamba var. 1971'de bu köprü sağlamdı.")),
                mud = Lines("Camur", (D, "Çamurda diz çökmüş biri var. Kıpırdamıyor."), (D, "Sessiz olmalıyım.")),
                camp = Lines("Kamp", (T + "|telsiz", "Merkez, jeneratör tamam. Yukarı mahallenin kapısı elektrikle kilitli."), (D, "Jeneratörü kapatırsam kapı açılır.")),
                gateLocked = Lines("KapiKilitli", (D, "Kilitli. Şu ampullü kablo bekçi kampına gidiyor."), (D, "Orada bir jeneratör olmalı. Kapatırsam kapı açılır.")),
                generatorOff = Lines("JeneratorSustu", (D, "Sustu. Kapının kilidi düştü. Şimdi ninemin evine.")),
                keyFound = Lines("AnahtarBulundu", (D, "Okulun anahtarı. Dayan Elif, geliyorum.")),
                calls = Lines("Seslen", (D, "Elif!"), (D, "Elif! Neredesin?"), (D, "Elif! Ses ver!")),
                replies = Lines("Cevap", (E, "Abla!"), (E, "Buradayım!"), (E, "Abla, buradayım!")),
                elif = Lines("ElifBulundu",
                    (E, "Abla? Sen... Ablama benziyorsun."),
                    (D, "Ben onun torunuyum Elif. Ablan seni bırakmadı. Her gece saydı."),
                    (E, "Biliyorum. Hep duydum. Ama benim sesim yolda kaldı."),
                    (E, "Bahçedeki lambayı yakarsan hepsi eve döner.")),
                flood = Lines("Sel",
                    (T + "|rizatelsiz", "Defne! Kapıları erken kapattılar! Su geliyor!"),
                    (T + "|rizatelsiz", "Kuleye çıkın! Tepedeki ateşi yak, sizi oradan alırım!"),
                    (E, "Elimi bırakma abla!")),
                ending = Lines("Son1",
                    (E, "Bak abla... Hepsi ışığı gördü."),
                    (D, "Köy... Bütün köy burada."),
                    (E, "Ablam da orada. El sallıyor."),
                    (E, "Söyle ona, artık saymasına gerek yok.")),
                farewell = Lines("Son2",
                    (D, "Elif?"),
                    (E, "Artık karanlık değil abla."),
                    ("|nine", "Su, köyü geri aldı. Ama o geceden sonra kimse susmadı.")),
                // ---- Kısa laflar: her ses için bir havuz ----
                villagers = new[]
                {
                    Pools("Koylu0", "koylu0",
                        ("kurtar", new[] { "Işık... Kurtar beni!", "Beni burada bırakma!", "Adımı... Adımı hatırlat bana." }),
                        ("huzur", new[] { "Hatırladım! Adımı hatırladım!", "Sesim... Sesim geri geldi!", "Allah razı olsun senden kızım." }),
                        ("selam", new[] { "Hoş geldin kızım.", "Çay demli, buyur." }),
                        ("sohbet", new[] { "Elli yıl ağzımı açsam su doldu. Şimdi çay içiyorum, bak.", "Bekçiler jeneratörle uğraşıp duruyor. O sussa, yukarının kapısı da açılır.", "Saatçi kulenin tepesine odun yığmıştı. Hâlâ duruyordur." })),
                    Pools("Koylu1", "koylu1",
                        ("kurtar", new[] { "Kurtar beni... Çok karanlık.", "Eve götür beni!", "Üşüyorum. Işığı söndürme!" }),
                        ("huzur", new[] { "Güneş... Yüzüm ısındı.", "Oğlum, ben geldim!", "Bitti mi? Gerçekten bitti mi?" }),
                        ("selam", new[] { "Kolay gelsin yavrum.", "Zehra'nın torunu değil misin sen?" }),
                        ("sohbet", new[] { "Seni kovaladıysam kusura bakma. Bir ses duyunca insan sanıyorduk.", "Yukarının kapısı kilitli. Ampullü kabloyu izle, elektriği kampta.", "Karanlıkta kalanlara kızma. Onların da lambası yanacak." })),
                    Pools("Koylu2", "koylu2",
                        ("kurtar", new[] { "Kurtar bizi kızım!", "Sesimi duyan var mı?", "Gitme! Ne olur gitme!" }),
                        ("huzur", new[] { "Çiçekler açmış. Bahçem duruyor.", "Eve geldim. Eve geldim!", "Biri bizi hatırladı." }),
                        ("selam", new[] { "Elif'i gördün mü kızım?", "Ne kadar da Zehra'ya benziyorsun." }),
                        ("sohbet", new[] { "Elif'i en son okulun bahçesinde gördüm. Defterine bir şey yazıyordu.", "Ninen her gece gölün kıyısına gelirdi. Biz aşağıdan duyardık.", "Zehra'nın evi yukarıda, solda. Kapısındaki feneri hiç söndürmedi." })),
                },
                guards = new[]
                {
                    Pools("Bekci0", "bekci0",
                        ("kim", new[] { "Kim var orada?", "Ne o ses?" }),
                        ("yakala", new[] { "Orada! Yakalayın!", "Dur! Kaçma!" }),
                        ("nerede", new[] { "Nereye gitti bu?", "Uzağa gidemez, arayın." }),
                        ("vazgec", new[] { "Kimse yokmuş.", "Bu köy sinirlerimi bozuyor." }),
                        ("kac", new[] { "Suskun! Kaçın!", "Ayakta! Ayakta o!" }),
                        ("su", new[] { "Su geliyor! Kampı boşaltın!" }),
                        ("telsiz", new[] { "Merkez, burası sakin.", "Jeneratör durursa yukarının kapısı açılır. Gözünüz üstünde olsun." })),
                    Pools("Bekci1", "bekci1",
                        ("kim", new[] { "Hey! Kim o?", "Bir şey mi kıpırdadı?" }),
                        ("yakala", new[] { "Buldum onu! Buraya!", "Kıpırdama!" }),
                        ("nerede", new[] { "Az önce buradaydı.", "İzini kaybettim." }),
                        ("vazgec", new[] { "Yine rüzgâr. Dönüyorum.", "Boş ver, gidelim." }),
                        ("kac", new[] { "Onlardan biri! Geri çekil!", "Yaklaşma! Yaklaşma bana!" }),
                        ("su", new[] { "Kapaklar kapandı! Koşun!" }),
                        ("telsiz", new[] { "Aşağıda yine ayak izi var. Çıplak ayak.", "Kapı kilitli, jeneratör çalışıyor. Tamam." })),
                },
                elifBarks = Pools("Elif", "elif",
                    ("dikkat", new[] { "Abla, dikkat et!", "Biri var!", "Sus! Bizi duyar." }),
                    ("gel", new[] { "Bu taraftan abla!", "Hadi gel, buradan!" }),
                    ("su", new[] { "Su geliyor! Koş!", "Kuleye! Çabuk abla!" })),
                letters = new List<LetterData>
                {
                    Letter("1", "duyuru", "Duyuru", "İskeledeki ilan tahtası", "Yankı Köyü halkına duyurulur:\n\n14 Eylül 1971 günü sabaha karşı baraj kapakları kapatılacaktır. Ev ve tarla bedelleri ödenmiştir.\n\nO saatten sonra köyde kimse kalmayacaktır.\n\nBilgilerinize sunulur.\n\nBaraj İnşaat Müdürlüğü"),
                    Letter("2", "koylu1", "Balıkçının notu", "Çamurdaki sandal", "Bu sandalı dere için yapmıştım, göl için değil.\n\nOğlum \"Baba, sular gelince daha çok balık olur\" diyor. Bilmiyor ki balığı da, bizi de tanıyan kalmayacak.\n\nKüreği evin duvarına astım. Belki bir gün biri alır, kim bilir.\n\nHer şey değişiyor, değil mi?"),
                    Letter("3", "koylu0", "Veresiye defteri", "Çınaraltı Kahvesi", "Muhtar: 14 çay, 3 kahve\nSaatçi Nuri: 22 çay\nÖğretmen Hanım: 6 çay (alma, çocuklara defter aldı)\n\nHepsini sildim. Giden köyün borcu olmaz."),
                    Letter("4", "muhtar", "Muhtarın mektubu", "Meydandaki ev", "Sayın Müdürlük,\n\nÜçüncü kez yazıyorum size. Bir ay daha istiyoruz. Hasat yerde kaldı. Yaşlılarımız yolda, çocuklarımız okulda.\n\nSaat kulemiz var bizim, çanımız var. Kapaklar kapanmadan hiç olmazsa haber verin de çalalım.\n\nCevabınızı bekliyorum."),
                    Letter("5", "bekci1", "Vardiya defteri", "Bekçi kampı", "01.10  Su çekildi. Her yer çamur.\n02.05  Aşağıda ayak izleri var. Çizme izi değil. Çıplak ayak.\n02.40  İzler köyden dışarı değil, köye doğru gidiyor.\n03.17  Kuledeki saat elli yıldır duruyordu. Az önce bir kez vurdu."),
                    Letter("6", "nine", "Ninemin mektubu", "Ninemin evi", "Elif'im,\n\nBen seni okulda sandım. Okuldakiler seni yanımda sandı. Kamyon kalkınca saydık, bir kişi eksiktik.\n\nGeri döndüm. Su bahçeye gelmişti. Sana seslendim, yalnızca dağ cevap verdi.\n\nOkulun anahtarı hâlâ bende. Bir gün gelirsem kapıyı ben açacağım."),
                    Letter("7", "elif", "Elif'in defteri", "Yankı İlkokulu, 3-A", "Konu: Köyüm\n\nBenim köyümün adı Yankı.\n\nAblam hep der ki, eğer birine seslenirsen ve o hemen cevap vermezse belki de sesin hâlâ yoldadır. Ona ulaşmak için çabalıyordur.\n\nO yüzden ben de bağırırım bazen, \"Yankı!\" diye. Sonra beklerim, acaba sesim geri gelecek mi diye. Çok komik oluyor. Sanki köyüm de bana cevap veriyor gibi."),
                    Letter("8", "saatci", "Saatçinin notu", "Saat Kulesi", "Saati ben durdurdum. 03.17. Su o dakikada meydana girdi.\n\nTepeye bir ateş yeri yaptım. Bir gün biri köyü ararsa buradan yaksın. Işığı gören döner.\n\nSaatçi Nuri"),
                }
            };
            story.flood.urgent = true;
            return story;
        }

        public class Configs { public PlayerConfig player; public NpcConfig guard, suskun, elif, nine; public SoundBank steps; }

        public static Configs BuildConfigs()
        {
            var c = new Configs { player = Asset<PlayerConfig>("Oyuncu"), guard = Asset<NpcConfig>("Bekci"), suskun = Asset<NpcConfig>("Suskun"), elif = Asset<NpcConfig>("Elif"), nine = Asset<NpcConfig>("Nine"), steps = Asset<SoundBank>("AdimSesleri") };
            var g = c.guard;
            g.walkSpeed = 1.15f; g.investigateSpeed = 1.7f; g.chaseSpeed = 4.15f; g.viewDistance = 13.5f; g.viewAngle = 95; g.detectSeconds = 1.25f; g.hearing = 0.8f;
            g.investigateSeconds = 4.5f; g.loseSightSeconds = 2.4f; g.searchSeconds = 13; g.attackRange = 1.45f; g.attackWindup = 0.5f; g.attackRecover = 1.5f; g.alertRadius = 24;
            var s = c.suskun;
            s.walkSpeed = 0.75f; s.investigateSpeed = 1.15f; s.chaseSpeed = 3.45f; s.viewDistance = 0; s.hearing = 1.35f; s.investigateSeconds = 4; s.loseSightSeconds = 2.2f;
            s.attackRange = 1.35f; s.attackWindup = 0.55f; s.attackRecover = 1.7f; s.alertRadius = 13; s.touchRadius = 1.5f; s.lightFearRadius = 5.2f; s.courageSeconds = 8; s.wanderRadius = 9;
            var e = c.elif;
            e.walkSpeed = 1.2f; e.investigateSpeed = 2.4f; e.chaseSpeed = 5f; e.hearing = 0; e.viewDistance = 0;
            var n = c.nine;
            n.walkSpeed = 0.95f; n.investigateSpeed = 1.75f; n.chaseSpeed = 2.6f; n.hearing = 0; n.viewDistance = 0;
            AudioClip[] Step(string k) { var l = new List<AudioClip>(); for (int i = 0; i < 5; i++) l.Add(Clip($"Sfx/step_{k}_{i}")); return l.ToArray(); }
            c.steps.mud = Step("mud"); c.steps.wood = Step("wood"); c.steps.stone = Step("stone"); c.steps.water = Step("water");
            foreach (var o in new Object[] { c.player, g, s, e, n, c.steps }) EditorUtility.SetDirty(o);
            return c;
        }

        public static AudioClip Clip(string path)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Yanki/Audio/" + path + ".wav");
            if (!c) Debug.LogError("Ses yok: " + path);
            return c;
        }
    }
}
