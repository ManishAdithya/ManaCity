using System;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public sealed class RideAudio : MonoBehaviour, IGameSystem
    {
        public int Order => 200;
        volatile float speed, gas, brake, turn, impact, kick;
        volatile bool horn, distant, running, auto;
        RideAudioSynth synth;
        StreetSound street;
        /// Loudness chosen in the settings, 0..1.
        public static volatile float EngineGain = 1, WindGain = 1, HornGain = 1;
        /// The gear the engine is in, 1 to 4: the one that is heard.
        public static int Gear => main && main.synth!=null ? main.synth.Gear : 1;
        static RideAudio main;

        public void Begin(WorldData world)
        {
            main = this;
            synth = new RideAudioSynth(AudioSettings.outputSampleRate);
            street = new StreetSound(AudioSettings.outputSampleRate);
            var source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = .25f;
            source.minDistance = 4;
            source.dopplerLevel = 0;
            source.loop = true;
            source.Play();
        }

        void LateUpdate()
        {
            transform.position = Rider.Main.Art.position;
            if (running) street.Listen(Rider.Main.transform,Time.deltaTime);
        }

        void Update()
        {
            var rider = Rider.Main;
            var s = rider.state;
            speed = s.speed;
            gas = rider.throttle;
            auto = rider.auto;
            running = Time.timeScale>0 && Ride.Main.screen==ScreenMode.Playing;
            horn = rider.horn;
            impact = rider.impact;
            kick = s.kick;
            distant = Traffic.Main.horn>0;
            // Handling limits steering by lateral acceleration and filters deceleration into dive.
            turn = Mathf.Abs(s.steer)*s.speed*s.speed*(rider.auto ? .29f/4 : .4f/7.4f);
            brake = s.controls.front+s.controls.rear>0 ? Mathf.Sign(s.speed)*s.dive/.32f : 0;
        }

        void OnAudioFilterRead(float[] data,int channels)
        {
            synth?.Render(data,channels,speed,gas,auto,running,horn,distant,turn,brake,impact,kick);
            street?.Mix(data,channels,running,auto,speed,WindGain,HornGain);
        }
    }

    // One firing every two crank revolutions. All persistent DSP state belongs to the audio thread.
    public sealed class RideAudioSynth
    {
        struct Resonance
        {
            double a,b,x,y;
            public Resonance(double dt,double hz,double decay)
            {
                double radius = Math.Exp(-dt/decay);
                a = radius*Math.Cos(Tau*hz*dt);
                b = radius*Math.Sin(Tau*hz*dt);
                x = y = 0;
            }

            public double Ring(double impulse)
            {
                x += impulse;
                double next = a*x-b*y;
                y = b*x+a*y;
                x = next;
                return y;
            }
        }

        const double Tau = 2*Math.PI;
        readonly double dt, fast, slow, dcRate, low, high;
        Resonance body, pipe, tick, panel, thud, latch;
        uint seed = 331;
        bool auto, moving;
        volatile int gear;
        public int Gear => gear+1;
        double phase, hz, variation, load, overrun, master, shift;
        double wind, scrub, pad, chirp, reverse, crash, previousImpact, previousKick;
        double bass, air, dc, bias, beep, remote, tone, farTone, whine, squeal;
        double delay, echo, slip, farHz = 371;
        bool honking;

        public RideAudioSynth(int sampleRate)
        {
            dt = 1.0/Math.Max(8000,sampleRate);
            fast = Rate(180);
            slow = Rate(22);
            dcRate = Rate(Tau*32);
            low = Rate(Tau*380);
            high = Rate(Tau*2400);
            Select(false);
        }

        double Rate(double rate) => 1-Math.Exp(-rate*dt);
        static double Unit(double x) => Math.Max(0,Math.Min(1,x));

        void Select(bool tuk)
        {
            auto = tuk;
            gear = 0;
            moving = false;
            phase = 1;
            hz = tuk ? 8.5 : 11.8;
            variation = load = overrun = shift = delay = echo = dc = slip = 0;
            wind = scrub = pad = chirp = reverse = crash = beep = remote = 0;
            body = new Resonance(dt,tuk ? 78 : 112,tuk ? .011 : .008);
            pipe = new Resonance(dt,tuk ? 163 : 263,.005);
            tick = new Resonance(dt,tuk ? 825 : 1340,.0016);
            panel = new Resonance(dt,417,.006);
            thud = new Resonance(dt,64,.047);
            latch = new Resonance(dt,670,.007);
        }

        public void Render(float[] data,int channels,double speed,double gas,bool tuk,bool running,
            bool horn,bool distant,double turn,double brake,double impact,double kick=0)
        {
            double v = Math.Abs(speed);
            double movingGain = Unit((v-.3)/3);
            double braking = movingGain*Unit((brake-1)/8);
            double corner = Unit((turn-.55)/.45)*Unit((v-4)/6);
            double breeze = Unit((v-12.5)/16);
            double hit = impact>previousImpact+.035 ? impact : 0;
            if (distant && !honking) farHz = 310+(seed%6)*27;
            honking = distant;
            previousImpact = impact;
            double bump = Math.Max(0,kick-previousKick);
            previousKick = kick;
            double target = 0;
            for (int i=0;i<data.Length;i+=channels)
            {
                if (i==0 || (auto!=tuk && master<.0001))
                {
                    if (auto!=tuk && master<.0001) Select(tuk);
                    double step = auto ? 4.4 : 6.4;
                    int before = gear;
                    while (gear<3 && v>(gear+1)*step) gear++;
                    while (gear>0 && v<gear*step-.85) gear--;
                    if (gear!=before) shift = 1;
                    double ratio = (auto ? 5.6 : 6.2)/(1+gear*.62);
                    target = Math.Min(auto ? 42 : 69,(auto ? 8.5 : 11.8)+v*ratio+gas*(auto ? 6 : 10));
                }

                master += ((running && auto==tuk ? 1 : 0)-master)*fast;
                if (!running && master<.0001)
                {
                    master = 0;
                    Array.Clear(data,i,data.Length-i);
                    return;
                }

                seed ^= seed<<13;
                seed ^= seed>>17;
                seed ^= seed<<5;
                double white = seed/2147483648.0-1;
                bass += low*(white-bass);
                air += high*(white-air);

                shift = Math.Max(0,shift-dt*6);
                load += (gas*(1-.8*shift)-load)*slow;
                overrun += (gas-overrun)*dt*3;
                hz += (target-hz)*dt*(target<hz ? 10 : auto ? 3.6 : 6.5);
                phase += dt*hz*(1+variation);
                double fire = 0, rattle = 0;
                if (phase>=1)
                {
                    phase -= 1;
                    variation = white*(auto ? .065 : .042)*Unit(16/hz);
                    fire = ((auto ? .135 : .10)+load*.145+.05*Math.Max(0,overrun-load))
                        *(1+.09*white)/Math.Sqrt(Math.Max(1,hz/21));
                    if (auto)
                    {
                        echo = fire*(.39+.09*white);
                        delay = .009+.001*white;
                    }
                }
                if (delay>0 && (delay-=dt)<=0) rattle = echo;
                double motor = body.Ring(fire+rattle)
                    +pipe.Ring(fire*(.29+.36*load)-rattle)
                    +tick.Ring(fire*(.08+.14*load)+rattle*.48);
                if (auto) motor += panel.Ring(.24*fire+rattle*.85);

                double click = 0;
                if (!moving && v>.45) { moving = true; click = .064; }
                if (v<.12) moving = false;
                crash = Math.Max(hit,crash*(1-17*dt));
                double fx = latch.Ring(click+.13*hit)+thud.Ring(.36*hit+.42*click+.063*bump)
                    +crash*(.18*air+.36*bass);
                hit = bump = 0;

                wind += (breeze*breeze-wind)*slow;
                scrub += (corner-scrub)*slow;
                pad += (braking-pad)*slow;
                double hard = Unit((brake-5)/4)*movingGain;
                slip += (hard-slip)*dt*5;
                chirp += (Math.Max(0,hard-slip)-chirp)*fast;
                reverse += ((auto && speed<0 ? Unit(v) : 0)-reverse)*slow;
                whine += dt*(295+v*92);
                squeal += dt*(910+17*v+31*bass);
                whine -= Math.Floor(whine);
                squeal -= Math.Floor(squeal);
                fx += .028*wind*bass+(.052*scrub+.045*pad)*(air-bass)
                    +(.007*pad+.024*chirp)*Math.Sin(Tau*squeal)
                    +.024*reverse*Math.Sin(Tau*whine);

                beep += ((horn ? 1 : 0)-beep)*fast;
                remote += ((distant ? 1 : 0)-remote)*slow;
                tone += dt*(auto ? 315 : 485);
                farTone += dt*farHz;
                if (tone>=20) tone -= 20;
                if (farTone>=10) farTone -= 10;
                fx *= RideAudio.WindGain;
                fx += RideAudio.HornGain*(beep*.094*(Math.Sin(Tau*tone)+.67*Math.Sin(Tau*1.15*tone)
                    +.23*Math.Sin(Tau*3*tone))
                    +remote*.018*(Math.Sin(Tau*farTone)+.5*Math.Sin(Tau*1.1*farTone)));

                double mix = motor*RideAudio.EngineGain+fx;
                dc += dcRate*(mix-dc);
                double x = (mix-dc)*master;
                double limited = x/Math.Sqrt(1+1.32*x*x);
                // Asymmetric exhaust pulses can develop a small bias after limiting.
                bias += (limited-bias)*dt*30;
                float value = (float)Math.Max(-.88,Math.Min(.88,limited-bias));
                for (int c=0;c<channels;c++) data[i+c] = value;
            }
        }
    }
}
