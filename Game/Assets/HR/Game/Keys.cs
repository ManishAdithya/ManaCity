using System;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    /// Everything a key can do while riding. Pause stays on Esc so nobody can lock themselves out of the menu.
    public enum Act { Throttle, FrontBrake, RearBrake, Left, Right, Reverse, Horn, Reset, LookBack, Map, Vehicle, Replay, Cinematic, Display, Controls, Pause }

    /// The keys in use: up to two for each action, chosen by the player and kept between sessions.
    public static class Keys
    {
        public const int Slots = 2;
        static readonly int Count = Enum.GetValues(typeof(Act)).Length;
        static readonly (KeyCode main,KeyCode second)[] defaults =
        {
            (KeyCode.W,KeyCode.UpArrow), (KeyCode.S,KeyCode.DownArrow), (KeyCode.Space,KeyCode.None),
            (KeyCode.A,KeyCode.LeftArrow), (KeyCode.D,KeyCode.RightArrow), (KeyCode.B,KeyCode.None),
            (KeyCode.H,KeyCode.None), (KeyCode.R,KeyCode.None), (KeyCode.C,KeyCode.None), (KeyCode.M,KeyCode.None),
            (KeyCode.V,KeyCode.None), (KeyCode.F9,KeyCode.None), (KeyCode.F10,KeyCode.None), (KeyCode.F8,KeyCode.None),
            (KeyCode.F1,KeyCode.None),
            (KeyCode.Escape,KeyCode.None)
        };
        static KeyCode[,] keys;
        public static event Action Changed;

        static KeyCode[,] Table { get { if (keys==null) Load(); return keys; } }
        static string Entry(Act act,int slot) => "key."+act+"."+slot;
        static KeyCode Default(Act act,int slot) => slot==0 ? defaults[(int)act].main : defaults[(int)act].second;

        public static void Load()
        {
            keys = new KeyCode[Count,Slots];
            for (int i=0; i<Count; i++)
            for (int slot=0; slot<Slots; slot++)
            {
                var act = (Act)i;
                keys[i,slot] = Default(act,slot);
                string saved = PlayerPrefs.GetString(Entry(act,slot),"");
                if (act!=Act.Pause && saved.Length>0 && Enum.TryParse(saved,out KeyCode key) && key!=KeyCode.P) keys[i,slot] = key;
            }
        }

        static void Store(Act act,int slot,KeyCode key)
        {
            Table[(int)act,slot] = key;
            if (key==Default(act,slot)) PlayerPrefs.DeleteKey(Entry(act,slot));
            else PlayerPrefs.SetString(Entry(act,slot),key.ToString());
        }

        public static KeyCode Get(Act act,int slot = 0) => Table[(int)act,slot];
        /// The key to show in a hint: the main one, or the second when only that is set.
        public static KeyCode Shown(Act act) => Get(act)!=KeyCode.None ? Get(act) : Get(act,1);
        static bool RidingInput => !Photo.On && PhotoMode.ClosedFrame!=Time.frameCount;
        public static bool Down(Act act) => RidingInput && (Streets.Down(Get(act)) || Streets.Down(Get(act,1)));
        public static bool Held(Act act) => RidingInput && (Streets.Held(Get(act)) || Streets.Held(Get(act,1)));

        public static bool Fixed(Act act) => act==Act.Pause;
        /// Mouse, joystick, photo mode and pause cannot be given to another action.
        public static bool Allowed(KeyCode key) => key!=KeyCode.None && key!=KeyCode.Escape && key!=KeyCode.P && key<KeyCode.Mouse0;

        /// Who uses this key already, apart from the slot being changed.
        public static bool Used(KeyCode key,Act act,int slot,out Act owner)
        {
            for (int i=0; i<Count; i++)
            for (int s=0; s<Slots; s++)
                if (Table[i,s]==key && key!=KeyCode.None && !(i==(int)act && s==slot)) { owner = (Act)i; return true; }
            owner = act;
            return false;
        }

        /// Gives the key to this slot and takes it away from any other one. One key never does two things.
        public static bool Set(Act act,int slot,KeyCode key)
        {
            if (Fixed(act) || key!=KeyCode.None && !Allowed(key)) return false;
            if (key!=KeyCode.None)
                for (int i=0; i<Count; i++)
                for (int s=0; s<Slots; s++)
                    if (Table[i,s]==key) Store((Act)i,s,KeyCode.None);
            Store(act,slot,key);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        public static void Restore()
        {
            for (int i=0; i<Count; i++) for (int s=0; s<Slots; s++) Store((Act)i,s,Default((Act)i,s));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string Label(Act act) => act switch
        {
            Act.FrontBrake => "Front brake", Act.RearBrake => "Rear brake", Act.Left => "Steer left", Act.Right => "Steer right",
            Act.Reverse => "Roll back or reverse", Act.Reset => "Reset to lane", Act.LookBack => "Look back",
            Act.Vehicle => "Switch vehicle", Act.Replay => "Replay last minute", Act.Cinematic => "Cinematic camera",
            Act.Display => "Hide the display", _ => act.ToString()
        };

        /// What is printed on the key. Arrows are drawn, so they have no name here.
        public static string Name(KeyCode key)
        {
            if (key>=KeyCode.A && key<=KeyCode.Z) return ((char)('A'+(key-KeyCode.A))).ToString();
            if (key>=KeyCode.Alpha0 && key<=KeyCode.Alpha9) return ((char)('0'+(key-KeyCode.Alpha0))).ToString();
            if (key>=KeyCode.Keypad0 && key<=KeyCode.Keypad9) return "Num "+(key-KeyCode.Keypad0);
            return key switch
            {
                KeyCode.None => "", KeyCode.Return => "Enter", KeyCode.Escape => "Esc", KeyCode.Backspace => "Back",
                KeyCode.LeftShift => "L Shift", KeyCode.RightShift => "R Shift", KeyCode.LeftControl => "L Ctrl", KeyCode.RightControl => "R Ctrl",
                KeyCode.LeftAlt => "L Alt", KeyCode.RightAlt => "R Alt", KeyCode.LeftWindows => "L Win", KeyCode.RightWindows => "R Win",
                KeyCode.CapsLock => "Caps", KeyCode.PageUp => "Pg Up", KeyCode.PageDown => "Pg Dn", KeyCode.Insert => "Ins",
                KeyCode.Comma => ",", KeyCode.Period => ".", KeyCode.Slash => "/", KeyCode.Backslash => "\\", KeyCode.Semicolon => ";",
                KeyCode.Quote => "'", KeyCode.LeftBracket => "[", KeyCode.RightBracket => "]", KeyCode.Minus => "-", KeyCode.Equals => "=",
                KeyCode.BackQuote => "`", KeyCode.KeypadEnter => "Num Enter", KeyCode.KeypadPlus => "Num +", KeyCode.KeypadMinus => "Num -",
                KeyCode.KeypadMultiply => "Num *", KeyCode.KeypadDivide => "Num /", KeyCode.KeypadPeriod => "Num .",
                KeyCode.UpArrow => "Up", KeyCode.DownArrow => "Down", KeyCode.LeftArrow => "Left", KeyCode.RightArrow => "Right",
                _ => key.ToString()
            };
        }

        static KeyCode[] all;
        /// The key pressed in this frame, for choosing a new one.
        public static KeyCode Pressed()
        {
            all ??= Array.FindAll((KeyCode[])Enum.GetValues(typeof(KeyCode)),k => k!=KeyCode.None && k<KeyCode.Mouse0);
            foreach (var key in all) if (Streets.Down(key)) return key;
            return KeyCode.None;
        }
    }
}
