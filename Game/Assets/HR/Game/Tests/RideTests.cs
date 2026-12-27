using HR.Core;
using NUnit.Framework;
using UnityEngine;

namespace HR.Game.Tests
{
    public class RideTests
    {
        [Test]
        public void OneWayCannotBeTraversedBackwards()
        {
            var w = new WorldData {
                nodes = new[] { new RoadNode(), new RoadNode { x=10 }, new RoadNode { x=20 } },
                edges = new[] { new RoadEdge { a=0,b=1,length=10,oneway=true },
                    new RoadEdge { a=1,b=2,length=10 } }
            };
            w.nodes[0].edges.Add(0);
            w.nodes[1].edges.AddRange(new[] { 0,1 });
            w.nodes[2].edges.Add(1);
            var nav = new Navigation(w);
            Assert.IsTrue(nav.Find(0,2));
            Assert.AreEqual(20,nav.distance);
            Assert.IsFalse(nav.Find(2,0));
            Assert.IsTrue(nav.Find(2,1));
            Assert.IsFalse(nav.route[0].forward);
        }

        [Test]
        public void FollowerKeepsClearWhenLeaderStops()
        {
            float gap = 18, speed = 20;
            for (int i=0; i<500; i++)
            {
                float leader = i<15 ? 12 : 0;
                speed = Traffic.Follow(speed,22,gap,leader,.02f);
                gap += (leader-speed)*.02f;
                Assert.GreaterOrEqual(gap,.249f);
            }
            Assert.Less(speed,.01f);
        }

        [Test]
        public void OpposingPhasesAlwaysHaveClearance()
        {
            for (int i=0; i<4000; i++)
            {
                float t = i*.01f;
                if (Signals.Phase(t)!=HR.Core.Light.Red)
                    Assert.AreEqual(HR.Core.Light.Red,Signals.Phase(t+20));
            }
        }

        [Test]
        public void BikeAtNinetyIsStableAcrossGripChanges()
        {
            var state = new Handling { speed=25 };
            for (int i=0; i<3000; i++)
            {
                state.Step(1,Mathf.Sin(i*.03f),0,0,false,i<1500 ? 0 : 1,.02f);
                Assert.AreEqual(25,state.speed,.001f);
                Assert.Less(Mathf.Abs(state.lean),32);
                Assert.That(state.yaw,Is.InRange(0f,360f));
            }
            for (int i=0; i<300; i++) state.Step(0,0,1,1,false,1,.02f);
            Assert.AreEqual(0,state.speed);
            Assert.AreEqual(0,state.lean);
        }
    }
}
