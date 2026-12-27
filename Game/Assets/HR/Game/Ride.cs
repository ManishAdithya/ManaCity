using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public enum ScreenMode { Start, Playing, Paused, Finished, Failed }

    public sealed class Ride : MonoBehaviour, IGameSystem
    {
        public int Order => 100;
        public static Ride Main;
        public ScreenMode screen;
        public bool rush, wrong, automation;
        public int score, combo, goal, collisions, reds;
        public float remaining, metres, distance;
        public Vector3 destination;
        public Navigation nav;
        Vector3 previous;
        float nextCheck, wrongTime, lastCombo, lastRed, clean, nextRoute;
        int crashes, misses, resets;
        Lane lane;
        Streets map;
        Rider rider;

        public void Begin(WorldData w)
        {
            Main = this;
            map = Streets.Map;
            rider = Rider.Main;
            nav = new Navigation(w);
            automation = Streets.Arg("-autoplay")!=null || Streets.Arg("-shots")!=null || Streets.Arg("-perf")!=null;
            if (Streets.Arg("-menu")!=null) Show(ScreenMode.Start);
            else if (automation || Streets.Arg("-start")!=null) StartRide(Streets.Arg("-rush")!=null);
            else Show(ScreenMode.Start);
        }

        public void Show(ScreenMode mode)
        {
            screen = mode;
            Time.timeScale = mode==ScreenMode.Playing ? 1 : 0;
        }

        public void StartRide(bool timed)
        {
            rush = timed;
            rider.Warp(Hub.StartPosition,Hub.StartRotation);
            Traffic.Main.Restart();
            previous = Hub.StartPosition;
            crashes = rider.crashes;
            resets = rider.resets;
            misses = Traffic.Main.nearMisses;
            score = combo = collisions = reds = 0;
            wrong = false;
            metres = distance = wrongTime = clean = nextCheck = nextRoute = 0;
            lastRed = -10;
            lane = map.starts[map.selected];
            nav.points.Clear();
            if (timed)
            {
                for (int i=1; i<map.starts.Length; i++)
                {
                    goal = (map.selected+i)%map.starts.Length;
                    if (nav.Guide(lane,map.starts[goal])) break;
                }
                map.starts[goal].Pose(out destination,out _);
                distance = nav.distance;
                remaining = 40+distance/10;
            }
            Show(ScreenMode.Playing);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !automation)
            {
                if (screen==ScreenMode.Playing) Show(ScreenMode.Paused);
                else if (screen==ScreenMode.Paused) Show(ScreenMode.Playing);
            }
            if (screen!=ScreenMode.Playing || !rush || rider.controlled || !Hub.WorldReady()) return;
            float dt = Time.deltaTime;
            Vector3 p = rider.transform.position;
            if (resets!=rider.resets)
            {
                previous = p;
                resets = rider.resets;
                Penalize(75);
            }
            if (Time.time>=nextCheck)
            {
                lane = map.Nearest(p);
                nextCheck = Time.time+.15f;
                lane.Pose(out _,out var dir);
                wrong = Vector3.Dot(dir,rider.transform.forward)<-.45f && Hub.PlayerSpeed>2;
                if (Time.time>=nextRoute)
                {
                    if (nav.Guide(lane,map.starts[goal])) distance = nav.distance;
                    else distance = Vector3.Distance(p,destination);
                    nextRoute = Time.time+1.5f;
                }
            }
            float travel = Vector3.Distance(p,previous);
            if (travel>0 && Time.time-lastRed>1)
            {
                foreach (var h in Hub.Signals)
                {
                    Vector3 v = p-h.pos;
                    if (v.sqrMagnitude>900 || Vector3.Dot(v,h.facing)>0 || Vector3.Dot(previous-h.pos,h.facing)<=0) continue;
                    var e = map.world.edges[h.edge];
                    float side = Vector3.Dot(v,RoadMath.Right(-h.facing));
                    if (side<0 || side>(e.oneway ? e.width : e.width*.5f)+.55f || Hub.SignalState(h.node,h.edge)!=HR.Core.Light.Red) continue;
                    reds++;
                    Penalize(150);
                    lastRed = Time.time;
                    break;
                }
            }
            previous = p;
            remaining -= dt;
            distance = Mathf.Max(0,distance+(wrong ? travel : -travel));
            if (wrong)
            {
                wrongTime += dt;
                if (wrongTime>=1) { Penalize(35); wrongTime = 0; }
            }
            else
            {
                wrongTime = 0;
                score += (int)(metres+travel)-(int)metres;
                metres += travel;
                clean += travel;
                if (clean>=100) { clean -= 100; score += 35; }
            }
            if (Time.time-lastCombo>4) combo = 0;
            if (misses!=Traffic.Main.nearMisses)
            {
                misses = Traffic.Main.nearMisses;
                if (!wrong) { combo = Mathf.Min(5,combo+1); score += combo*25; lastCombo = Time.time; }
            }
            if (crashes!=rider.crashes) { crashes = rider.crashes; collisions++; Penalize(200); }
            if (remaining<=0) Show(ScreenMode.Failed);
            else if ((destination-p).sqrMagnitude<144)
            {
                score += Mathf.CeilToInt(remaining*5);
                Show(ScreenMode.Finished);
            }
        }

        void Penalize(int amount) { score -= amount; clean = combo = 0; }
        void OnDestroy() => Time.timeScale = 1;
    }
}
