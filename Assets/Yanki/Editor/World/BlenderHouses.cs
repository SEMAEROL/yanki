using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>Köyün ev listesini Blender betiğine yazar ve Blender'dan gelen harabeleri sahnedeki evlere takar.</summary>
    public static class BlenderHouses
    {
        const string ListFile = "Tools/Blender/evler.json";
        static Transform Root => GameObject.Find("Dunya").transform.Find("Evler");
        public static string Key(string house) => house.Replace(" ", "");

        /// <summary>Ölçüler tek yerde, LevelWorld'de durur. Blender onları buradan okur; eşya yerleri de yazılır ki kirişler üstlerine düşmesin.</summary>
        [MenuItem("Yanki/Geliştirici/Blender: ev listesini yaz")]
        public static void WriteList()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("{\n");
            foreach (var s in LevelWorld.AllHouses)
            {
                var items = new List<string>();
                var house = Root.Find(s.name);
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (r.transform.IsChildOf(Root) || r.bounds.size.x > 4f || r.bounds.size.z > 4f) continue;
                    var p = house.InverseTransformPoint(r.bounds.center);
                    if (Mathf.Abs(p.x) > s.w / 2 || Mathf.Abs(p.z) > s.d / 2 || p.y < -0.3f || p.y > 2.5f) continue;
                    items.Add(string.Format(inv, "[{0:0.00},{1:0.00},{2:0.00}]", p.x, p.z, Mathf.Max(r.bounds.extents.x, r.bounds.extents.z)));
                }
                sb.AppendFormat(inv, "\"{0}\": {{ \"w\": {1}, \"d\": {2}, \"h\": {3}, \"ruin\": {4}, \"seed\": {5}, \"doorAt\": {6}, \"doorWidth\": {7}, \"upper\": {8}, \"backDoor\": {9}, \"partition\": {10}, \"tall\": {11}, \"items\": [{12}] }},\n",
                    Key(s.name), s.w, s.d, s.h, s.ruin, s.seed, s.doorAt, s.doorWidth, s.upper ? "true" : "false", s.backDoor ? "true" : "false", s.partition ? "true" : "false", new System.Random(s.seed).Next(4), string.Join(",", items));
            }
            File.WriteAllText(ListFile, sb.ToString().TrimEnd('\n', ',') + "\n}\n");
        }

        /// <summary>Köyü baştan kurmadan, Blender modeli olan evlerin bu geceki hâlini değiştirir.</summary>
        [MenuItem("Yanki/Geliştirici/Blender: evleri yerleştir")]
        public static void PlaceAll()
        {
            int n = 0;
            foreach (var s in LevelWorld.AllHouses)
            {
                var house = Root.Find(s.name);
                var fresh = HouseGen.BlenderModel(s, house);
                if (!fresh) continue;
                foreach (Transform old in house) if (old.name == "Simdi" && old != fresh.transform) { Object.DestroyImmediate(old.gameObject); break; }
                fresh.transform.SetAsFirstSibling();
                n++;
            }
            EditorSceneManager.MarkSceneDirty(Root.gameObject.scene);
            Debug.Log($"Blender evleri: {n} / {LevelWorld.AllHouses.Count}");
        }
    }
}
