using System;
using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    /// A list of big words with the amber bar behind the chosen one.
    public sealed class MenuList : MonoBehaviour
    {
        public RectTransform bar;
        public TextMeshProUGUI[] items;
        public Press[] areas;
        public int index;
        public Action<int> chosen, moved;
        public float pitch;
        float at = -1;
        int count;

        public void Fill(params string[] words)
        {
            count = words.Length;
            for (int i=0; i<items.Length; i++)
            {
                items[i].transform.parent.gameObject.SetActive(i<count);
                if (i>=count) continue;
                items[i].text = words[i];
                int k = i;
                areas[i].over = () => Move(k);
                areas[i].click = () => chosen?.Invoke(k);
            }
            at = -1;
            Move(Mathf.Clamp(index,0,count-1));
        }
        public void Move(int i)
        {
            index = (i+count)%count;
            for (int k=0; k<count; k++) items[k].color = k==index ? Palette.Asphalt : Palette.Ivory;
            moved?.Invoke(index);
        }
        public void Tick()
        {
            if (Nav.Up) Move(index-1);
            else if (Nav.Down) Move(index+1);
            else if (Nav.Enter) chosen?.Invoke(index);
        }
        void Update()
        {
            at = at<0 ? index : Mathf.Lerp(at,index,1-Mathf.Exp(-Time.unscaledDeltaTime*26));
            if (Mathf.Abs(at-index)<.002f) at = index;
            bar.anchoredPosition = new Vector2(bar.anchoredPosition.x,-at*pitch);
        }
    }
}
