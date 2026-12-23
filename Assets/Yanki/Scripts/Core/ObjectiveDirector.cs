using System.Collections;
using UnityEngine;

namespace Yanki
{
    /// <summary>Hikâyenin akışı: sıradaki hedefi seçer, lambalar yandıkça bölümleri ve finali başlatır.</summary>
    public class ObjectiveDirector : MonoBehaviour
    {
        [System.Serializable]
        public struct LampStep
        {
            public LampPost lamp;
            public string objective;
            public SubtitleSequence onLit;
        }

        [SerializeField] LampStep[] steps;
        [SerializeField] TowerBeacon beacon;
        [SerializeField] string findElifText = "Elif'in ninnisini izle, onu okulda bul";
        [SerializeField] string finaleText = "SU GELİYOR! Saat kulesinin tepesine çık";
        [SerializeField] SubtitleSequence elifFoundLines;
        [SerializeField] SubtitleSequence floodLines;
        [SerializeField] RisingWater water;

        bool elifFound, finale;
        public LampStep[] Steps => steps;
        public int LitCount { get; private set; }

        void OnEnable()
        {
            GameEvents.LampLit += OnLampLit;
            GameEvents.ElifFound += OnElifFound;
            GameEvents.StateChanged += OnState;
        }

        void OnDisable()
        {
            GameEvents.LampLit -= OnLampLit;
            GameEvents.ElifFound -= OnElifFound;
            GameEvents.StateChanged -= OnState;
        }

        void OnState(GameState s)
        {
            if (s == GameState.Playing) GameEvents.RaiseObjective(CurrentObjective());
        }

        /// <summary>Sıradaki hedefin konumu; Seslenme ve Elif'in yol göstermesi bunu kullanır.</summary>
        public Vector3 CurrentTarget()
        {
            if (finale) return beacon.transform.position;
            foreach (var s in steps) if (!s.lamp.IsLit) return s.lamp.transform.position;
            return beacon.transform.position;
        }

        string CurrentObjective()
        {
            if (finale) return finaleText;
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i].lamp.IsLit) continue;
                bool lastStep = i == steps.Length - 1;
                return lastStep && !elifFound ? findElifText : steps[i].objective;
            }
            return finaleText;
        }

        void OnLampLit(LampPost lamp)
        {
            LitCount++;
            foreach (var s in steps) if (s.lamp == lamp) GameEvents.RaiseSubtitle(s.onLit);
            GameEvents.RaiseToast($"{lamp.DisplayName} yandı   {LitCount} / {steps.Length}");
            GameEvents.RaiseObjective(CurrentObjective());
            if (LitCount == steps.Length) StartCoroutine(StartFinale());
        }

        void OnElifFound()
        {
            elifFound = true;
            GameEvents.RaiseSubtitle(elifFoundLines);
            GameEvents.RaiseObjective(CurrentObjective());
        }

        IEnumerator StartFinale()
        {
            yield return new WaitForSeconds(11f);
            finale = true;
            beacon.Unlock();
            GameEvents.RaiseFlood();
            GameEvents.RaiseSubtitle(floodLines);
            GameEvents.RaiseObjective(finaleText);
            water.StartRising();
        }
    }
}
