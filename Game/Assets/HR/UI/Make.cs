using System;
using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    /// Small parts every screen is made of. Positions are those of the 1920 x 1080 drawings: from the top left, y down, text by its baseline.
    public static class Make
    {
        public static readonly Color32 Line = new(244,234,213,36), Label = new(207,198,180,255);
        public static Color Alpha(Color c,float a) { c.a = a; return c; }

        public static RectTransform Node(Transform parent,string name,float x,float y,float w,float h)
        {
            var r = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0,1);
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,-y);
            return r;
        }

        public static RectTransform Fill(Transform parent,string name)
        {
            var r = Node(parent,name,0,0,0,0);
            Stretch(r);
            return r;
        }
        public static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(.5f,.5f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        /// Moves the anchor to an edge or corner of the parent without moving the node on a 1920 x 1080 screen.
        public static RectTransform Pin(RectTransform r,float ax,float ay)
        {
            Vector2 at = r.anchoredPosition, size = r.sizeDelta;
            float left = at.x, top = -at.y;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax,ay);
            r.anchoredPosition = new Vector2(left+size.x*ax-1920*ax,1080*(1-ay)-top-size.y*(1-ay));
            return r;
        }

        public static Image Picture(Transform parent,string sprite,float x,float y,float w,float h,Color tint)
        {
            var image = Node(parent,sprite.Substring(sprite.LastIndexOf('/')+1),x,y,w,h).gameObject.AddComponent<Image>();
            image.sprite = Kit.Main.Sprite(sprite);
            image.type = image.sprite && image.sprite.border.sqrMagnitude>0 ? Image.Type.Sliced : Image.Type.Simple;
            image.color = tint;
            image.raycastTarget = false;
            if (sprite.StartsWith("Panels/") || sprite=="Navigation/map-button") image.material = Kit.Main.shade;
            return image;
        }
        /// The alpha that looks like a of black over a picture when light is added up linearly.
        public static float Shade(float a) => 1-Mathf.Pow(1-a,2.2f);
        public static Image Block(Transform parent,string name,float x,float y,float w,float h,Color tint)
        {
            var image = Node(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI Text(Transform parent,string text,float x,float baseline,float size,Face face,Color tint,float width = 0,float align = 0)
        {
            // the box is centred on the baseline; align 0 left, .5 centre, 1 right of x
            float w = width>0 ? width : 900, h = size*3; // tall enough for the Telugu line height of the fonts, or a cut text would not show at all
            var r = Node(parent,"Text",x-w*align,baseline-h*.5f,w,h);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Kit.Main.Font(face);
            t.fontSize = size;
            t.color = tint;
            t.text = text;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = width>0 ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
            t.alignment = align==0 ? TextAlignmentOptions.BaselineLeft : align==1 ? TextAlignmentOptions.BaselineRight : TextAlignmentOptions.Baseline;
            t.richText = false;
            return t;
        }

        /// A longer note of several lines that starts at a baseline.
        public static TextMeshProUGUI Note(Transform parent,float x,float baseline,float width,float size,float step,Color tint)
        {
            var t = Text(parent,"",x,baseline,size,Face.Body,tint,width);
            var r = t.rectTransform;
            r.sizeDelta = new Vector2(width,step*8);
            r.anchoredPosition = new Vector2(x,-(baseline-size*1.12f));
            t.alignment = TextAlignmentOptions.TopLeft;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            var info = t.font.faceInfo;
            t.lineSpacing = (step/size-info.lineHeight/info.pointSize)*100;
            return t;
        }

        public static TeluguName Telugu(Transform parent,float x,float baseline,float size,Color tint)
        {
            var n = Node(parent,"Telugu",x,baseline,10,10).gameObject.AddComponent<TeluguName>();
            var image = n.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = tint;
            n.picture = image;
            n.size = size;
            return n;
        }

        public static KeyCap Key(Transform parent,float x,float y,float height = 40)
        {
            var frame = Picture(parent,"Keys/key-default",x,y,height,height,Color.white);
            frame.name = "Key";
            var cap = frame.gameObject.AddComponent<KeyCap>();
            cap.frame = frame;
            float text = height>44 ? 26 : 24;
            cap.label = Text(frame.transform,"",0,0,text,Face.Button,Palette.Ivory,0,.5f);
            Middle(cap.label.rectTransform,0,height>44 ? -8 : -7.5f);
            cap.arrow = Picture(frame.transform,"Keys/arrow-up",0,0,height*.6f,height*.6f,Palette.Ivory);
            Middle(cap.arrow.rectTransform,0,height*.05f);
            cap.height = height;
            return cap;
        }
        public static void Middle(RectTransform r,float x,float y)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f);
            r.anchoredPosition = new Vector2(x,y);
        }

        /// Something that can be pointed at and clicked.
        public static Press Area(RectTransform r)
        {
            if (!r.TryGetComponent<Graphic>(out var g)) { g = r.gameObject.AddComponent<Image>(); g.color = Color.clear; }
            g.raycastTarget = true;
            return r.gameObject.AddComponent<Press>();
        }
    }

    /// Menu keys. Held arrows repeat. While something else listens to the keyboard, Quiet is set.
    public static class Nav
    {
        static float next;
        static KeyCode held;
        static bool Repeat(KeyCode a,KeyCode b)
        {
            if (Streets.Down(a) || b!=KeyCode.None && Streets.Down(b)) { held = a; next = Time.unscaledTime+.38f; return true; }
            if (held!=a || !(Streets.Held(a) || b!=KeyCode.None && Streets.Held(b)) || Time.unscaledTime<next) return false;
            next = Time.unscaledTime+.09f;
            return true;
        }
        public static bool Up => Repeat(KeyCode.UpArrow,KeyCode.W);
        public static bool Down => Repeat(KeyCode.DownArrow,KeyCode.S);
        public static bool Left => Repeat(KeyCode.LeftArrow,KeyCode.A);
        public static bool Right => Repeat(KeyCode.RightArrow,KeyCode.D);
        public static bool Enter => Streets.Down(KeyCode.Return) || Streets.Down(KeyCode.KeypadEnter);
        public static bool Back => Streets.Down(KeyCode.Escape);
    }
}
