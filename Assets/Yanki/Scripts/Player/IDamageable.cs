using UnityEngine;

namespace Yanki
{
    /// <summary>Darbe alabilen her şey (oyuncu, bekçi, Suskun).</summary>
    public interface IDamageable
    {
        bool TakeHit(int damage, Vector3 from);
    }
}
