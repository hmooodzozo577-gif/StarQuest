using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StarQuest.EditorTools
{
    /// <summary>Editor utilities shared by the builders: paths, asset loading and serialized-field wiring.</summary>
    public static class EU
    {
        public const string Root = "Assets/_StarQuest";
        public const string Art = Root + "/Art";
        public const string Prefabs = Root + "/Prefabs";
        public const string Scenes = Root + "/Scenes";
        public const string Animations = Root + "/Animations";
        public const string Materials = Root + "/Materials";
        public const string Configs = Root + "/ScriptableObjects";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        public static Sprite Sprite(string relativeToArt)
        {
            string path = Art + "/" + relativeToArt;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new Exception("[StarQuest] Missing sprite: " + path);
            return sprite;
        }

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new Exception("[StarQuest] Missing asset: " + path);
            return asset;
        }

        public static T CreateOrReplace<T>(T asset, string path) where T : Object
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static GameObject Go(string name, Transform parent = null, Vector3? localPos = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            if (localPos.HasValue) go.transform.localPosition = localPos.Value;
            return go;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        /// <summary>Assigns a private [SerializeField] by name.</summary>
        public static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new Exception("[StarQuest] Field '" + field + "' not found on " + target.GetType().Name);
            Assign(p, value);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Assign(SerializedProperty p, object value)
        {
            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case Object o: p.objectReferenceValue = o; break;
                case int i:
                    if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = i; else p.intValue = i;
                    break;
                case float f: p.floatValue = f; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case Vector3 v3: p.vector3Value = v3; break;
                case Color c: p.colorValue = c; break;
                case Rect r: p.rectValue = r; break;
                case LayerMask m: p.intValue = m.value; break;
                case Enum e: p.intValue = Convert.ToInt32(e); break;
                default: throw new Exception("[StarQuest] Unsupported value type " + value.GetType());
            }
        }

        public static void SetArray(Object target, string field, IList<Object> values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new Exception("[StarQuest] Array '" + field + "' not found on " + target.GetType().Name);
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static int Layer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0) throw new Exception("[StarQuest] Missing layer " + name + ". Run Setup first.");
            return layer;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c);
            return c;
        }
    }
}
