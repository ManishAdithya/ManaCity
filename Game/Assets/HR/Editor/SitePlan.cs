using System.IO;
using UnityEngine;

namespace HR.EditorTools
{
    /// Works out where the known places stand. Run it after known.txt or the map changes: bash tools/unity.sh sites
    public static class SitePlan
    {
        public static void Run() { string log = HR.World.Sites.Write(); File.WriteAllText("../Builds/sites.log", log); Debug.Log(log); }
    }
}
