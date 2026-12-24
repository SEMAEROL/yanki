using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace Yanki.EditorTools
{
    /// <summary>
    /// Ses mikseri: Konusma, Muzik, Dunya. Son ikisinin düzeyi dışarı açılır; biri konuşurken AudioDirector onları kısar.
    /// Unity mikser dosyasını koddan kurmaya izin vermediği için editörün kendi iç sınıfı yansımayla çağrılır.
    /// </summary>
    public static class MixerGen
    {
        const string File = "Assets/Yanki/Settings/Ses.mixer";
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        static readonly Assembly Ed = typeof(Editor).Assembly;

        public static AudioMixer Build()
        {
            var old = AssetDatabase.LoadAssetAtPath<AudioMixer>(File);
            if (old && old.FindMatchingGroups("Dunya").Length > 0) return old;
            var type = Ed.GetType("UnityEditor.Audio.AudioMixerController");
            object mixer = type.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { File });
            object Call(string name, params object[] args) => type.GetMethod(name, Any).Invoke(mixer, args);
            object master = type.GetProperty("masterGroup", Any).GetValue(mixer), snapshot = type.GetProperty("TargetSnapshot", Any).GetValue(mixer);
            // Mikser penceresinin grupları göstermesi için boş bir görünüm gerekir
            var views = type.GetProperty("views", Any); var view = Activator.CreateInstance(views.PropertyType.GetElementType());
            view.GetType().GetField("name", Any).SetValue(view, "Hepsi"); view.GetType().GetField("guids", Any).SetValue(view, Array.CreateInstance(view.GetType().GetField("guids", Any).FieldType.GetElementType(), 0));
            var one = Array.CreateInstance(view.GetType(), 1); one.SetValue(view, 0); views.SetValue(mixer, one);
            var pathType = Ed.GetType("UnityEditor.Audio.AudioGroupParameterPath");
            foreach (var (name, volume, open) in new[] { ("Konusma", 3f, false), ("Muzik", 0f, true), ("Dunya", 0f, true) })
            {
                object group = Call("CreateNewGroup", name, false);
                Call("AddChildToParent", group, master);
                Call("AddGroupToCurrentView", group);
                group.GetType().GetMethod("SetValueForVolume", Any).Invoke(group, new[] { mixer, snapshot, volume });
                if (!open) continue;
                object guid = group.GetType().GetMethod("GetGUIDForVolume", Any).Invoke(group, null);
                Call("AddExposedParameter", Activator.CreateInstance(pathType, group, guid));
                // Yeni parametre "MyExposedParam" adıyla gelir; grubun adını ver
                var list = (Array)type.GetProperty("exposedParameters", Any).GetValue(mixer);
                for (int i = 0; i < list.Length; i++)
                {
                    object p = list.GetValue(i);
                    if (!p.GetType().GetField("guid", Any).GetValue(p).Equals(guid)) continue;
                    p.GetType().GetField("name", Any).SetValue(p, name);
                    list.SetValue(p, i);
                }
                type.GetProperty("exposedParameters", Any).SetValue(mixer, list);
            }
            EditorUtility.SetDirty((Object)mixer);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(File);
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(File);
        }

        /// <summary>Sahnedeki her ses kaynağını adına göre grubuna bağlar.</summary>
        public static string Route(AudioMixer mixer)
        {
            AudioMixerGroup Group(string n) => mixer.FindMatchingGroups(n).First(g => g.name == n);
            var voice = Group("Konusma"); var music = Group("Muzik"); var world = Group("Dunya");
            var all = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var s in all)
                s.outputAudioMixerGroup = s.name switch
                {
                    "Konusma" or "Anlatan ses" or "Okuyan ses" or "Elif'in cevabi" => voice,
                    "Tek sesler" => music,
                    "Arayuz" => null,
                    var n when n.StartsWith("Muzik") => music,
                    _ => world
                };
            return $"{all.Count(s => s.outputAudioMixerGroup == voice)} konuşma, {all.Count(s => s.outputAudioMixerGroup == music)} müzik, {all.Count(s => s.outputAudioMixerGroup == world)} dünya sesi";
        }
    }
}
