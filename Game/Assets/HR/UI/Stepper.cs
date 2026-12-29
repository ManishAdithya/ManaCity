using System;
using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HR.UI
{
    /// ‹ value › with arrows that can be clicked.
    public sealed class Stepper : MonoBehaviour
    {
        public TextMeshProUGUI value;
        public Image previous, next;
        public Press back, forward;
        public Action<int> step;
        void Awake() { back.click = () => step?.Invoke(-1); forward.click = () => step?.Invoke(1); }
        public void Tint(Color c) { value.color = previous.color = next.color = c; }
    }
}
