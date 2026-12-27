using System.Linq;
﻿using HR.Core;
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
        Lane lane, target;
        public string location, targetName;
        public bool guiding, browsing;
        Vector3 previousNose;
        float lastDistance;
        Vector3 routedFrom;

        public bool Navigate(Lane finish,string label)
        {
            var candidate = new Navigation(map.world);
            if (!candidate.Guide(map.Nearest(rider.transform.position),finish)) return false;
            nav = candidate;
            guiding = true;
            target = finish;
            targetName = label;
            finish.Pose(out destination,out _);
            routedFrom = rider.transform.position;
            distance = lastDistance = nav.distance;
            nextRoute = Time.time+2;
            return true;
        }

        public static bool Crossed(Vector3 before,Vector3 now,SignalHead h,RoadEdge e)
        {
            float a = Vector3.Dot(before-h.pos,h.facing), b = Vector3.Dot(now-h.pos,h.facing);
            if (a<=0 || b>0) return false;
            float side = Vector3.Dot(Vector3.Lerp(before,now,a/(a-b))-h.pos,RoadMath.Right(-h.facing))-.55f;
            return side>=0 && side<=(e.oneway ? e.width : e.width*.5f);
        }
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
            else if (automation || Streets.Arg("-map")!=null || Streets.Arg("-destination")!=null || Streets.Arg("-keys")!=null || Streets.Arg("-start")!=null) StartRide(Streets.Arg("-rush")!=null);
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
            previousNose = previous+rider.transform.forward*rider.model.half.z;
            guiding = browsing = false;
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
                target = map.starts[goal];
                targetName = map.names[goal];
                guiding = true;
                distance = lastDistance = nav.distance;
                remaining = 40+distance/10;
            }
            string requested = Streets.Arg("-destination");
            if (!string.IsNullOrEmpty(requested))
            {
                bool found = false;
                var pair = requested.Split(',');
                if (pair.Length==2 && float.TryParse(pair[0],out float gx) && float.TryParse(pair[1],out float gz))
                    found = Navigate(map.Nearest(new Vector3(gx,0,gz)),map.Neighbourhood(new Vector3(gx,0,gz)));
                for (int i=0; i<map.names.Length && !found; i++)
                    if (string.Equals(requested,map.names[i],System.StringComparison.OrdinalIgnoreCase))
                        found = Navigate(map.starts[i],map.names[i]);
                foreach (var point in map.places.Concat(map.landmarks))
                    if (!found && string.Equals(requested,point.name,System.StringComparison.OrdinalIgnoreCase))
                        found = Navigate(map.Nearest(new Vector3(point.x,0,point.z)),point.name);
                Debug.Log($"HR CHECK destination {requested} {(found ? "PASS" : "FAIL")} {distance:F0} m");
                if (found && rush) remaining = 40+distance/10;
            }
            Show(ScreenMode.Playing);
        }

        void Update()
        {
            if (browsing) return;
            if (Streets.Down(KeyCode.Escape) && (!automation || Streets.Arg("-press")!=null))
            {
                if (screen==ScreenMode.Playing) Show(ScreenMode.Paused);
                else if (screen==ScreenMode.Paused) Show(ScreenMode.Playing);
            }
            if (screen!=ScreenMode.Playing || Signals.ReplayTime>=0 || !Hub.WorldReady()) return;
            float dt = Time.deltaTime;
            Vector3 p = rider.transform.position;
            Vector3 nose = p+rider.transform.forward*rider.model.half.z;
            if (resets!=rider.resets)
            {
                previous = p;
                previousNose = nose;
                resets = rider.resets;
                if (rush) Penalize(75);
            }
            if (Time.time>=nextCheck)
            {
                lane = map.Under(p,rider.transform.forward);
                nextCheck = Time.time+.25f;
                string street = Streets.Street(map.world,lane.edge), area = map.Neighbourhood(p);
                location = street.Length==0 ? area : area.Length==0 ? street : street+"  /  "+area;
                lane.Pose(out _,out var dir);
                bool was = wrong;
                wrong = Vector3.Dot(dir,rider.transform.forward)<-.45f && Hub.PlayerSpeed>2;
                if (wrong && !was) Debug.Log($"HR WRONG SIDE at {p:F0} on {lane.edge.index} {location}");
                if (guiding && Time.time>=nextRoute && (p-routedFrom).sqrMagnitude>16)
                {
                    routedFrom = p;
                    if (nav.Guide(lane,target)) distance = lastDistance = nav.distance;
                    else distance = Vector3.Distance(p,destination);
                    nextRoute = Time.time+1.5f;
                }
            }
            float travel = Vector3.Distance(p,previous);
            previous = p;
            if (guiding) distance = Mathf.Max(0,distance+(wrong ? travel : -travel));
            if (!rush)
            {
                if (guiding && (destination-p).sqrMagnitude<144) { guiding = false; nav.points.Clear(); }
                return;
            }
            if (travel>0 && Time.time-lastRed>1)
            {
                foreach (var h in Hub.Signals)
                {
                    if ((p-h.pos).sqrMagnitude>900 || !Crossed(previousNose,nose,h,map.world.edges[h.edge])
                        || Hub.SignalState(h.node,h.edge)!=HR.Core.Light.Red) continue;
                    Red();
                    lastRed = Time.time;
                    break;
                }
            }
            previousNose = nose;
            remaining -= dt;
            if (Hub.PlayerSpeed<0) travel = 0;
            Award(travel,dt,p);
        }

        void Red() { reds++; Penalize(150); }

        void Award(float travel,float dt,Vector3 p)
        {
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

        internal void CheckScoring()
        {
            var saved = destination;
            float clock = remaining;
            remaining = 10;
            destination = Vector3.forward*100;
            Red();
            wrong = true;
            Award(0,1,Vector3.zero);
            wrong = false;
            Traffic.Main.nearMisses++;
            Award(0,0,Vector3.zero);
            bool ok = score==-160 && combo==1 && reds==1;
            rider.crashes++;
            Award(0,0,destination);
            ok &= score==-310 && collisions==1 && combo==0 && screen==ScreenMode.Finished;
            Debug.Log($"HR CHECK scoring {(ok ? "PASS" : "FAIL")} score {score}");
            score = reds = collisions = 0;
            misses = --Traffic.Main.nearMisses;
            crashes = --rider.crashes;
            destination = saved;
            remaining = clock;
            Show(ScreenMode.Playing);
        }

        public float UntilTurn => Mathf.Max(0,nav.turnDistance+distance-lastDistance);
        void Penalize(int amount) { score -= amount; clean = combo = 0; }
        void OnDestroy() => Time.timeScale = 1;
    }
}
