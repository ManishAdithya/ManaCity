using UnityEngine;

namespace HR.World
{
    /// Everything the world renderer needs, filled in by Editor/ProjectSetup and loaded from Resources.
    public class Library : ScriptableObject
    {
        public Material[] materials; public GameObject[] props, far1, far2; public Material sky; public Material signalPole; public Texture boards; public Cubemap reflection; public Vector3 sunDirection = new Vector3(.5f, -.4f, .6f);
        /// 0 evening, 1 morning, 2 sunset, 3 night, 4 rain clouds; skySun is where the sun or moon stands in each picture.
        public Material[] skies; public Cubemap[] reflections; public float[] skySun; public Material haze, glow, rain, splash;
        /// Same order as the Mat and Prop lists in TileBuilder.
        public static readonly string[] MaterialNames = { "Road", "Ground", "Paver", "Kerb", "Concrete", "Facade", "Roof", "Shutter", "Metal", "Paint", "Sign", "Water", "Grass", "Cable", "Tank", "Yard", "Block", "Iron", "Place", "Contact", "Name0", "Name1", "Name2", "Name3", "Ads", "Mark", "Mark2", "Mark3", "Stone", "Civic" };
        public static readonly string[] PropNames = { "tree_rain", "tree_neem", "tree_ficus", "tree_gulmohar", "tree_young", "tree_thorn", "tree_euca", "tree_open", "palm", "shrub", "weed", "pole", "lamp", "parked_scooter", "parked_motorcycle", "coveredcar", "cart", "crate", "crateb", "trash", "cement", "box", "bench", "tyre", "lpg", "bottle", "utilitybox", "powerbox", "bin",
            "parked_scooter_b", "parked_motorcycle_b", "parked_motorcycle_c", "parked_auto", "parked_hatchback", "parked_hatchback_b", "parked_sedan", "parked_suv_b", "parked_hatchback_c", "parked_sedan_b", "parked_suv_c", "parked_truck_b", "thela_fruit", "thela_food", "chair", "watertank", "aircon", "cow", "shelter", "vimana", "shrine", "dome", "minaret", "steeple", "pump", "mast", "hedge", "balltree", "statue_lady", "statue_leader", "statue_speaker", "statue_gandhi", "statue_thalli", "herb" };
        public GameObject signal, signalArm;
        static Library one; public static Library Get => one ? one : one = Resources.Load<Library>("World/Library");
    }
}
