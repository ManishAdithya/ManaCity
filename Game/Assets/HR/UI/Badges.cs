using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.UI
{
    /// The round symbols of the maps, one for each kind of place, from marks_map.png (8 x 2 cells).
    public static class Badges
    {
        static readonly string[] Order = { "landmark","hospital","school","police","station","worship","shop","food","cinema","hall","park","lake","office","statue","bank","fuel" };
        static Sprite[] all;
        public static Sprite Of(string kind)
        {
            if (all==null || !all[0])
            {
                var t = Resources.Load<Texture2D>("World/marks_map");
                all = new Sprite[16];
                float w = t.width/8f, h = t.height/2f;
                for (int i=0; i<16; i++) all[i] = Sprite.Create(t,new Rect(i%8*w,(1-i/8)*h,w,h),new Vector2(.5f,.5f),100);
            }
            int k = System.Array.IndexOf(Order,kind switch
            {
                "college" => "school", "church" or "temple" or "mosque" or "prayer" => "worship", "market" => "shop", "sport" => "hall", "base" or "depot" => "office", "place" => "landmark", _ => kind
            });
            return all[Mathf.Max(0,k)];
        }

        /// What a hand-built landmark is, told by its name.
        public static string Kind(string name)
        {
            foreach (var (word,kind) in Words) if (name.IndexOf(word,System.StringComparison.OrdinalIgnoreCase)>=0) return kind;
            return "shop";
        }
        static readonly (string,string)[] Words =
        {
            ("hospital","hospital"),("KIMS","hospital"),("statue","statue"),("college","school"),("Resonance","school"),("bank","bank"),("Karachi","food"),("Indian Oil","fuel"),("chai","food"),
            ("VIVA","landmark"),("Alanati","food"),("Bay Window","shop"),("convention","hall"),("Daredia","landmark"),("Meadows","landmark"),("Shubham","landmark"),("Urban Casa","shop")
        };

        /// Every place the maps know: the hand-built ones first, then the well-known ones.
        public static IEnumerable<(string name,string kind,Vector3 at,int weight)> Known(WorldData world)
        {
            foreach (var l in Landmark.All) yield return (l.name,Kind(l.name),new Vector3(l.x,0,l.z),0);
            foreach (var s in world.sites) if (!System.Array.Exists(Landmark.All,l => (l.x-s.x)*(l.x-s.x)+(l.z-s.z)*(l.z-s.z)<14*14)) yield return (s.name,s.kind,new Vector3(s.x,0,s.z),s.weight);
        }
    }
}
