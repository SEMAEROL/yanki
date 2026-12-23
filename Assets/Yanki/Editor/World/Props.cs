using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Yanki.EditorTools
{
    public enum Hit { None, Box, Convex, Mesh }

    /// <summary>İndirilen modelleri doğru malzeme ve zamanla sahneye yerleştirir.</summary>
    public static class Props
    {
        static readonly Dictionary<string, GameObject> models = new();

        static GameObject Load(string model)
        {
            if (models.TryGetValue(model, out var go) && go) return go;
            return models[model] = AssetDatabase.LoadAssetAtPath<GameObject>($"{Mats.Art}Models/{model}/{model}.fbx");
        }

        /// <summary>part: modelin içinden adı bununla başlayan parçalar (boşsa hepsi, LOD1+ hariç).</summary>
        public static GameObject Place(Transform parent, string model, Vector3 position, Quaternion rotation, float scale = 1f,
            Era era = Era.Now, Hit hit = Hit.None, string part = "", int layer = GameLayers.World, float silt = 1f)
        {
            var src = Load(model);
            if (!src) { Debug.LogError("Model yok: " + model); return new GameObject(model); }
            var root = new GameObject(model + (part == "" ? "" : ":" + part)) { layer = layer };
            root.transform.SetParent(parent, false);
            var parts = src.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => (part == "" || r.name.StartsWith(part)) && !System.Text.RegularExpressions.Regex.IsMatch(r.name, "LOD[1-9]")).ToArray();
            // Setten seçilen tek parça kendi tabanına göre ortalanır.
            Vector3 pivot = Vector3.zero;
            if (part != "")
            {
                var b = parts[0].bounds;
                foreach (var r in parts) b.Encapsulate(r.bounds);
                pivot = new Vector3(b.center.x, b.min.y, b.center.z);
            }
            foreach (var r in parts)
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var go = new GameObject(r.name) { layer = layer };
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(r.transform.position - pivot, r.transform.rotation);
                go.transform.localScale = r.transform.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var nr = go.AddComponent<MeshRenderer>();
                nr.sharedMaterials = r.sharedMaterials.Select(m => MaterialFor(model, m, era, silt)).ToArray();
                if (hit is Hit.Convex or Hit.Mesh)
                {
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                    mc.convex = hit == Hit.Convex;
                }
            }
            if (hit == Hit.Box)
            {
                var b = parts[0].bounds;
                foreach (var r in parts) b.Encapsulate(r.bounds);
                var bc = root.AddComponent<BoxCollider>();
                bc.center = b.center - pivot;
                bc.size = b.size;
            }
            root.transform.SetPositionAndRotation(position, rotation);
            root.transform.localScale = Vector3.one * scale;
            return root;
        }

        static Material MaterialFor(string model, Material source, Era era, float silt)
        {
            string n = source ? source.name : model;
            if (n.Contains("glass") && !System.IO.File.Exists($"{Mats.Art}Models/{model}/{n}_BC.png")) return Glass();
            if (n.EndsWith("_glass")) return Glass();
            return Mats.Model(model, n, era, silt);
        }

        static Material glass;
        public static Material Glass()
        {
            if (glass) return glass;
            var m = Mats.NewLit();
            UnityEngine.Rendering.HighDefinition.HDMaterial.SetSurfaceType(m, true);
            m.SetColor("_BaseColor", new Color(0.8f, 0.85f, 0.8f, 0.16f));
            m.SetFloat("_Smoothness", 0.93f);
            return glass = Mats.Finish(m, "Cam", Era.Always);
        }

        public static string[] Parts(string model) =>
            Load(model).GetComponentsInChildren<MeshRenderer>(true).Select(r => r.name).Where(n => !System.Text.RegularExpressions.Regex.IsMatch(n, "LOD[1-9]")).ToArray();
    }
}
