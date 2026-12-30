using HR.Core;
using NUnit.Framework;
using UnityEngine;

namespace HR.Game.Tests
{
    public class RideTests
    {
        [TestCase(2)]
        [TestCase(0)]
        public void HandsStayOnTheGripsWhenTheBarsTurn(int type)
        {
            var street = new GameObject("street");
            try
            {
                var vehicle = new Vehicle(street.transform,type,true);
                Transform Part(string name) => System.Array.Find(street.GetComponentsInChildren<Transform>(true),t => t.name==name);
                var bars = Part("Steer");
                // where the grips are on the bars; the marker of the auto does not turn with them
                Vector3 left = bars.InverseTransformPoint(Part("Grip_L").position), right = bars.InverseTransformPoint(Part("Grip_R").position);
                foreach (float steer in new[] { 0f, 1f, -1f })
                {
                    for (int i=0; i<120; i++) vehicle.Animate(new Controls { steer=steer },1/60f);
                    foreach (var (side,at) in new[] { ("L",left), ("R",right) })
                    {
                        var arm = Part("Arm_"+side).GetComponent<SkinnedMeshRenderer>();
                        Assert.IsNotNull(arm,"the arms must be imported with their skin");
                        Assert.Greater(arm.sharedMesh.blendShapeCount,1,"finger shapes");
                        var skin = new Mesh();
                        arm.BakeMesh(skin,true);
                        float nearest = 9;
                        foreach (var v in skin.vertices)
                            nearest = Mathf.Min(nearest,Vector3.Distance(arm.transform.TransformPoint(v),bars.TransformPoint(at)));
                        Object.DestroyImmediate(skin);
                        Assert.Less(nearest,.02f,$"{side} hand at steer {steer}");
                    }
                }
            }
            finally { Object.DestroyImmediate(street); }
        }

        [Test]
        public void ABusOnAShortLinkStillStandsInTheJunction()
        {
            Assert.IsTrue(Traffic.Straddles(8,5.5f));
            Assert.IsFalse(Traffic.Straddles(8,1));
            Assert.IsFalse(Traffic.Straddles(40,5.5f));
        }

        [Test]
        public void DryStreetHasNoNoiseBedAndSilentSlidersSilenceAllEffects()
        {
            var sound = new StreetSound(24000);
            var samples = new float[48000];
            sound.Mix(samples,2,true,false,14,1,1);
            Assert.IsFalse(System.Array.Exists(samples,x => x!=0));
            sound.rain = sound.wetness = 1;
            sound.Call(StreetSound.Sound.Horn,1,0);
            sound.Call(StreetSound.Sound.Passing,1,0);
            sound.Mix(samples,2,true,false,14,0,0);
            Assert.IsFalse(System.Array.Exists(samples,x => x!=0));
            sound.Mix(samples,2,true,false,14,1,0);
            Assert.IsTrue(System.Array.Exists(samples,x => Mathf.Abs(x)>.001f));
            Assert.IsFalse(System.Array.Exists(samples,x => Mathf.Abs(x)>.12f));
        }

        [Test]
        public void CallsAreQuietPannedAndEndInSilence()
        {
            foreach (StreetSound.Sound kind in System.Enum.GetValues(typeof(StreetSound.Sound)))
            {
                var sound = new StreetSound(12000);
                var samples = new float[24000];
                sound.Call(kind,1,-.65f);
                sound.Mix(samples,2,true,false,0,1,1);
                float left = 0, right = 0;
                for (int i=0; i<samples.Length; i+=2)
                {
                    left += samples[i]*samples[i];
                    right += samples[i+1]*samples[i+1];
                }
                Assert.Greater(left,2*right,kind.ToString());
                Assert.Less(Mathf.Sqrt(left/12000),.045f,kind.ToString());
                for (int i=0; i<9; i++) sound.Mix(samples,2,true,false,0,1,1);
                System.Array.Clear(samples,0,samples.Length);
                sound.Mix(samples,2,true,false,0,1,1);
                Assert.IsFalse(System.Array.Exists(samples,x => x!=0),kind.ToString());
            }
        }

        [Test]
        public void RainChangesPaceSeparationAndFootfallIndependently()
        {
            Assert.AreEqual(1,Traffic.RainPace(0));
            Assert.That(Traffic.RainPace(1),Is.InRange(.85f,.9f));
            Assert.Greater(Traffic.RainGap(.8f,1),Traffic.RainGap(.8f,0));
            Assert.Less(Walkers.Activity(0,1),Walkers.Activity(0,0));
            Assert.Less(Walkers.Activity(1,1),Walkers.Activity(0,1));
            Assert.Greater(Walkers.Activity(1,1),0);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WetStoppingDistanceIsLongerButStillPredictable(bool auto)
        {
            float Stop(float wet)
            {
                var h = new Handling { speed=14 };
                float d = 0;
                for (int i=0; i<200; i++) { h.Step(0,0,1,1,auto,wet,.02f); d += h.speed*.02f; }
                Assert.Zero(h.speed);
                return d;
            }
            Assert.That(Stop(1)/Stop(.066f),Is.InRange(1.15f,1.32f));
        }

        [TestCase(true,30f)]
        [TestCase(false,70f)]
        public void BothAxlesClearTheBreakerBeforeAccelerating(bool forward,float middle)
        {
            var lane = new Lane { forward=forward,edge=new RoadEdge { hump=30,length=100 } };
            Assert.Greater(lane.BreakerSpeed(middle-18,1),7);
            Assert.That(lane.BreakerSpeed(middle-1,1)*3.6f,Is.InRange(12f,15f));
            Assert.AreEqual(lane.BreakerSpeed(middle-1,1),lane.BreakerSpeed(middle+1,1));
            Assert.IsTrue(float.IsPositiveInfinity(lane.BreakerSpeed(middle+2,1)));
            lane.edge.hump = -1;
            Assert.IsTrue(float.IsPositiveInfinity(lane.BreakerSpeed(middle,1)));
        }

        [TestCase(5)]
        [TestCase(8)]
        [TestCase(12)]
        public void ApproachingTrafficActuallySlowsBeforeTheFrontWheelClimbs(float cruise)
        {
            var l = new Lane { edge=new RoadEdge { hump=46,length=100 },forward=true };
            float speed = cruise, acceleration = 0, peak = 0;
            for (int i=0; l.s<48 && i<800; i++)
            {
                float desired = Mathf.Min(cruise,l.BreakerSpeed(l.s,1));
                speed = Traffic.Cruise(speed,desired,80,0,.02f,.95f,ref acceleration);
                l.s += .02f*speed;
                if (Mathf.Abs(l.s-46)<1.6f) peak = Mathf.Max(peak,speed);
            }
            Assert.GreaterOrEqual(l.s,48);
            Assert.That(peak*3.6f,Is.InRange(12f,15f));
        }

        [Test]
        public void BreakerKickFollowsWheelRiseAndSpeed()
        {
            Assert.Zero(Rider.WheelKick(0,.04f,0));
            Assert.Zero(Rider.WheelKick(9,.01f,.04f));
            Assert.Less(Rider.WheelKick(4,.04f,0),Rider.WheelKick(9,.04f,0));
            Assert.AreEqual(1,Rider.WheelKick(25,.075f,0));
        }

        [Test]
        public void PhotoCameraStaysAboveGroundWithinReachAndOutsideFlatWalls()
        {
            Vector3 flat = new(88,0,64);
            Vector3 bike = Relief.Lift(flat), eye = bike+Vector3.up*1.5f;
            Assert.AreEqual(bike.y+.25f,PhotoMode.Constrain(bike,eye,bike-Vector3.up).y,.001f);
            Assert.AreEqual(60,Vector3.Distance(bike,PhotoMode.Constrain(bike,eye,bike+Vector3.up*100)),.001f);
            var wall = new GameObject("Wall") { layer=Layers.Static };
            try
            {
                wall.transform.position = flat+Vector3.up*2+Vector3.right*2;
                wall.AddComponent<BoxCollider>().size = new Vector3(.1f,4,10);
                Physics.SyncTransforms();
                Assert.AreEqual(eye,PhotoMode.Constrain(bike,eye,eye+Vector3.right*4));
                Assert.AreEqual(eye+Vector3.left,PhotoMode.Constrain(bike,eye,eye+Vector3.left));
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [Test]
        public void GradeChangesCoastingButNeverStartsAStoppedBike()
        {
            var up = new Handling { speed=12 };
            var down = up;
            var stopped = new Handling();
            for (int i=0; i<100; i++)
            {
                up.Step(0,0,0,0,false,0,.02f,grade:.055f);
                down.Step(0,0,0,0,false,0,.02f,grade:-.055f);
                stopped.Step(0,0,1,0,false,0,.02f,grade:-.1f);
            }
            Assert.Less(up.speed,down.speed);
            Assert.AreEqual(0,stopped.speed);
            Assert.IsFalse(Walkers.CanCross(new RoadEdge { level=Relief.Storey }));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void SteeringCanPauseButCannotReverseDuringHold(float side)
        {
            Assert.AreEqual(0,Traffic.Steer(0,-side,.1f,side));
            Assert.AreEqual(.1f*side,Traffic.Steer(0,side,.1f,side));
            Assert.AreEqual(-.1f*side,Traffic.Steer(0,-side,.1f,0));
        }

        [TestCase(0f)]
        [TestCase(1.3f)]
        [TestCase(-.65f)]
        public void SteeringRequiresWheelTravel(float distance)
        {
            Assert.AreEqual(.24f*Mathf.Abs(distance),Traffic.SteeringLimit(false,distance),.00001f);
            Assert.AreEqual(.42f*Mathf.Abs(distance),Traffic.SteeringLimit(true,distance),.00001f);
        }

        [Test]
        public void OneHitchIsNotASlowComputer()
        {
            var frames = new float[16];
            for (int i=0; i<9; i++) frames[i] = 1/60f;
            frames[3] = frames[7] = .4f;
            Assert.Less(Comfort.Median(frames,9),Comfort.Slow);
            for (int i=0; i<9; i++) frames[i] = 1/30f;
            Assert.Greater(Comfort.Median(frames,9),Comfort.Slow);
            Assert.AreEqual(0,Comfort.Median(frames,0));
        }

        // A bend in the road, or a line one metre to the side: the vehicle turns onto it and stays there.
        [TestCase(.95f,true)]
        [TestCase(1.35f,false)]
        [TestCase(2.2f,false)]
        [TestCase(3.75f,false)]
        [TestCase(5.25f,false)]
        public void DriversSettleOnTheirLineWithoutWeaving(float half,bool small)
        {
            foreach (float speed in new[] { 1.5f,3.7f,8,12 })
            foreach (float corner in new[] { 0,15,30 })
            {
                const float dt = .02f;
                float x = corner==0 ? -1 : 0, facing = -corner*Mathf.Deg2Rad, rate = 0, widest = 0, before = 0;
                int turns = 0;
                for (int i=0; i<700; i++)
                {
                    x += Mathf.Sin(facing)*speed*dt;
                    rate = Traffic.TurnRate(rate,-x,-facing,speed,half,small,dt);
                    facing += rate*dt;
                    // Reversals of the nose bigger than a degree on the other side of the road's direction.
                    if (Mathf.Abs(facing)>Mathf.Deg2Rad && facing*before<0) turns++;
                    if (Mathf.Abs(facing)>Mathf.Deg2Rad) before = facing;
                    if (i>=500) widest = Mathf.Max(widest,Mathf.Abs(facing));
                }
                string where = $"half {half} at {speed} m/s, corner {corner}";
                Assert.LessOrEqual(turns,1,where);
                Assert.Less(widest,.02f,where);
                Assert.Less(Mathf.Abs(x),.3f,where);
            }
        }

        [Test]
        public void OversizeBusKeepsOneCentreOnANarrowRoad()
        {
            var lane = new Lane { edge=new RoadEdge { width=4, lanes=1 } };
            float centre = Traffic.RoadOffset(lane,1.3f,-2);
            Assert.AreEqual(centre,Traffic.RoadOffset(lane,1.3f,2),.00001f);
            Assert.AreEqual(centre,Traffic.RoadOffset(lane,1.3f,centre),.00001f);
        }

        [Test]
        public void EveningPoolMixIncludesAllEightBodyTypes()
        {
            var counts = new int[8];
            for (int i=0; i<40; i++) counts[Traffic.TypeAt(i)]++;
            Assert.AreEqual(20,counts[1]+counts[2]);
            Assert.AreEqual(10,counts[0]);
            foreach (int count in counts) Assert.Greater(count,0);
        }

        [Test]
        public void RushHourAddsTrafficEvenAtTheBusiestJunction()
        {
            foreach (int normal in new[] { 36,100,Traffic.MaxFleet })
            {
                Assert.Less(Traffic.Population(normal,184,0),normal);
                Assert.AreEqual(normal,Traffic.Population(normal,184,1));
                Assert.Greater(Traffic.Population(normal,184,2),normal);
            }
        }

        [Test]
        public void ShopsAndSignalsIncreaseTrafficUpToThePoolLimit()
        {
            int highway = Traffic.FleetTarget(true,0,200);
            Assert.Less(Traffic.FleetTarget(false,0,200),highway);
            Assert.Greater(Traffic.FleetTarget(true,5,200),highway);
            Assert.Greater(Traffic.FleetTarget(true,0,25),highway);
            Assert.AreEqual(Traffic.MaxFleet,Traffic.FleetTarget(true,100,0));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FilteringStaysInsideTheCarriageway(bool oneWay)
        {
            var road = new RoadEdge { width=oneWay ? 7 : 14, lanes=2, oneway=oneWay };
            var l = new Lane { edge=road };
            Assert.AreEqual(-1.26f,Traffic.RoadOffset(l,.4f,-4),.001f);
            Assert.AreEqual(1.75f,Traffic.RoadOffset(l,.4f,1.75f),.001f);
            l.lane = 1;
            Assert.AreEqual(1.26f,Traffic.RoadOffset(l,.4f,4),.001f);
        }

        [Test]
        public void ObliqueCrossingChecksTheWholeRoadAndTheApproachingBonnet()
        {
            var from = new Vector3(-7,0,2);
            var to = new Vector3(7,0,16);
            var car = new Vector3(.9f,.75f,2);
            Assert.IsTrue(Traffic.Approaching(from,to,Vector3.zero,Vector3.forward,car,9));
            Assert.IsFalse(Traffic.Approaching(from,to,Vector3.zero,Vector3.forward,car,1));
            Assert.IsFalse(Traffic.Approaching(from,to,Vector3.zero,Vector3.back,car,9));
            Assert.IsTrue(Traffic.Approaching(from,to,Vector3.zero,Vector3.back,car,-9));
        }

        [Test]
        public void SweptCornersWarnBeforeContactButIgnoreClearingTraffic()
        {
            var car = new Vector3(.9f,.8f,2);
            var bus = new Vector3(1.25f,1.6f,5.25f);
            float Crossing(float along,float across,float closing) =>
                Traffic.ConflictTime(new Vector3(across,0,along),new Vector3(-closing,0,8),
                    Vector3.forward,car,Vector3.right,bus);
            Assert.That(Crossing(10,-7,6),Is.InRange(.7f,1.2f));
            Assert.IsTrue(float.IsPositiveInfinity(Crossing(10,7,6)));
            Assert.IsTrue(float.IsPositiveInfinity(Crossing(10,-20,3)));
            Assert.IsTrue(float.IsPositiveInfinity(Traffic.ConflictTime(Vector3.right*3,
                Vector3.forward*6,Vector3.forward,car,Vector3.forward,car)));
        }

        [Test]
        public void ProgressiveBrakingAndAStableQueueGap()
        {
            float v = 11, gap = 32, acceleration = 0;
            for (int i=0; i<750; i++)
            {
                float old = v, previous = acceleration;
                v = Traffic.Cruise(old,14,gap,0,.02f,1,ref acceleration);
                gap -= v*.02f;
                Assert.That(old-v,Is.LessThanOrEqualTo(.14f));
                Assert.Greater(gap,.85f);
                if (i<10) Assert.LessOrEqual(Mathf.Abs(previous-acceleration),.161f);
            }
            Assert.Less(v,.01f);
            Assert.That(gap,Is.InRange(1f,1.2f));
        }

        [Test]
        public void KerbAndSeamFilteringRemainOnTheLeftCarriageway()
        {
            var l = new Lane { edge=new RoadEdge { width=14,lanes=2 } };
            float kerb = Traffic.FilterLine(l,.37f,-1);
            Assert.Less(kerb,-1);
            Assert.GreaterOrEqual(kerb+RoadMath.LaneOffset(l.edge,0)-.37f,-7);
            Assert.AreEqual(1.75f,Traffic.FilterLine(l,.37f,1),.001f);
            l.lane = 1;
            Assert.Less(Traffic.FilterLine(l,.37f,1)+RoadMath.LaneOffset(l.edge,1)+.37f,0);
        }

        [TestCase(true,8,20)]
        [TestCase(false,5,25)]
        public void KerbWaitRange(bool bus,int first,int last)
        {
            Assert.AreEqual(first,Traffic.Dwell(bus,0));
            Assert.AreEqual(last,Traffic.Dwell(bus,1));
            Assert.That(Traffic.Dwell(bus,.55f),Is.InRange((float)first,(float)last));
        }

        [Test]
        public void LongerHeadwayBrakesEarlier()
        {
            Assert.Greater(Traffic.Follow(8,12,9,7,.02f,.6f),Traffic.Follow(8,12,9,7,.02f,1.2f));
        }

        [Test]
        public void NoCrossingIntoAMedianOrAcrossABridge()
        {
            var road = new RoadEdge { speed=60, oneway=true };
            Assert.IsFalse(Walkers.CanCross(road));
            road.oneway = false;
            Assert.IsTrue(Walkers.CanCross(road));
            road.bridge = true;
            Assert.IsFalse(Walkers.CanCross(road));
        }

        [Test]
        public void CrossingAllowsForClosingSpeedAndIgnoresDepartingCars()
        {
            var car = new Vector3(.9f,.75f,2);
            bool Near(float z,float speed) => Traffic.Approaching(Vector3.left*5,Vector3.right*5,
                Vector3.forward*z,Vector3.forward,car,speed);
            Assert.IsTrue(Near(-12,10));
            Assert.IsFalse(Near(-12,2));
            Assert.IsFalse(Near(4,10));
            Assert.IsTrue(Near(1,0));
            Assert.IsTrue(Near(2.4f,0));
            Assert.IsFalse(Near(2.8f,0));
        }

        [Test]
        public void BusUsesTheKerbGapBesideAStoppedBikeOnlyIfItFits()
        {
            // 3.5 m lane, 2.5 m bus, 10 cm to kerb, bike on the seam.
            float clearance = 1.25f+.34f+.7f;
            float offset = Traffic.PassingOffset(1.75f,clearance,-.4f,7.4f,.2f);
            Assert.AreEqual(-.4f,offset,.001f);
            Assert.GreaterOrEqual(1.75f-offset-1.25f-.34f,.5f);
            Assert.Greater(Traffic.PassingOffset(1.6f,clearance,-.4f,7.4f,.2f),3.5f);
            Assert.AreEqual(.4f,Traffic.PassingOffset(-1.75f,clearance,-7.4f,.4f,.2f),.001f);
        }

        [Test]
        public void FilteredBikeOnTheLeftYieldsToAnAutoTurningAcrossIt()
        {
            var through = new Lane { forward=true,edge=new RoadEdge { a=1,b=2,lanes=1,width=8,
                trimA=3,length=10,line=new[] { Vector3.zero,Vector3.forward*10 },dist=new[] { 0f,10f } } };
            var left = new Lane { forward=false,edge=new RoadEdge { a=3,b=1,lanes=1,width=3.8f,
                trimB=5,length=10,line=new[] { Vector3.left*10,Vector3.zero },dist=new[] { 0f,10f } } };
            Assert.IsTrue(Traffic.CrossesExit(through,left,Vector3.right,-1.6f));
            Assert.IsTrue(Traffic.CrossesExit(left,through,Vector3.right,1.6f));
            Assert.IsFalse(Traffic.CrossesExit(through,left,Vector3.right,1.6f));
            Assert.IsFalse(Traffic.CrossesExit(left,through,Vector3.right,-1.6f));
        }

        [Test]
        public void BusReservesItsOwnExitAndCrossingPathsButNotParallelLanes()
        {
            var road = new RoadEdge { a=1,b=2,lanes=3 };
            var onward = new RoadEdge { a=2,b=3,lanes=3 };
            var bus = new Lane { edge=road,forward=true };
            var exit = new Lane { edge=onward,forward=true };
            var other = new Lane { edge=road,forward=true,lane=1 };
            var next = new Lane { edge=onward,forward=true,lane=1 };
            Assert.IsFalse(Traffic.ConflictingMerge(bus,exit,other,next,true));
            Assert.IsTrue(Traffic.ConflictingMerge(bus,exit,other,exit,true));
            Assert.IsTrue(Traffic.ConflictingMerge(bus,next,other,exit,true));
            Assert.IsTrue(Traffic.ConflictingMerge(bus,next,other,exit,false));
            Assert.IsFalse(Traffic.ConflictingMerge(bus,exit,other,next,false));
            road.line = new[] { Vector3.zero, Vector3.forward*8 };
            road.dist = new[] { 0f,8f };
            road.length = 8;
            other.edge = new RoadEdge { a=4,b=2,lanes=2,length=8,
                line=new[] { Vector3.left*8,Vector3.zero },dist=road.dist };
            Assert.IsTrue(Traffic.ConflictingMerge(bus,exit,other,next,true));
            other.edge.line = new[] { Vector3.right*4,Vector3.right*4+Vector3.forward*8 };
            Assert.IsFalse(Traffic.ConflictingMerge(bus,exit,other,next,true));
        }

        [Test]
        public void RoundaboutEndsAtTheOutgoingRoad()
        {
            var map = new WorldData { nodes=new RoadNode[4], edges=new RoadEdge[4] };
            for (int i=0; i<4; i++) map.nodes[i] = new RoadNode();
            for (int i=0; i<4; i++)
            {
                int from = i==3 ? 1 : i;
                map.edges[i] = new RoadEdge { a=from, b=i==3 ? 3 : (i+1)%3, index=i,
                    speed=50, length=18, oneway=true, name=i==3 ? "Exit" : "Circle" };
                map.nodes[from].edges.Add(i);
                map.nodes[map.edges[i].b].edges.Add(i);
            }
            Assert.IsTrue(Traffic.OnCircle(map,map.edges[0]));
            Assert.IsFalse(Traffic.OnCircle(map,map.edges[3]));
            map.edges[2].oneway = false;
            Assert.IsFalse(Traffic.OnCircle(map,map.edges[0]));
        }

        [Test]
        public void StoppedTruckCannotClaimAnOccupiedExitOnAShortLink()
        {
            Assert.IsFalse(Traffic.EntersJunction(-1.2f,0));
            Assert.IsFalse(Traffic.EntersJunction(0,0));
            Assert.IsFalse(Traffic.EntersJunction(.2f,.1f));
            Assert.IsTrue(Traffic.EntersJunction(-1.2f,.01f));
            Assert.IsTrue(Traffic.EntersJunction(.1f,.1f));
        }

        [Test]
        public void WaitingMergeGetsTheNextGapInArrivalOrder()
        {
            Assert.IsFalse(Traffic.MergeTurn(1,20,3,10,1));
            Assert.IsTrue(Traffic.MergeTurn(6,20,3,10,1));
            Assert.IsFalse(Traffic.MergeTurn(6,10,1,20,3));
            Assert.IsTrue(Traffic.MergeTurn(6,20,3,20,1));
            Assert.IsFalse(Traffic.MergeTurn(6,20,3,0,1));
        }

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
        public void MajorRoadFirstThenArrivalThenStableTieBreak()
        {
            Assert.IsTrue(Traffic.GoesFirst(true,30,5,false,1,2));
            Assert.IsTrue(Traffic.GoesFirst(false,10,9,false,11,2));
            Assert.IsFalse(Traffic.GoesFirst(true,10,9,true,10,2));
            Assert.IsTrue(Traffic.GoesFirst(true,10,2,true,10,9));
        }

        [Test]
        public void LongWaitGivesEarlierMinorApproachItsTurn()
        {
            Assert.IsFalse(Traffic.GoesFirst(false,1,3,true,20,1));
            Assert.IsTrue(Traffic.GoesFirst(false,1,3,true,20,1,true));
        }

        [Test]
        public void NarrowLaneTakesOneAtATime()
        {
            Assert.IsFalse(Traffic.FitsPast(3.8f,.65f,.65f));
            Assert.IsTrue(Traffic.FitsPast(6,.9f,.9f));
            Assert.IsFalse(Traffic.FitsPast(6,1.3f,1.3f));
        }

        [Test]
        public void OnlyTurnBackOnWideTwoWayRoads()
        {
            var road = new RoadEdge { width=6, length=50 };
            Assert.IsTrue(Traffic.CanTurnBack(road,3.8f));
            Assert.IsFalse(Traffic.CanTurnBack(road,10.5f));
            Assert.IsFalse(Traffic.CanTurnBack(new RoadEdge { width=11,length=86 },7.5f));
            Assert.IsTrue(Traffic.CanTurnBack(new RoadEdge { width=14,length=86 },7.5f));
            road.oneway = true;
            Assert.IsFalse(Traffic.CanTurnBack(road,1.8f));
        }

        [Test]
        public void PruneNarrowDeadEndBackToTheLastUsableTurnaround()
        {
            var w = new WorldData {
                nodes=new[] { new RoadNode(),new RoadNode(),new RoadNode(),new RoadNode() },
                edges=new[] { new RoadEdge { a=0,b=1,width=6,length=50 },
                    new RoadEdge { a=1,b=2,width=4.1f,length=80 },
                    new RoadEdge { a=2,b=3,width=4.2f,length=15 } }
            };
            for (int i=0; i<3; i++)
            {
                w.edges[i].index = i;
                w.nodes[i].edges.Add(i);
                w.nodes[i+1].edges.Add(i);
            }
            var car = Traffic.Routes(w,1.78f,4.5f,false);
            Assert.IsTrue(car[0]);
            Assert.IsFalse(car[2]);
            Assert.IsFalse(car[4]);
            Assert.IsTrue(car[5]);
            Assert.IsTrue(Traffic.Routes(w,.7f,2,false)[2]);
            Assert.IsFalse(Traffic.CanTurnBack(new RoadEdge { width=5.5f,length=8.5f },2.7f));
        }

        [Test]
        public void RoomBeyondJunctionIncludesRearOfBus()
        {
            Assert.IsTrue(Traffic.ExitSpace(3.8f,7));
            Assert.IsFalse(Traffic.ExitSpace(10.5f,7));
            Assert.IsTrue(Traffic.ExitSpace(10.5f,11.5f));
        }

        [Test]
        public void MergingLeavesRoomForClosingTraffic()
        {
            Assert.IsFalse(Traffic.MergeSpace(4,5,10));
            Assert.IsTrue(Traffic.MergeSpace(10,5,10));
            Assert.IsFalse(Traffic.MergeSpace(.4f,6,0));
        }

        [Test]
        public void RecoveryRespectsMirrorRangeAndForwardView()
        {
            Assert.IsFalse(Traffic.OutOfView(Vector3.back*95,Vector3.forward));
            Assert.IsFalse(Traffic.OutOfView(Vector3.forward*210,Vector3.forward));
            Assert.IsTrue(Traffic.OutOfView(Vector3.back*110,Vector3.forward));
        }

        [Test]
        public void TurningFootprintsUseBothVehiclesAxes()
        {
            var car = new Vector3(.9f,.75f,2);
            var bus = new Vector3(1.25f,1.6f,5.25f);
            var d = (Vector3.forward+Vector3.right).normalized;
            var diff = Vector3.right*4+Vector3.forward*3;
            Assert.IsTrue(Traffic.Touch(diff,Vector3.forward,car,d,bus,0));
            Assert.IsTrue(Traffic.Touch(-diff,d,bus,Vector3.forward,car,0));
            Assert.IsFalse(Traffic.Touch(Vector3.right*4.85f,Vector3.forward,car,d,bus,0));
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

        [TestCase(false,1.15f)]
        [TestCase(true,3.6f)]
        public void ReverseIsLimitedAndSteersBackwards(bool auto,float limit)
        {
            var h = new Handling { speed=8 };
            h.Step(0,0,0,0,auto,0,.02f,true);
            Assert.IsFalse(h.controls.reverse);
            h.speed = 0;
            for (int i=0;i<150;i++) h.Step(0,1,0,0,auto,0,.02f,true);
            Assert.AreEqual(-limit,h.speed,.001f);
            Assert.Greater(h.yaw,180);
            Assert.AreEqual(auto ? 0 : 1,h.controls.foot);
            for (int i=0;i<100;i++) h.Step(0,0,0,0,auto,0,.02f);
            Assert.AreEqual(0,h.speed);
            Assert.AreEqual(0,h.steer);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WetBrakingStopsWithoutReversing(bool auto)
        {
            var h = new Handling { speed=14 };
            float distance = 0;
            for (int i=0;i<200;i++)
            {
                h.Step(0,0,1,1,auto,1,.02f);
                distance += h.speed*.02f;
            }
            Assert.That(distance,Is.InRange(13f,20f));
            Assert.AreEqual(0,h.speed);
        }

        [Test]
        public void StopLineOnlyCountsInboundHalf()
        {
            var head = new SignalHead { facing=Vector3.back };
            var e = new RoadEdge { width=10 };
            var a = new Vector3(3,0,-1);
            Assert.IsTrue(Ride.Crossed(a,a+Vector3.forward*2,head,e));
            Assert.IsFalse(Ride.Crossed(a+Vector3.forward*2,a,head,e));
            a.x = 7;
            Assert.IsFalse(Ride.Crossed(a,a+Vector3.forward*2,head,e));
        }

        [Test]
        public void NamesNeedMatchingContinuations()
        {
            var w = new WorldData { nodes=new[] { new RoadNode(),new RoadNode() },
                edges=new[] { new RoadEdge { a=0,b=1,line=new[] { Vector3.zero,Vector3.forward } },
                    new RoadEdge { a=2,b=0,name="A",line=new[] { Vector3.back,Vector3.zero } },
                    new RoadEdge { a=1,b=3,name="B",line=new[] { Vector3.forward,Vector3.forward*2 } } } };
            w.nodes[0].edges.AddRange(new[] { 0,1 });
            w.nodes[1].edges.AddRange(new[] { 0,2 });
            Assert.AreEqual("",Streets.Street(w,w.edges[0]));
            w.edges[2].name = "A";
            Assert.AreEqual("A",Streets.Street(w,w.edges[0]));
            Assert.AreEqual("Colony Main Road",Areas.Road("colony main rd"));
            Assert.AreEqual("Towards Alwal",Areas.Road("towards alwal"));
            Assert.AreEqual("NH 44",Areas.Road("NH 44"));
            Assert.AreEqual("Dairy Farm Road",Areas.Road("DAIRY FARM ROAD"));
            Assert.AreEqual("",Areas.Road(null));
        }

        [Test]
        public void SignalTransitionsAndWrap()
        {
            Assert.AreEqual(HR.Core.Light.Amber,Signals.Phase(15));
            Assert.AreEqual(HR.Core.Light.Red,Signals.Phase(18));
            Assert.AreEqual(HR.Core.Light.Green,Signals.Phase(40));
        }

        [Test]
        public void FollowingCannotConsumeLastQuarterMetre()
        {
            Assert.AreEqual(0,Traffic.Follow(15,20,.25f,0,.02f));
            Assert.Greater(Traffic.Follow(0,20,30,5,.02f),0);
        }

        [Test]
        public void DirectRouteUsesOnlyRemainingSegment()
        {
            var e = new RoadEdge { a=0,b=1,lanes=1,width=4,length=50,
                line=new[] { Vector3.zero,Vector3.forward*50 },dist=new[] { 0f,50f } };
            var nav = new Navigation(new WorldData { nodes=new[] { new RoadNode(),new RoadNode() } });
            Assert.IsTrue(nav.Guide(new Lane { edge=e,forward=true,s=12 },new Lane { edge=e,forward=true,s=36 }));
            Assert.AreEqual(24,nav.distance);
            Assert.AreEqual("Arrive",nav.instruction);
        }

        [Test]
        public void MedianOpeningDoesNotTriggerSignal()
        {
            var n = new RoadNode();
            n.edges.AddRange(new[] { 0,1,2 });
            var w = new WorldData { nodes=new[] { n },edges=new[] {
                new RoadEdge { speed=60,length=100,line=new[] { Vector3.zero,Vector3.forward } },
                new RoadEdge { speed=60,length=100,line=new[] { Vector3.zero,Vector3.back } },
                new RoadEdge { speed=60,length=12,line=new[] { Vector3.zero,Vector3.right } } } };
            Assert.IsFalse(Signals.Junction(w,0));
            w.edges[2].length = 80;
            Assert.IsTrue(Signals.Junction(w,0));
        }
    }
}
