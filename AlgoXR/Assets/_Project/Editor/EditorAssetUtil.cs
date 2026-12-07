using System.IO;
using UnityEditor;
using UnityEngine;

namespace AlgoXR.EditorTools
{
    /// <summary>Small helpers for creating/updating assets idempotently from Editor code.</summary>
    public static class EditorAssetUtil
    {
        public const string Root = "Assets/_Project";
        public const string MaterialsFolder = Root + "/Materials";
        public const string ScriptableObjectsFolder = Root + "/ScriptableObjects";
        public const string AlgorithmInfoFolder = ScriptableObjectsFolder + "/Algorithms";
        public const string PrefabsFolder = Root + "/Prefabs";
        public const string ScenesFolder = Root + "/Scenes";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Loads the asset at path, or creates it with <paramref name="create"/>.</summary>
        public static T LoadOrCreate<T>(string path, System.Func<T> create) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            T asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Assigns a private [SerializeField] by name (Editor-time wiring of scene references).</summary>
        public static void SetField(Object target, string fieldName, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null)
            {
                Debug.LogError($"[AlgoXR Builder] Field '{fieldName}' not found on {target.GetType().Name}");
                return;
            }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetEnum(Object target, string fieldName, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(fieldName).enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetObjectArray(Object target, string fieldName, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Finds a prefab by exact file name anywhere under Assets (e.g. XRI samples).</summary>
        public static GameObject FindPrefab(string fileName)
        {
            foreach (string guid in AssetDatabase.FindAssets(fileName + " t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == fileName)
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }
            return null;
        }
    }
}
