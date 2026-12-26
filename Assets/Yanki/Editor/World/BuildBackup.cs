using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>
    /// Köyü yeniden üretmek eski modelleri silerek başlar. İş yarıda kalırsa (Unity kapanır, hata çıkar) sahne zeminsiz kalırdı.
    /// Bu yüzden önce üretilen dosyaların kopyası alınır; yarıda kalan iş, Unity bir sonraki açılışta kopyadan geri yüklenir.
    /// </summary>
    [InitializeOnLoad]
    public static class BuildBackup
    {
        const string Root = "Library/YankiYedek/", Marker = Root + "yarim.txt", Running = "YankiKuruluyor";
        static readonly (string folder, string pattern)[] Generated =
        {
            ("Assets/Yanki/Art/Meshes", "*"), ("Assets/Yanki/Art/Materials", "*"), ("Assets/Yanki/Art/Animations", "*.controller*"),
            ("Assets/Yanki/Scenes", "*"), ("Assets/Yanki/Settings", "*"), ("Assets/Yanki/Data", "*")
        };

        // SessionState Unity kapanınca silinir: işaret duruyor ama oturum "kuruluyor" demiyorsa iş yarıda kalmıştır.
        static BuildBackup() => EditorApplication.delayCall += () =>
        {
            if (!File.Exists(Marker) || SessionState.GetBool(Running, false)) return;
            Restore();
            Debug.LogWarning("Köyün yeniden üretilmesi yarıda kalmıştı. Önceki sağlam hâli geri yüklendi.");
        };

        public static void Take()
        {
            if (Directory.Exists(Root)) Directory.Delete(Root, true);
            foreach (var (folder, pattern) in Generated) Copy(folder, Root + folder, pattern);
            SessionState.SetBool(Running, true);
            File.WriteAllText(Marker, System.DateTime.Now.ToString("s"));      // en son yazılır: kopya eksikse işaret de yoktur
        }

        public static void Done()
        {
            File.Delete(Marker);
            SessionState.EraseBool(Running);
        }

        public static void Restore()
        {
            foreach (var (folder, pattern) in Generated) Copy(Root + folder, folder, pattern);
            Done();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(LevelBuilder.ScenePath);
        }

        static void Copy(string from, string to, string pattern)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from, pattern)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        }
    }
}
