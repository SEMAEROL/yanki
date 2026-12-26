using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>Art klasöründeki dosyaların içe aktarma ayarlarını isimlerine göre otomatik yapar.</summary>
    public class ArtImporter : AssetPostprocessor
    {
        const string Root = "Assets/Yanki/Art/";
        bool Mine => assetPath.StartsWith(Root);

        /// <summary>Konuşmalar bellekte sıkışık durur: yüz altmış cümle, açılmış hâlinin onda biri kadar yer tutar.</summary>
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Audio/Voice/")) return;
            var a = (AudioImporter)assetImporter; a.loadInBackground = true;
            var d = a.defaultSampleSettings; d.loadType = AudioClipLoadType.CompressedInMemory; d.compressionFormat = AudioCompressionFormat.Vorbis; d.quality = 0.72f; d.preloadAudioData = true; a.defaultSampleSettings = d;
        }

        void OnPreprocessTexture()
        {
            if (!Mine) return;
            var ti = (TextureImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(assetPath);
            bool character = assetPath.Contains("/Characters/");
            ti.mipmapEnabled = true;
            ti.streamingMipmaps = true;
            ti.anisoLevel = assetPath.Contains("/Textures/") ? 8 : 4;
            ti.maxTextureSize = character && !n.StartsWith("f007") && !n.StartsWith("cf001") && !n.StartsWith("m171") && !n.EndsWith("_head_color") && !assetPath.Contains("/Nine/") ? 1024 : 2048;
            if (assetPath.Contains("/Sky/"))
            {
                ti.textureShape = TextureImporterShape.TextureCube;
                ti.sRGBTexture = false;
                ti.maxTextureSize = 2048;
                ti.mipmapEnabled = false;
                return;
            }
            if (n.EndsWith("_N") || n.EndsWith("_normal")) ti.textureType = TextureImporterType.NormalMap;
            else if (n.EndsWith("_M")) ti.sRGBTexture = false;
            if (n.EndsWith("_opacity_color") || (n.EndsWith("_BC") && assetPath.EndsWith(".png")))
            {
                ti.alphaIsTransparency = true;
                ti.mipMapsPreserveCoverage = true;
                ti.alphaTestReferenceValue = 0.45f;
            }
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            if (System.Array.Exists(TerrainGen.Layers, l => n.StartsWith(l))) ti.isReadable = true;   // zemin doku dizisi bunlardan kopyalanır
        }

        void OnPreprocessModel()
        {
            if (!Mine) return;
            var mi = (ModelImporter)assetImporter;
            mi.importCameras = mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            if (assetPath.Contains("/Models/") || assetPath.Contains("/Blender/"))
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.importBlendShapes = false;
                mi.isReadable = !assetPath.Contains("/Blender/");   // sahne kurucusu birleştirme ve çarpışma için okur
                mi.generateSecondaryUV = false;
                mi.importTangents = ModelImporterTangents.CalculateMikk;
                mi.generateMeshLods = true;        // uzaktaki eşya kendiliğinden sadeleşir
            }
            else
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = assetPath.Contains("/Animations/");
                mi.optimizeGameObjects = false;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!Mine || !assetPath.Contains("/Animations/")) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = Path.GetFileNameWithoutExtension(assetPath);
                c.loopTime = true;
                c.loopPose = false;
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = false;
                // Yürüyüş klipleri ileri gider: bu hareket köke ayrılır ve atılır, NavMeshAgent bedeni taşır.
                if (c.name.Contains("_walk_") || c.name.Contains("_run_")) c.lockRootPositionXZ = false;
            }
            mi.clipAnimations = clips;
        }
    }
}
