using UnityEngine;

namespace Chowrastha.UI
{
    /// The brand colours, for tinting the white sprites and for text.
    public static class Palette
    {
        public static readonly Color32 Amber = new(233,161,27,255);    // selection, route, progress
        public static readonly Color32 Ivory = new(244,234,213,255);   // text
        public static readonly Color32 Asphalt = new(42,41,39,255);    // text on amber or ivory
        public static readonly Color32 Night = new(22,21,20,204);      // HUD panels, 80%
        public static readonly Color32 NightSolid = new(22,21,20,240); // map panel, 94%
        public static readonly Color32 Granite = new(167,159,144,255); // secondary text
        public static readonly Color32 Off = new(75,71,64,255);        // empty fuel and slider blocks
        public static readonly Color32 Warning = new(224,113,95,255);  // wrong side, low fuel, key already used
    }
}
