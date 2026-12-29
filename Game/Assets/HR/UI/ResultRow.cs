using System.Collections.Generic;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    public sealed class ResultRow : MonoBehaviour
    {
        public Press area;
        public Image back;
        public TextMeshProUGUI title, note, distance;
        public void Set(string name,string what,string far) {
            title.text = name;
            note.text = what;
            distance.text = far;
            title.rectTransform.anchoredPosition = new Vector2(16,title.rectTransform.sizeDelta.y*.5f-(what.Length>0 ? 29 : 40));
        }
        public void Mark(bool on)
        {
            back.color = on ? Palette.Amber : Color.clear;
            title.color = on ? Palette.Asphalt : Palette.Ivory;
            note.color = distance.color = on ? Palette.Asphalt : Palette.Granite;
        }
    }
}
