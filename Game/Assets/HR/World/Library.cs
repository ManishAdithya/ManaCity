using UnityEngine;

namespace HR.World
{
    /// Everything the world renderer needs, filled in by Editor/ProjectSetup and loaded from Resources.
    public class Library : ScriptableObject
    {
        public Material[] materials; public GameObject[] props; public Material sky; public Material signalPole; public Texture boards; public Cubemap reflection; public Vector3 sunDirection = new Vector3(.5f, -.4f, .6f);
        static Library one; public static Library Get => one ? one : one = Resources.Load<Library>("World/Library");
    }
}
