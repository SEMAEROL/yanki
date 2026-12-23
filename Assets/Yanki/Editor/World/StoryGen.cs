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

        public static SubtitleSequence Lines(string name, params (string who, string text)[] lines)
        {
            var s = Asset<SubtitleSequence>("Diyalog_" + name);
            s.lines = System.Array.ConvertAll(lines, l => new SubtitleLine { speaker = l.who, text = l.text, seconds = Mathf.Clamp(1.4f + l.text.Length * 0.062f, 2.4f, 7f) });
            EditorUtility.SetDirty(s);
            return s;
        }

        static LetterData Letter(string id, string title, string origin, string body)
        {
            var l = Asset<LetterData>("Mektup_" + id);
            l.title = title; l.origin = origin; l.body = body;
            EditorUtility.SetDirty(l);
            return l;
        }

        public class Story
        {
            public SubtitleSequence intro, lamp1, lamp2, lamp3, lamp4, lamp5, elif, flood, ending, farewell, mud, camp, bridge;
            public SubtitleSequence[] riza;
            public List<LetterData> letters;
        }

        public static Story Build()
        {
            const string D = "DEFNE", R = "RIZA KAPTAN", E = "ELİF", T = "TELSİZ";
            return new Story
            {
                intro = Lines("Giris",
                    (R, "Kırk yıldır bu gölde kürek çekerim. Dibini ilk kez görüyorum."),
                    (R, "Barajı bir geceliğine boşalttılar. Sabaha kapaklar kapanır, köy yine suya gömülür."),
                    (D, "Bir gece yeter. Ninem giderken tek bir şey söyledi: \"Elif'i bul. Beş lambayı yak, yolu görsün.\"")),
                riza = new[]
                {
                    Lines("Riza1", (R, "İskelenin lambasını yak kızım. Bu köyde lambası yanan evin kapısı açıktır derlerdi.")),
                    Lines("Riza2", (R, "Suskun derler onlara. Gözleri görmez ama kulakları keskindir. Eğilerek yürü."), (R, "Fenerden de çekinirler. Ama uzun süre değil.")),
                    Lines("Riza3", (R, "Yukarıda baraj bekçileri var. Seni duymasalar da fenerini görürler."), (R, "Bekçiler de Suskunlardan korkar. Aklında olsun.")),
                    Lines("Riza4", (R, "Ben buradayım. Sular yükselirse saat kulesine bak. Seni oradan alırım.")),
                },
                lamp1 = Lines("Lamba1",
                    (D, "Güneş... Çiçekler... Burası 1971."),
                    (D, "Ninem haklıymış. Lamba yanınca köy hatırlıyor."),
                    (D, "Bir de seslensem? Belki Elif duyar.")),
                bridge = Lines("Kopru", (D, "Köprü yıkılmış. Karşıya geçemem."), (D, "Şurada bir lamba var. 1971'de bu köprü sağlamdı...")),
                lamp2 = Lines("Lamba2", (D, "Köprü yerinde!"), (D, "Geçmişte sağlamsa, şimdi de taşır beni.")),
                mud = Lines("Camur", (D, "Çamurda diz çökmüş biri var... Kıpırdamıyor."), (D, "Sessiz olmalıyım.")),
                camp = Lines("Kamp", (T, "Merkez, jeneratör tamam. Yukarı mahallenin kapısı elektrikle kilitli."), (D, "Jeneratörü kapatırsam kapı açılır.")),
                lamp3 = Lines("Lamba3",
                    (D, "Bana saldıranlar... Çınarın altında çay içiyorlar."),
                    (D, "Canavar değiller. Sadece unutulmuşlar.")),
                lamp4 = Lines("Lamba4",
                    (D, "Ninemin evi. Çıkrığı hâlâ pencerenin önünde."),
                    (D, "Mektubunda okulun anahtarından söz ediyor. Elif o sabah okula gitmiş.")),
                elif = Lines("ElifBulundu",
                    (E, "Abla? Sen... ablama benziyorsun."),
                    (D, "Ben onun torunuyum Elif. Seni almaya geldim."),
                    (E, "Bahçedeki lambayı yakarsan hepsi eve döner.")),
                lamp5 = Lines("Lamba5",
                    (E, "O sabah zil çalmıştı. Herkes koştu. Ben defterimi almaya döndüm."),
                    (D, "Bu sefer birlikte çıkıyoruz.")),
                flood = Lines("Sel",
                    (T, "Defne! Kapakları erken kapattılar! Su geliyor!"),
                    (T, "Kuleye çıkın! Tepedeki ateşi yak, sizi oradan alırım!"),
                    (E, "Elimi bırakma abla!")),
                ending = Lines("Son1",
                    (E, "Bak abla... Hepsi ışığı gördü."),
                    (D, "Köy... Bütün köy burada."),
                    (E, "Ninene söyle, defterimi buldum.")),
                farewell = Lines("Son2",
                    (D, "Elif?"),
                    (E, "Artık karanlık değil abla."),
                    ("", "Su, köyü geri aldı. Ama o geceden sonra kimse susmadı.")),
                letters = new List<LetterData>
                {
                    Letter("1", "Duyuru", "İskeledeki ilan tahtası", "Yankı Köyü halkına:\n\n14 Eylül 1971 günü sabaha karşı baraj kapakları kapatılacaktır. Ev ve tarla bedelleri ödenmiştir.\n\nO saatten sonra köyde kimse kalmayacaktır.\n\nBaraj İnşaat Müdürlüğü"),
                    Letter("2", "Balıkçının notu", "Çamurdaki sandal", "Bu sandalı dere için yapmıştım, göl için değil.\n\nOğlum \"Baba, sular gelince daha çok balık olur\" diyor. Bilmiyor ki balığı da, bizi de tanıyan kalmayacak.\n\nKüreği evin duvarına astım. Belki bir gün biri alır."),
                    Letter("3", "Veresiye defteri", "Çınaraltı Kahvesi", "Muhtar: 14 çay, 3 kahve\nSaatçi Nuri: 22 çay\nÖğretmen Hanım: 6 çay (alma, çocuklara defter aldı)\n\nHepsini sildim. Giden köyün borcu olmaz."),
                    Letter("4", "Muhtarın mektubu", "Meydandaki ev", "Sayın Müdürlük,\n\nÜçüncü kez yazıyorum. Bir ay daha istiyoruz. Hasat yerde, yaşlılar yolda, çocuklar okulda.\n\nSaat kulemiz var, çanımız var. Kapaklar kapanmadan hiç olmazsa haber verin de çalalım.\n\nCevabınızı bekliyorum."),
                    Letter("5", "Vardiya defteri", "Bekçi kampı", "01.10  Su çekildi. Her yer çamur.\n02.05  Aşağıda ayak izleri var. Çizme izi değil. Çıplak ayak.\n02.40  İzler köyden dışarı değil, köye doğru gidiyor.\n03.17  Kuledeki saat elli yıldır duruyordu. Az önce bir kez vurdu."),
                    Letter("6", "Ninemin mektubu", "Ninemin evi", "Elif'im,\n\nBen seni okulda sandım. Okuldakiler seni yanımda sandı. Kamyon kalkınca saydık, bir kişi eksiktik.\n\nGeri döndüm. Su bahçeye gelmişti. Sana seslendim, yalnızca dağ cevap verdi.\n\nOkulun anahtarı hâlâ bende. Bir gün gelirsem kapıyı ben açacağım."),
                    Letter("7", "Elif'in defteri", "Yankı İlkokulu, 3-A", "Konu: Köyüm\n\nBenim köyümün adı Yankı. Çünkü dağa bağırınca dağ da sana bağırır.\n\nAblam dedi ki, birine seslenirsen ve o cevap vermezse, belki sesin daha yoldadır.\n\nBen büyüyünce hep cevap vereceğim."),
                    Letter("8", "Saatçinin notu", "Saat Kulesi", "Saati ben durdurdum. 03.17. Su o dakikada meydana girdi.\n\nTepeye bir ateş yeri yaptım. Bir gün biri köyü ararsa buradan yaksın. Işığı gören döner.\n\nSaatçi Nuri"),
                }
            };
        }

        public class Configs { public PlayerConfig player; public NpcConfig guard, suskun, elif; public SoundBank steps; }

        public static Configs BuildConfigs()
        {
            var c = new Configs { player = Asset<PlayerConfig>("Oyuncu"), guard = Asset<NpcConfig>("Bekci"), suskun = Asset<NpcConfig>("Suskun"), elif = Asset<NpcConfig>("Elif"), steps = Asset<SoundBank>("AdimSesleri") };
            var g = c.guard;
            g.walkSpeed = 1.15f; g.investigateSpeed = 1.7f; g.chaseSpeed = 4.15f; g.viewDistance = 13.5f; g.viewAngle = 95; g.detectSeconds = 1.25f; g.hearing = 0.8f;
            g.investigateSeconds = 4.5f; g.loseSightSeconds = 2.4f; g.searchSeconds = 13; g.attackRange = 1.45f; g.attackWindup = 0.5f; g.attackRecover = 1.5f; g.alertRadius = 24;
            var s = c.suskun;
            s.walkSpeed = 0.75f; s.investigateSpeed = 1.15f; s.chaseSpeed = 3.45f; s.viewDistance = 0; s.hearing = 1.35f; s.investigateSeconds = 4; s.loseSightSeconds = 2.2f;
            s.attackRange = 1.35f; s.attackWindup = 0.55f; s.attackRecover = 1.7f; s.alertRadius = 13; s.touchRadius = 1.5f; s.lightFearRadius = 5.2f; s.courageSeconds = 8; s.wanderRadius = 9;
            var e = c.elif;
            e.walkSpeed = 1.2f; e.investigateSpeed = 2.4f; e.chaseSpeed = 5f; e.hearing = 0; e.viewDistance = 0;
            AudioClip[] Step(string k) { var l = new List<AudioClip>(); for (int i = 0; i < 5; i++) l.Add(Clip($"Sfx/step_{k}_{i}")); return l.ToArray(); }
            c.steps.mud = Step("mud"); c.steps.wood = Step("wood"); c.steps.stone = Step("stone"); c.steps.water = Step("water");
            foreach (var o in new Object[] { c.player, g, s, e, c.steps }) EditorUtility.SetDirty(o);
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
