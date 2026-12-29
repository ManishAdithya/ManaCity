using System.Collections.Generic;
using Chowrastha.UI;
using HR.Core;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// One screen. Flow opens it, gives it the keyboard with Tick, and closes it.
    public abstract class View : MonoBehaviour
    {
        public Fade fade;
        public bool Open => fade.Shown;
        public virtual void Show() => fade.Show(true);
        public virtual void Hide(bool atOnce = false) => fade.Show(false,atOnce);
        public virtual void Tick() { }
        /// A setting or key changed while the screen is up.
        public virtual void Redraw() { }
    }
}
