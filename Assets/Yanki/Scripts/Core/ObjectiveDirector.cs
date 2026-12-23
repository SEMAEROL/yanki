using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Yanki
{
    /// <summary>
    /// Hikâyenin akışı: sıradaki hedefi seçer, lambalar yandıkça bölümleri ve finali başlatır.
    /// Bir lambanın yolu kapalıysa (elektrikli kapı, kilitli okul) önce onu açacak şeyi hedef gösterir.
    /// </summary>
    public class ObjectiveDirector : MonoBehaviour
    {
        [System.Serializable]
        public struct LampStep
        {
            public LampPost lamp;
            public string objective;
            [Tooltip("Hedefin altındaki küçük yazı: nasıl, nerede?")] public string how;
            public SubtitleSequence onLit;
            [Header("Yolu kapatan kapı (isteğe bağlı)")]
            public Door gate;
            public Transform unlocker;                   // jeneratör, anahtar
            public string unlockObjective, unlockHow;
        }

        [SerializeField] LampStep[] steps;
        [SerializeField] TowerBeacon beacon;
        [SerializeField] string findElifText = "Elif'in ninnisini izle, onu okulda bul";
        [SerializeField] string findElifHow = "Kahvenin arkasındaki yolun sonunda. Demir kapıyı anahtarla aç";
        [SerializeField] string findElifInside = "Okuldasın. Ninninin geldiği yere yürü";
        [SerializeField] string reunionText = "Köyün bütün lambaları yandı";
        [SerializeField] string reunionHow = "Ninenle Elif'i dinle. Sonra saat kulesine çıkacaksın";
        [SerializeField] ElifBrain elif;
        [SerializeField] string finaleText = "SU GELİYOR! Saat kulesinin tepesine çık";
        [SerializeField] string finaleHow = "Merdivenlerden en yukarı çık ve ateşi yak";
        [SerializeField] SubtitleSequence elifFoundLines;
        [SerializeField] SubtitleSequence floodLines;
        [SerializeField] RisingWater water;

        bool elifFound, finale;
        public LampStep[] Steps => steps;
        public bool ElifFound => elifFound;
        public int LitCount { get; private set; }

        void OnEnable()
        {
            GameEvents.LampLit += OnLampLit;
            GameEvents.ElifFound += OnElifFound;
            GameEvents.ProgressMade += Announce;
            GameEvents.StateChanged += OnState;
        }

        void OnDisable()
        {
            GameEvents.LampLit -= OnLampLit;
            GameEvents.ElifFound -= OnElifFound;
            GameEvents.ProgressMade -= Announce;
            GameEvents.StateChanged -= OnState;
        }

        void OnState(GameState s)
        {
            if (s == GameState.Playing) Announce();
        }

        void Announce() => GameEvents.RaiseObjective(CurrentObjective());

        /// <summary>Yakılmamış ilk lamba; hepsi yandıysa -1.</summary>
        int Step => System.Array.FindIndex(steps, s => !s.lamp.IsLit);
        bool LookingForElif => !elifFound && (Step < 0 || Step == steps.Length - 1);

        /// <summary>Sıradaki lambanın yolu hâlâ kilitli mi? Nine ipucunu buna göre seçer.</summary>
        public bool Blocked => Step >= 0 && IsBlocked(steps[Step]);
        static bool IsBlocked(LampStep s) => s.gate && s.gate.IsLockedFor(PlayerStealth.Instance.Inventory);

        /// <summary>Sıradaki hedefin konumu; Seslenme, hedef işareti, Nine ve Elif bunu kullanır.</summary>
        public Vector3 CurrentTarget()
        {
            if (finale) return beacon.transform.position;
            if (Blocked) return steps[Step].unlocker.position;
            if (LookingForElif) return elif.transform.position;
            return Step < 0 ? beacon.transform.position : steps[Step].lamp.transform.position;
        }

        /// <summary>Hedefe giden yolun üstünde, buradan en çok <paramref name="distance"/> metre ötedeki nokta.</summary>
        public Vector3 PathPoint(Vector3 from, float distance)
        {
            Vector3 to = CurrentTarget();
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(from, out var a, 4f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var b, 8f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.corners.Length < 2) return to;
            Vector3 last = path.corners[0];
            foreach (var c in path.corners)
            {
                float d = Vector3.Distance(last, c);
                if (d >= distance) return Vector3.Lerp(last, c, distance / d);
                distance -= d;
                last = c;
            }
            return last;
        }

        string CurrentObjective()
        {
            if (finale) return Two(finaleText, finaleHow);
            if (Blocked) return Two(steps[Step].unlockObjective, steps[Step].unlockHow);
            if (LookingForElif) return Two(findElifText, steps[^1].gate.IsOpen ? findElifInside : findElifHow);
            return Step < 0 ? Two(reunionText, reunionHow) : Two(steps[Step].objective, steps[Step].how);
        }

        static string Two(string what, string how) => string.IsNullOrEmpty(how) ? what : $"{what}\n<size=76%><color=#FFFFFFB4>{how}</color></size>";

        void OnLampLit(LampPost lamp)
        {
            LitCount++;
            foreach (var s in steps) if (s.lamp == lamp) StartCoroutine(Comment(s.onLit));
            GameEvents.RaiseToast($"{lamp.DisplayName} yandı   {LitCount} / {steps.Length}");
            Announce();
            if (LitCount == steps.Length && elifFound) StartCoroutine(StartFinale());
        }

        // Önce ışığa çağrılan köylülerin sesi duyulsun, Defne ondan sonra konuşsun.
        IEnumerator Comment(SubtitleSequence lines)
        {
            yield return new WaitForSeconds(3.6f);
            if (lines) GameEvents.RaiseSubtitle(lines);
        }

        void OnElifFound()
        {
            elifFound = true;
            GameEvents.RaiseSubtitle(elifFoundLines);
            Announce();
            if (LitCount == steps.Length) StartCoroutine(StartFinale());
        }

        IEnumerator StartFinale()
        {
            // Kardeşlerin kavuşması bitmeden su gelmez.
            yield return new WaitForSeconds(11f);
            while (DialogueDirector.Instance.Busy) yield return null;
            yield return new WaitForSeconds(2f);
            finale = true;
            beacon.Unlock();
            GameEvents.RaiseFlood();
            GameEvents.RaiseSubtitle(floodLines);
            Announce();
            water.StartRising();
        }
    }
}
