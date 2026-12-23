using UnityEngine;

namespace Yanki
{
    /// <summary>Zemin shader'ının doku dizileri ve katman haritası.</summary>
    public class GroundTextures : ScriptableObject
    {
        public Texture2DArray baseColor, normal, mask;
        public Texture2D splat;
        public Vector4 rect;

        public void Bind()
        {
            Shader.SetGlobalTexture("_YankiGroundBC", baseColor);
            Shader.SetGlobalTexture("_YankiGroundN", normal);
            Shader.SetGlobalTexture("_YankiGroundM", mask);
            Shader.SetGlobalTexture("_YankiSplat", splat);
            Shader.SetGlobalVector("_YankiGroundRect", rect);
        }
    }
}
