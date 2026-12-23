using UnityEngine;

namespace Yanki
{
    /// <summary>Bir NPC davranışı. Her durum küçük bir sınıftır; geçişe durumun kendisi karar verir.</summary>
    public abstract class NpcState
    {
        public virtual void Enter() { }
        public abstract void Tick();
        public virtual void Exit() { }
    }

    /// <summary>Aynı anda tek durum çalıştırır. Geçiş isteği kare sonunda uygulanır, böylece durumlar yarıda kesilmez.</summary>
    public class StateMachine
    {
        public NpcState Current { get; private set; }
        public float TimeInState => Time.time - enteredAt;
        public string Name => Current == null ? "-" : Current.GetType().Name;

        NpcState pending;
        float enteredAt;

        public void Change(NpcState next) => pending = next;

        public void Tick()
        {
            if (pending != null)
            {
                var next = pending;
                pending = null;
                Current?.Exit();
                Current = next;
                enteredAt = Time.time;
                Current.Enter();
            }
            Current?.Tick();
        }

        public bool Is<T>() where T : NpcState => pending is T || (pending == null && Current is T);
    }
}
