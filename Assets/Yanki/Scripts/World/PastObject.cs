using UnityEngine;

namespace Yanki
{
    /// <summary>Yalnızca 1971'de var olan nesne grubu. Hatıra alanı değmediğinde çizimi kapatılır.</summary>
    public class PastObject : MonoBehaviour
    {
        [SerializeField] Renderer[] renderers;
        bool visible = true;

        public Bounds Bounds { get; private set; }

        public void Collect() => renderers = GetComponentsInChildren<Renderer>(true);

        void Start()
        {
            if (renderers == null || renderers.Length == 0) Collect();
            var b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(transform.position, Vector3.one);
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            Bounds = b;
            if (MemoryField.Instance) MemoryField.Instance.Register(this);
            SetVisible(false);
        }

        void OnDestroy()
        {
            if (MemoryField.Instance) MemoryField.Instance.Unregister(this);
        }

        public void SetVisible(bool on)
        {
            if (visible == on) return;
            visible = on;
            foreach (var r in renderers) if (r) r.enabled = on;
        }
    }
}
