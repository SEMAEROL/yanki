using UnityEngine;

namespace Yanki
{
    /// <summary>Zemin dokularını shader'a bağlar; düzenleme modunda da çalışır ki sahne doğru görünsün.</summary>
    [ExecuteAlways]
    public class GroundBinder : MonoBehaviour
    {
        [SerializeField] GroundTextures textures;
        [SerializeField] float editorWaterLevel = -1f;

        void OnEnable()
        {
            if (!textures) return;
            textures.Bind();
            if (!Application.isPlaying) Shader.SetGlobalFloat("_YankiWaterLevel", editorWaterLevel);
        }
    }
}
