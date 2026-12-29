using System;
using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    public sealed class TeluguName : MonoBehaviour
    {
        public Image picture;
        public float size;
        public float Width { get; private set; }
        /// Shows the name, or nothing when it is unknown or the player has turned Telugu off.
        public bool Set(string name)
        {
            var s = HR.Game.Settings.On(Setting.Telugu) ? Telugu.Get(name) : null;
            picture.enabled = s;
            Width = 0;
            if (!s) return false;
            float k = Telugu.Scale(size);
            picture.sprite = s;
            var r = picture.rectTransform;
            r.pivot = new Vector2(0,s.pivot.y/s.rect.height);
            r.sizeDelta = s.rect.size*k;
            Width = s.rect.width*k;
            return true;
        }
    }
}
