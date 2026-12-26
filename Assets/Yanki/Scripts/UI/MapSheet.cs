using UnityEngine;
using UnityEngine.UI;

namespace Yanki
{
    /// <summary>
    /// Harita kâğıdı. Dünyadaki bir konumu (x, z) kâğıttaki yerine çevirir ve lambaların simgelerini yakar.
    /// Hem büyük harita hem de köşedeki küçük harita bunu kullanır. Yanan lambaların çevresini 1971 renkleriyle
    /// boyamak shader'ın işidir (Harita.shader); o da dünyayla aynı lamba listesini okur.
    /// </summary>
    public class MapSheet : MonoBehaviour
    {
        [Tooltip("Kâğıdın gösterdiği alan: köşe (x, z) ve boyut, metre")] [SerializeField] Rect area;
        [SerializeField] ObjectiveDirector objectives;
        [Tooltip("Hedef listesiyle aynı sırada; her alev kendi iğnesinin çocuğudur")] [SerializeField] Image[] lamps;
        [SerializeField] Color lit = new(1f, 0.62f, 0.2f), unlit = new(0.2f, 0.18f, 0.16f, 0.85f);

        RectTransform Paper => (RectTransform)transform;
        public ObjectiveDirector Objectives => objectives;
        public float PixelsPerMetre => Paper.rect.width / area.width;

        /// <summary>Kâğıdın sol alt köşesinden ölçülen konum.</summary>
        public Vector2 At(Vector3 world) => new Vector2(world.x - area.xMin, world.z - area.yMin) * PixelsPerMetre;

        RectTransform Pin(int i) => (RectTransform)lamps[i].transform.parent;

        void OnEnable() => GameEvents.LampLit += OnLamp;
        void OnDisable() => GameEvents.LampLit -= OnLamp;

        void Start()
        {
            for (int i = 0; i < lamps.Length; i++) Pin(i).anchoredPosition = At(objectives.Steps[i].lamp.transform.position);
            OnLamp(null);
        }

        void OnLamp(LampPost _)
        {
            for (int i = 0; i < lamps.Length; i++) lamps[i].color = objectives.Steps[i].lamp.IsLit ? lit : unlit;
        }

        /// <summary>Kâğıt döndüğünde simgeler dik kalsın.</summary>
        public void KeepUpright(float paperAngle)
        {
            for (int i = 0; i < lamps.Length; i++) Pin(i).localRotation = Quaternion.Euler(0f, 0f, -paperAngle);
        }
    }
}
