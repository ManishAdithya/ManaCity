using System;
using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    /// A key as it is printed on the keyboard, as wide as its name needs.
    public sealed class KeyCap : MonoBehaviour
    {
        public Image frame, arrow;
        public TextMeshProUGUI label;
        public float height, fixedWidth;
        public float Width => frame.rectTransform.sizeDelta.x;

        public void Set(KeyCode key,string instead = null)
        {
            string side = key==KeyCode.UpArrow ? "up" : key==KeyCode.DownArrow ? "down" : key==KeyCode.LeftArrow ? "left" : key==KeyCode.RightArrow ? "right" : null;
            arrow.enabled = side!=null && instead==null;
            label.text = arrow.enabled ? "" : instead ?? Keys.Name(key);
            if (arrow.enabled) arrow.sprite = Kit.Main.Sprite("Keys/arrow-"+side);
            float w = fixedWidth>0 ? fixedWidth : arrow.enabled ? height+6 : Mathf.Max(height,label.GetPreferredValues().x+24);
            frame.rectTransform.sizeDelta = new Vector2(w,height);
            label.rectTransform.sizeDelta = new Vector2(w-10,label.rectTransform.sizeDelta.y);
            label.enableAutoSizing = fixedWidth>0;
            label.fontSizeMin = 16;
            label.fontSizeMax = height>44 ? 26 : 24;
        }
        public void Look(string sprite,Color tint,Color text)
        {
            frame.sprite = Kit.Main.Sprite("Keys/"+sprite);
            frame.color = tint;
            label.color = arrow.color = text;
        }
    }
}
