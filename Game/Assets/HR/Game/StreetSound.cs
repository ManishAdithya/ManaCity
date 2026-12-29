using System;
using System.Collections.Generic;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    // Original synthesis. No clips or looping beds. The main thread only locates
    // the listener and schedules calls. All oscillator and filter state is local
    // to the audio callback, which doesn't access the map or Unity objects.
    public sealed class StreetSound
    {
        public enum Sound { Bird, Crow, Cricket, Dog, Passing, Horn, Shutter, Train, Thunder }
        readonly HashSet<RoadEdge> roads = new();
        readonly System.Random random = new(5211);
        static readonly int Flash = Shader.PropertyToID("_HRFlash");
        float scan, street = 3, wildlife = 1, market = 5, train = 12, thunder = -1, flashLock;
        float busy, shops, rail, roadPan, railPan;
        public volatile float rain, wetness;
        readonly double dt, lowRate, midRate, airRate;
        double gain, water, spray, low, mid, air, road, shell, sprayPulse, shellPhase;
        uint noise = 762451;

        struct Voice
        {
            public volatile bool pending;
            public float amount, pan, pitch;
            public double t, phase, end;
        }
        readonly Voice[] voices = new Voice[9];

        public StreetSound(int rate)
        {
            dt = 1.0/Math.Max(8000,rate);
            lowRate = 1-Math.Exp(-dt*460);
            midRate = 1-Math.Exp(-dt*2350);
            airRate = 1-Math.Exp(-dt*11500);
        }

        float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
        public void Call(Sound sound,float level,float side)
        {
            ref var voice = ref voices[(int)sound];
            voice.amount = level;
            voice.pan = Mathf.Clamp(side,-.85f,.85f);
            voice.pitch = Range(.91f,1.09f);
            voice.pending = true;
        }

        void Locate(Transform ear)
        {
            var map = Streets.Map;
            var at = ear.position;
            at.y = 0;
            Vector3 right = ear.right;
            static void Nearest(Vector3 at,Vector3 a,Vector3 b,Vector3 right,ref float best,ref float side)
            {
                var v = b-a;
                var d = a-at+v*Mathf.Clamp01(Vector3.Dot(at-a,v)/Mathf.Max(.01f,v.sqrMagnitude));
                if (d.sqrMagnitude>=best) return;
                best = d.sqrMagnitude;
                side = Vector3.Dot(d,right)/Mathf.Sqrt(1+best);
            }
            float distance = 110*110;
            map.Nearby(at,110,roads);
            foreach (var e in roads)
                if (e.Major) for (int i=1; i<e.line.Length; i++)
                    Nearest(at,e.line[i-1],e.line[i],right,ref distance,ref roadPan);
            busy = Mathf.InverseLerp(110,8,Mathf.Sqrt(distance));
            shops = 0;
            foreach (var s in map.world.places)
                if ((at-new Vector3(s.x,0,s.z)).sqrMagnitude<45*45 && ++shops>=4) break;
            distance = 180*180;
            foreach (var track in map.world.rails)
            {
                var v = track.pts;
                for (int i=2; i<v.Length; i+=2)
                    Nearest(at,new Vector3(v[i-2],0,v[i-1]),new Vector3(v[i],0,v[i+1]),right,ref distance,ref railPan);
            }
            rail = Mathf.InverseLerp(180,25,Mathf.Sqrt(distance));
        }

        public void Listen(Transform ear,float elapsed)
        {
            rain = Hub.Rain;
            wetness = Mathf.InverseLerp(.15f,1,Hub.Wetness);
            if ((scan-=elapsed)<=0) { scan = .8f; Locate(ear); }
            bool night = Hub.Hour==Hour.Night;
            if ((wildlife-=elapsed)<=0)
            {
                wildlife = Range(6,17);
                var kind = night ? (random.Next(9)==0 ? Sound.Dog : Sound.Cricket) :
                    Hub.Hour==Hour.Morning && random.Next(4)>0 ? Sound.Bird : Sound.Crow;
                float level = (1-busy*(night ? 1 : .7f))*(1-.92f*rain);
                if (level>.08f) Call(kind,level,Range(-.8f,.8f));
            }
            if ((street-=elapsed)<=0)
            {
                street = Range(4,12);
                if (busy>.1f) Call(random.Next(3)==0 ? Sound.Horn : Sound.Passing,
                    busy*(night ? .58f : 1),roadPan);
            }
            if ((market-=elapsed)<=0)
            {
                market = Range(9,26);
                if (!night && busy>.25f && shops>0) Call(Sound.Shutter,shops*.25f,Range(-.7f,.7f));
            }
            if ((train-=elapsed)<=0 && rail>.05f)
            {
                Call(Sound.Train,rail,railPan);
                train = Range(85,170);
            }
            // A single flash can have several bright peaks in less than a second.
            flashLock -= elapsed;
            if (rain>0 && flashLock<=0 && Shader.GetGlobalFloat(Flash)>.06f)
            {
                flashLock = 8;
                thunder = Range(1.5f,5);
            }
            if (thunder>=0 && (thunder-=elapsed)<0) Call(Sound.Thunder,rain,Range(-.45f,.45f));
        }

        static double Unit(double x) => Math.Min(1,Math.Max(0,x));
        static double Wave(double cycles) => Math.Sin(cycles*2*Math.PI);
        static double Pulse(double t,double duration,double rise) => Unit(t/rise)*Unit((duration-t)/rise);

        double Sample(ref Voice v,Sound kind,double white)
        {
            double t = v.t, u;
            v.t += dt;
            switch (kind)
            {
                case Sound.Bird:
                    u = t%.37;
                    v.phase += dt*v.pitch*(2050+1120*Wave(u*3.8)+360*t);
                    return .009*Wave(v.phase)*Pulse(u,.21,.055);
                case Sound.Crow:
                case Sound.Dog:
                    u = t%.62;
                    v.phase += dt*v.pitch*((kind==Sound.Crow ? 610 : 320)-380*u+36*white);
                    return .009*Pulse(u,kind==Sound.Crow ? .36 : .21,.065)*
                        (Wave(v.phase)+.46*Wave(2*v.phase)+.5*air);
                case Sound.Cricket:
                    u = t%.81;
                    return .005*Pulse(u,.36,.075)*Pulse(u%.062,.04,.01)*Wave(3850*v.pitch*t);
                case Sound.Passing:
                    v.phase += dt*v.pitch*(156-11*t);
                    return (.088*low+.023*mid+.004*Wave(v.phase))*Pulse(t,v.end,v.end*.46);
                case Sound.Horn:
                    return .009*(Wave(394*v.pitch*t)+.55*Wave(488*v.pitch*t))*Pulse(t%.39,.21,.04);
                case Sound.Shutter:
                    u = t%.213;
                    return .013*Pulse(u,.15,.015)*Math.Exp(-17*u)*(2*mid+Wave(t*v.pitch*943)+.45*Wave(t*1667));
                case Sound.Train:
                    u = t%.72;
                    double wheels = Pulse(u,.12,.025)+Pulse(u-.2,.12,.025);
                    return Pulse(t,v.end,2.5)*(.095*low+.045*mid*wheels+
                        .008*Pulse(t-1.6,1.4,.3)*(Wave(t*294)+.6*Wave(t*368)));
                default:
                    return .24*low*Pulse(t,v.end,.22)*Math.Exp(-t*.62)*(.74+.26*Wave(t*1.6));
            }
        }

        public void Mix(float[] data,int channels,bool running,bool auto,double speed,double windGain,double hornGain)
        {
            bool active = false;
            for (int k=0; k<voices.Length; k++)
            {
                ref var v = ref voices[k];
                if (v.pending)
                {
                    v.pending = false;
                    v.t = v.phase = 0;
                    v.end = (Sound)k switch { Sound.Bird => 1.11, Sound.Cricket => 3.24, Sound.Horn => .78,
                        Sound.Shutter => 1.065, Sound.Train => 8, Sound.Thunder => 5, Sound.Passing => 4.8, _ => 1.24 };
                }
                active |= v.t<v.end;
            }
            double drops = rain, tyres = wetness*Unit((Math.Abs(speed)-1)/13);
            if (!active && drops+tyres+water+spray<.0001) return;
            for (int i=0; i<data.Length; i+=channels)
            {
                gain += ((running ? 1 : 0)-gain)*dt*16;
                water += (drops-water)*dt*1.4;
                spray += (tyres-spray)*dt*2.3;
                noise ^= noise<<13; noise ^= noise>>17; noise ^= noise<<5;
                double white = noise/2147483648.0-1;
                low += lowRate*(white-low);
                mid += midRate*(white-mid);
                air += airRate*(white-air);
                // Discrete drops, separated patches of spray. Dry road and steady
                // low speed produce no noise, even with the wind slider at maximum.
                road *= 1-dt*100;
                shell *= 1-dt*185;
                sprayPulse *= 1-dt*16;
                if (white>1-dt*144) road = .25+.75*Math.Abs(air);
                if (white< -1+dt*28) { shell = .45+Math.Abs(mid); shellPhase = 0; }
                if (white>1-dt*12) sprayPulse = .85;
                shellPhase += dt*(auto ? 430 : 835);
                double sound = water*(.055*road*(air-mid)+.019*shell*Wave(shellPhase))+.042*spray*sprayPulse*(mid-low);
                double left = sound*windGain, right = left;
                if (active) for (int k=0; k<voices.Length; k++)
                {
                    ref var v = ref voices[k];
                    if (v.t>=v.end) continue;
                    double value = Sample(ref v,(Sound)k,white)*v.amount*(k==(int)Sound.Horn ? hornGain : windGain);
                    left += value*(1-v.pan*.6);
                    right += value*(1+v.pan*.6);
                }
                for (int c=0; c<channels; c++) data[i+c] += (float)(gain*(c%2==0 ? left : right));
            }
        }
    }
}
