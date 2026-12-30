using System.Collections.Generic;
using HR.Core;
using NUnit.Framework;
using UnityEngine;

namespace HR.Game.Tests
{
    /// What the screens show and keep: keys, settings, area names, search, directions.
    public class InterfaceTests
    {
        static WorldData world;
        static Areas areas;
        static WorldData World => world ??= WorldData.Load(Application.streamingAssetsPath+"/World");
        static Areas Known => areas ??= new Areas(World,System.IO.File.ReadAllText(Application.streamingAssetsPath+"/World/areas.txt"));

        int sync;
        [SetUp]
        public void Keep() => sync = QualitySettings.vSyncCount;
        [TearDown]
        public void Clean() { Keys.Restore(); Settings.Restore(Settings.Display); Settings.Restore(Settings.Sound); QualitySettings.vSyncCount = sync; }

        [Test]
        public void QualityIsOnlyChosenOnceSomebodySetIt()
        {
            bool had = PlayerPrefs.HasKey("set.Quality");
            int was = PlayerPrefs.GetInt("set.Quality",2);
            PlayerPrefs.DeleteKey("set.Quality");
            Settings.Load();
            Assert.IsFalse(Settings.Chosen(Setting.Quality));
            Assert.AreEqual(2,Settings.Get(Setting.Quality));
            Settings.Set(Setting.Quality,0);
            Assert.IsTrue(Settings.Chosen(Setting.Quality));
            if (had) PlayerPrefs.SetInt("set.Quality",was); else PlayerPrefs.DeleteKey("set.Quality");
            Settings.Load();
        }

        [Test]
        public void EveryActionStartsWithItsOwnKey()
        {
            Keys.Restore();
            var seen = new HashSet<KeyCode>();
            foreach (Act act in System.Enum.GetValues(typeof(Act)))
            {
                Assert.AreNotEqual(KeyCode.None,Keys.Get(act),act.ToString());
                for (int s=0; s<Keys.Slots; s++) if (Keys.Get(act,s)!=KeyCode.None) Assert.IsTrue(seen.Add(Keys.Get(act,s)),Keys.Get(act,s)+" used twice");
            }
        }

        [Test]
        public void AChangedKeyIsTakenFromTheOldActionAndSurvivesANewSession()
        {
            Assert.IsTrue(Keys.Used(KeyCode.H,Act.Map,0,out var owner));
            Assert.AreEqual(Act.Horn,owner);
            Assert.IsTrue(Keys.Set(Act.Map,0,KeyCode.H));
            Assert.AreEqual(KeyCode.None,Keys.Get(Act.Horn));
            Keys.Load(); // as on the next start
            Assert.AreEqual(KeyCode.H,Keys.Get(Act.Map));
            Assert.AreEqual(KeyCode.None,Keys.Get(Act.Horn));
            Keys.Restore();
            Keys.Load();
            Assert.AreEqual(KeyCode.M,Keys.Get(Act.Map));
            Assert.AreEqual(KeyCode.H,Keys.Get(Act.Horn));
        }

        [Test]
        public void EscAlwaysPauses()
        {
            Assert.IsFalse(Keys.Set(Act.Pause,0,KeyCode.P));
            Assert.IsFalse(Keys.Set(Act.Horn,0,KeyCode.Escape));
            Assert.IsFalse(Keys.Allowed(KeyCode.Mouse0));
            Assert.AreEqual(KeyCode.Escape,Keys.Get(Act.Pause));
        }

        [Test]
        public void EverySettingIsKeptAndStaysInItsRange()
        {
            foreach (var set in new[] { Settings.Display,Settings.Sound })
                foreach (var e in set)
                {
                    if (e.id==Setting.Window) continue; // would resize the editor
                    int other = e.normal==0 ? e.Top : 0;
                    Settings.Set(e.id,other);
                    Settings.Load();
                    Assert.AreEqual(other,Settings.Get(e.id),e.label);
                    Settings.Set(e.id,999);
                    Assert.AreEqual(e.Top,Settings.Get(e.id),e.label);
                    Settings.Set(e.id,e.normal);
                }
        }

        [Test]
        public void WeatherDensityAndLensSurviveReload()
        {
            Settings.Load();
            var saved = System.Array.ConvertAll(Settings.Air,e => Settings.Get(e.id));
            var before = Hub.ApplyAir;
            int applied = 0;
            try
            {
                Hub.ApplyAir = () => applied++;
                Settings.Set(Setting.Hour,(int)Hour.Night);
                Settings.Set(Setting.Monsoon,1);
                Settings.Set(Setting.Crowd,2);
                Settings.Set(Setting.PhotoFov,120);
                Settings.Load();
                Assert.AreEqual(Hour.Night,Hub.Hour);
                Assert.IsTrue(Hub.Monsoon);
                Assert.AreEqual(2,Hub.Crowd);
                Assert.AreEqual(100,Photo.Fov);
                Settings.Set(Setting.PhotoFov,0);
                Assert.AreEqual(12,Photo.Fov);
                Assert.GreaterOrEqual(applied,2);
            }
            finally
            {
                Hub.ApplyAir = before;
                for (int i=0; i<saved.Length; i++) Settings.Set(Settings.Air[i].id,saved[i]);
            }
        }

        [TestCase(0,0,"Suchitra")]
        [TestCase(1480,4450,"Kompally")]
        [TestCase(3425,302,"Alwal")]
        [TestCase(-390,-3800,"Bowenpally")]
        [TestCase(426,1700,"Pet Basheerabad")]
        [TestCase(-1877,577,"Quthbullapur")]
        [TestCase(30000,0,"")]
        public void PlacesCarryTheNamePeopleUse(float x,float z,string name) => Assert.AreEqual(name,Known.Name(new Vector3(x,0,z)));

        [Test]
        public void TheHighwayAtSuchitraLeadsToKompallyAndBowenpally()
        {
            var led = new HashSet<string>();
            foreach (var e in World.edges)
            {
                if (!e.Major || Vector3.Distance(e.line[0],Vector3.zero)>500) continue;
                led.Add(Known.Towards(new Lane { edge=e, forward=true }));
                if (!e.oneway) led.Add(Known.Towards(new Lane { edge=e, forward=false }));
            }
            CollectionAssert.Contains(led,"Kompally");
            CollectionAssert.Contains(led,"Bowenpally");
            CollectionAssert.DoesNotContain(led,"Suchitra");
        }

        [Test]
        public void DirectionsPreferKnownPlacesToRoadNames()
        {
            Assert.AreEqual("Turn right at Suchitra Junction",Directions.Say(new Step { turn=Turn.Right, street="Medchal Road", near="Suchitra Junction", toward="Alwal" },""));
            Assert.AreEqual("Towards Alwal, Medchal Road",Directions.Detail(new Step { turn=Turn.Right, street="Medchal Road", near="Suchitra Junction", toward="Alwal" }));
            Assert.AreEqual("Turn left towards Kompally",Directions.Say(new Step { turn=Turn.Left, street="A Road", toward="Kompally" },""));
            Assert.AreEqual("Turn left onto A Road",Directions.Say(new Step { turn=Turn.Left, street="A Road" },""));
            Assert.AreEqual("Arrive at Alwal",Directions.Say(new Step { turn=Turn.Arrive },"Alwal"));
        }

        [Test]
        public void APlaceIsReachedFromTheRoadBesideItButNotFromAcrossTheDivider()
        {
            var target = new Lane { edge=new RoadEdge { a=0, b=1, length=100, width=7, lanes=2, oneway=true, line=new[] { Vector3.zero,new Vector3(0,0,100) }, dist=new[] { 0f,100f } }, forward=true, s=50 };
            var place = new Vector3(0,0,50);
            Assert.IsTrue(Ride.Arrived(new Vector3(2,0,45),Vector3.back,place,target));
            Assert.IsTrue(Ride.Arrived(new Vector3(18,0,50),Vector3.forward,place,target));
            Assert.IsFalse(Ride.Arrived(new Vector3(18,0,50),Vector3.back,place,target));
            Assert.IsFalse(Ride.Arrived(new Vector3(50,0,50),Vector3.forward,place,target));
        }

        [Test]
        public void TimesAndDistancesReadAsOnASign()
        {
            Assert.AreEqual("6:00 pm",Directions.Clock(Directions.Evening));
            Assert.AreEqual("12:05 am",Directions.Clock(24*3600+300));
            Assert.AreEqual("340 m",Directions.Distance(338));
            Assert.AreEqual("4.5 km",Directions.Distance(4480));
            Assert.AreEqual("1 h 5 min",Directions.Minutes(3900));
        }

        [Test]
        public void EveryKnownPlaceHasItsKindAndStandsClearOfTheRoad()
        {
            var kinds = new HashSet<string> { "police","school","college","hospital","shop","food","cinema","hall","market","sport","office","depot","church","temple","mosque","prayer","station","lake","park","base","place" };
            Assert.Greater(World.sites.Length,150);
            int cell = 0, built = 0;
            float Gap(float x,float z)
            {
                float best = 99;
                var p = new Vector2(x,z);
                foreach (var e in World.edges)
                {
                    if (Mathf.Abs(e.line[0].x-x)+Mathf.Abs(e.line[0].z-z)>e.length+150) continue;
                    for (int k=1; k<e.line.Length; k++)
                    {
                        var a = new Vector2(e.line[k-1].x,e.line[k-1].z);
                        var d = new Vector2(e.line[k].x,e.line[k].z)-a;
                        best = Mathf.Min(best,Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.01f,d.sqrMagnitude)))-e.width*.5f);
                    }
                }
                return best;
            }
            foreach (var s in World.sites)
            {
                Assert.IsTrue(kinds.Contains(s.kind),s.name+" "+s.kind);
                Assert.AreEqual(cell++,s.cell,s.name);
                Assert.That(s.weight,Is.InRange(0,2),s.name);
                foreach (var other in World.sites) if (other!=s && other.name==s.name) Assert.Greater(Vector2.Distance(new Vector2(s.x,s.z),new Vector2(other.x,other.z)),900,s.name+" twice");
                if (!string.IsNullOrEmpty(s.host)) built++;
                for (int i=0; i<s.pts.Length; i+=2) Assert.Greater(Gap(s.pts[i],s.pts[i+1]),1,s.name+" on the road");
                if (!s.gate) continue;
                var side = new Vector2(-s.gdz,s.gdx);
                for (float t=-.5f; t<=.5f; t+=.25f) Assert.Greater(Gap(s.gx+side.x*(s.gw+2)*t,s.gz+side.y*(s.gw+2)*t),.7f,"gate of "+s.name);
                if (s.platform) Assert.Greater(s.pw,16,s.name);
            }
            Assert.Greater(built,110);
        }

        [Test]
        public void SpellingOnBoardsVariesSoSearchIgnoresCaseAndMarks()
        {
            Assert.AreEqual("st anns school",Places.Plain("  St. Ann's  School "));
            Assert.AreEqual(Places.Plain("McDonalds"),Places.Plain("McDonald’s"));
            Assert.AreEqual("",Places.Plain("--"));
        }
    }
}
