using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace HR.UI
{
    public enum Face { Headline, Menu, Body, Button }

    /// Fonts, sprites and the map material of the design kit, gathered by HR.EditorTools.UiPrefabs.
    public sealed class Kit : ScriptableObject
    {
        public TMP_FontAsset headline, menu, body, button;
        public Material mapLine, shade;
        public string[] names;
        public Sprite[] sprites;
        Dictionary<string,Sprite> table;
        static Kit main;
        public static Kit Main => main ? main : main = Resources.Load<Kit>("UI/Kit");
        /// The editor builds the prefabs before anything is in Resources.
        public static void Use(Kit kit) { main = kit; kit.table = null; }

        public TMP_FontAsset Font(Face f) => f==Face.Headline ? headline : f==Face.Menu ? menu : f==Face.Body ? body : button;
        public Sprite Sprite(string name)
        {
            if (table==null) { table = new(); for (int i=0; i<names.Length; i++) table[names[i]] = sprites[i]; }
            if (table.TryGetValue(name,out var s)) return s;
            Debug.LogError("HR UI no sprite "+name);
            return null;
        }
    }

    /// Place names in Telugu. They are pictures because the text system cannot join Telugu letters; art/ui/names.mjs draws them.
    public static class Telugu
    {
        [Serializable] sealed class Name { public string name; public int x, y, w; }
        [Serializable] sealed class Sheet { public int size, baseline, height; public Name[] names; }
        static Sheet sheet;
        static Texture2D picture;
        static Dictionary<string,Name> byName;
        static readonly Dictionary<string,Sprite> cut = new();

        static void Load()
        {
            sheet = JsonUtility.FromJson<Sheet>(Resources.Load<TextAsset>("UI/telugu").text);
            picture = Resources.Load<Texture2D>("UI/telugu-names");
            byName = new(StringComparer.OrdinalIgnoreCase);
            foreach (var n in sheet.names) byName[n.name] = n;
        }

        public static bool Has(string name) { if (sheet==null) Load(); return !string.IsNullOrEmpty(name) && byName.ContainsKey(name); }

        /// Pivot on the baseline at the left, so it can be set next to text.
        public static Sprite Get(string name)
        {
            if (!Has(name)) return null;
            if (cut.TryGetValue(name,out var s) && s) return s;
            var n = byName[name];
            var rect = new Rect(n.x,picture.height-n.y-sheet.height,n.w,sheet.height);
            return cut[name] = Sprite.Create(picture,rect,new Vector2(0,1-sheet.baseline/(float)sheet.height),100,0,SpriteMeshType.FullRect);
        }
        /// Scale from the drawing to text of this size.
        public static float Scale(float textSize) { if (sheet==null) Load(); return textSize/sheet.size; }
    }
}
