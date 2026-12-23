using UnityEngine;

namespace Yanki
{
    /// <summary>Alarm verebilen NPC'lerin sözleşmesi.</summary>
    public interface IAlertable
    {
        void OnAllyAlert(Vector3 position, NpcBrain sender);
    }

    /// <summary>Bir NPC oyuncuyu bulunca aynı türdeki yakın arkadaşlarına yer bildirir.</summary>
    public static class AlertNetwork
    {
        public static int Raise<T>(T sender, Vector3 position, float radius) where T : NpcBrain, IAlertable
        {
            int count = 0;
            foreach (var npc in NpcBrain.All)
            {
                if (npc == sender || npc is not T ally) continue;
                if (Vector3.Distance(npc.transform.position, sender.transform.position) > radius) continue;
                ally.OnAllyAlert(position, sender);
                count++;
            }
            return count;
        }
    }
}
