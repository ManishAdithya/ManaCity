using HR.Core;
using UnityEngine;

namespace HR.Game
{
    [DefaultExecutionOrder(-10)]
    public sealed class Walkers : MonoBehaviour, IGameSystem
    {
        public int Order => -600;
        sealed class Walker
        {
            public Transform body;
            public Animation gait;
            public Lane lane;
            public float speed, wait, inset, crossAt;
            public bool crossing, stands, walking, started;
            public void Animate(bool moving)
            {
                if (!gait || (started && walking==moving)) return;
                started = true;
                walking = moving;
                gait.CrossFade(moving ? "walk" : "idle",.25f);
                if (moving) gait["walk"].speed = speed/1.25f;
            }
            public Vector3 target;
        }
        readonly Walker[] people = new Walker[64];
        readonly System.Random rng = new(521);

        public void Begin(WorldData w)
        {
            var models = Resources.LoadAll<GameObject>("People");
            for (int i=0; i<people.Length; i++)
            {
                var obj = new GameObject("Walker") { layer=Layers.Pedestrian };
                obj.transform.SetParent(transform,false);
                if (models.Length>0)
                {
                    var art = Instantiate(models[i%models.Length],obj.transform,false);
                    art.transform.localRotation = Quaternion.Euler(0,180,0); // the skinned people face -Z
                    foreach (var t in art.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Pedestrian;
                }
                var p = people[i] = new Walker { body=obj.transform, gait=obj.GetComponentInChildren<Animation>(), speed=1.1f+(float)rng.NextDouble()*.65f, inset=.6f+(float)rng.NextDouble()*1.3f, stands=i%3==2 };
                if (p.gait) p.gait.cullingType = AnimationCullingType.BasedOnRenderers;
                Place(p);
            }
        }

        void Place(Walker p)
        {
            float angle = (float)rng.NextDouble()*Mathf.PI*2;
            var point = Hub.Player.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*rng.Next(15,125);
            p.lane = Streets.Map.Nearest(point);
            p.lane.lane = 0;
            p.lane.forward = p.lane.edge.oneway || rng.Next(2)==0;
            p.lane.s = Mathf.Lerp(p.lane.Start,p.lane.Stop,(float)rng.NextDouble());
            p.crossAt = rng.Next(5)==0 ? Mathf.Lerp(p.lane.s,p.lane.Stop,.55f) : p.lane.Stop;
            p.crossing = false;
            p.wait = 0;
            p.body.position = Kerb(p);
            if (!p.stands) return;
            // people waiting, chatting or shopping: two in three have someone to face
            p.lane.Pose(out _,out var d);
            p.body.forward = Quaternion.Euler(0,rng.Next(360),0)*d;
            if (partner!=null && rng.Next(3)>0 && (partner.body.position-Hub.Player.position).sqrMagnitude<150*150)
            {
                p.body.position = partner.body.position+partner.body.forward*.95f;
                p.body.forward = -partner.body.forward;
                partner = null;
            }
            else partner = p;
        }
        Walker partner;

        static Vector3 Kerb(Walker w)
        {
            var lane = w.lane;
            lane.Pose(out var p,out var d);
            return p-RoadMath.Right(d)*(RoadMath.LaneOffset(lane.edge,0)+lane.edge.width*.5f+w.inset)+Vector3.up*(lane.edge.Major ? .165f : 0);
        }

        void Update()
        {
            if (Time.timeScale==0) return;
            long start = Cost.Start();
            Vector3 rider = Hub.Player.position;
            float dt = Time.deltaTime;
            foreach (var p in people)
            {
                Vector3 here = p.body.position;
                if ((here-rider).sqrMagnitude>190*190) { Place(p); continue; }
                if (p.stands) { p.Animate(false); continue; }
                float step = p.speed*dt;
                if (!p.crossing)
                {
                    p.lane.s = Mathf.Min(p.crossAt,p.lane.s+step);
                    p.target = Kerb(p);
                    if (p.lane.s>=p.crossAt && (here-p.target).sqrMagnitude<.04f)
                    {
                        p.wait += dt;
                        p.Animate(false);
                        if (p.wait<2 || (p.crossAt==p.lane.Stop && Hub.Signalled(p.lane.Exit,p.lane.edge.index)
                            && Hub.SignalState(p.lane.Exit,p.lane.edge.index)!=HR.Core.Light.Red)) continue;
                        p.lane.Pose(out _,out var d);
                        var across = here+RoadMath.Right(d)*(p.lane.edge.width+2*p.inset);
                        if (Physics.CheckCapsule(here+Vector3.up,across+Vector3.up,1.1f,
                            (1<<Layers.Traffic)|(1<<Layers.Player),QueryTriggerInteraction.Ignore)) continue;
                        p.target = across;
                        p.crossing = true;
                    }
                }
                if ((p.target-here).sqrMagnitude>.00001f) p.body.forward = (p.target-here).normalized;
                bool moving = (p.target-here).sqrMagnitude>.0004f;
                p.Animate(moving);
                p.body.position = Vector3.MoveTowards(here,p.target,step);
                if (p.crossing && (p.target-p.body.position).sqrMagnitude<.01f)
                {
                    p.lane.forward = !p.lane.forward;
                    p.lane.s = p.lane.edge.length-p.crossAt;
                    p.crossAt = p.lane.Stop;
                    p.crossing = false;
                    p.wait = 0;
                }
            }
            Cost.Stop("street",start);
        }
    }
}
