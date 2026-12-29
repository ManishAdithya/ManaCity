using Chowrastha.UI;
using HR.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HR.UI
{
    /// Display, Sound and Controls. Every row changes the game at once and is kept for the next time.
    public sealed class SettingsView : View
    {
        public TextMeshProUGUI[] tabs;
        public Press[] tabAreas;
        public RectTransform underline;
        public KeyCap left, right;
        public Fade[] pages;
        public SettingRow[] display, sound;
        public RectTransform bar, soundBar;
        public TextMeshProUGUI aboutTitle, about;
        public GameObject aboutBox;
        public ControlsView controls;
        public HintRow hints;
        int tab;
        readonly int[] index = new int[2];

        void Awake()
        {
            for (int i=0; i<tabs.Length; i++) { int k = i; tabAreas[i].click = () => Tab(k); }
            Bind(display,HR.Game.Settings.Display,0);
            Bind(sound,HR.Game.Settings.Sound,1);
        }
        void Bind(SettingRow[] rows,HR.Game.Settings.Entry[] entries,int page)
        {
            for (int i=0; i<rows.Length; i++)
            {
                int k = i;
                rows[i].Bind(entries[i]);
                rows[i].area.over = () => { index[page] = k; Draw(); };
            }
        }
        /// The page to open with; the button at the top asks for the keys.
        public int first;
        public bool Listening => tab==2 && controls.Busy;
        public bool ShowsKeys => Open && tab==2;
        public override void Show() { base.Show(); Tab(first); first = 0; }
        public void ShowKeys() => Tab(2);
        SettingRow[] Rows => tab==0 ? display : sound;

        void Tab(int to)
        {
            controls.Stop();
            tab = to;
            for (int i=0; i<pages.Length; i++) pages[i].Show(i==tab,true);
            aboutBox.SetActive(tab<2);
            for (int i=0; i<tabs.Length; i++) tabs[i].color = i==tab ? Palette.Ivory : Palette.Granite;
            underline.anchoredPosition = new Vector2(tabs[tab].rectTransform.anchoredPosition.x,underline.anchoredPosition.y);
            underline.sizeDelta = new Vector2(tabs[tab].GetPreferredValues().x,underline.sizeDelta.y);
            left.Set(KeyCode.Q);
            right.Set(KeyCode.E);
            Redraw();
        }
        public override void Redraw()
        {
            if (tab<2)
            {
                Draw();
                hints.Set((new[] { KeyCode.UpArrow,KeyCode.DownArrow },"Choose"),(new[] { KeyCode.LeftArrow,KeyCode.RightArrow },"Change"),
                    (new[] { KeyCode.F5 },"Restore defaults"),(new[] { KeyCode.Escape },"Back"));
            }
            else { controls.Draw(); hints.Set(controls.Hints); }
        }
        void Draw()
        {
            if (tab>1) return;
            var rows = Rows;
            var on = rows[index[tab]];
            for (int i=0; i<rows.Length; i++) rows[i].Draw(i==index[tab]);
            var b = tab==0 ? bar : soundBar;
            b.anchoredPosition = new Vector2(b.anchoredPosition.x,((RectTransform)on.transform).anchoredPosition.y+4);
            aboutTitle.text = on.entry.label;
            about.text = on.entry.about;
        }
        public override void Tick()
        {
            if (tab==2 && controls.Busy) { controls.Tick(); hints.Set(controls.Hints); return; }
            if (Nav.Back) { Flow.Main.Back(); return; }
            if (Streets.Down(KeyCode.Q)) { Tab((tab+2)%3); return; }
            if (Streets.Down(KeyCode.E)) { Tab((tab+1)%3); return; }
            if (tab==2) { controls.Tick(); if (Streets.Down(KeyCode.F5)) { Keys.Restore(); } hints.Set(controls.Hints); return; }
            int n = Rows.Length;
            if (Nav.Up) { index[tab] = (index[tab]+n-1)%n; Draw(); }
            else if (Nav.Down) { index[tab] = (index[tab]+1)%n; Draw(); }
            else if (Nav.Left) HR.Game.Settings.Step(Rows[index[tab]].entry.id,-1);
            else if (Nav.Right || Nav.Enter) HR.Game.Settings.Step(Rows[index[tab]].entry.id,1);
            else if (Streets.Down(KeyCode.F5)) HR.Game.Settings.Restore(tab==0 ? HR.Game.Settings.Display : HR.Game.Settings.Sound);
        }
    }
}
