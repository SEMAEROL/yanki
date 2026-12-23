using System;
using System.Reflection;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Yanki.EditorTools
{
    /// <summary>Kurucunun, bileşenlerin [SerializeField] private alanlarını doldurmasını sağlar.</summary>
    public static class Wire
    {
        public static T Set<T>(T target, params (string field, object value)[] values) where T : Object
        {
            foreach (var (field, value) in values)
            {
                FieldInfo f = null;
                for (var t = target.GetType(); t != null && f == null; t = t.BaseType)
                    f = t.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f == null) throw new Exception($"{target.GetType().Name} içinde '{field}' alanı yok");
                f.SetValue(target, value);
            }
            EditorUtility.SetDirty(target);
            return target;
        }
    }
}
