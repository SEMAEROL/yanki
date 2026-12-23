using UnityEngine;

namespace Yanki
{
    /// <summary>Bütün NPC'lere bakıp genel tehlikeyi yayınlar; müzik ve ekran efekti bunu dinler.</summary>
    public class DangerMonitor : MonoBehaviour
    {
        DangerLevel level;
        float calmSince;

        void Update()
        {
            var now = DangerLevel.Calm;
            foreach (var npc in NpcBrain.All)
            {
                if (npc.Mood == NpcMood.Hostile) { now = DangerLevel.Hunted; break; }
                if (npc.Mood == NpcMood.Curious && npc.PlayerDistance < 18f) now = DangerLevel.Suspicious;
            }
            if (now >= level) calmSince = Time.time;
            if (now == level || (now < level && Time.time - calmSince < 2.5f)) return;
            level = now;
            GameEvents.RaiseDanger(level);
        }
    }
}
