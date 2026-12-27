using System;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    public sealed class RideAudio : MonoBehaviour, IGameSystem
    {
        public int Order => 200;
        volatile float speed, gas, horn, knock, crowd, distant, running, auto;
        float samplePeriod;
        double engine, tone, remote;
        float rumble, breeze, master, pitch, hornLevel, remoteLevel;
        uint noise = 331;

        public void Begin(WorldData world)
        {
            samplePeriod = 1f/AudioSettings.outputSampleRate;
            var source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0;
            source.loop = true;
            source.Play();
        }

        void Update()
        {
            var rider = Rider.Main;
            speed = Mathf.Abs(rider.state.speed);
            gas = rider.throttle;
            auto = rider.auto ? 1 : 0;
            running = Time.timeScale>0 ? 1 : 0;
            horn = rider.horn ? 1 : 0;
            knock = rider.impact;
            crowd = Mathf.Min(1,Traffic.Main.density);
            distant = Traffic.Main.horn>0 || (crowd>.1f && Mathf.Repeat(Time.time,13.7f)<.25f) ? 1 : 0;
        }

        // Only primitive state crosses into the audio thread.
        void OnAudioFilterRead(float[] data,int channels)
        {
            const double tau = Math.PI*2;
            float v = speed, wind = v/25;
            float gear = 1+(int)(v/5.8f)*.54f;
            float target = (14+v*6.5f/gear+gas*9)*(1-auto*.29f);
            for (int i=0; i<data.Length; i+=channels)
            {
                noise ^= noise<<13;
                noise ^= noise>>17;
                noise ^= noise<<5;
                float white = noise/2147483648f-1;
                rumble += (white-rumble)*.018f;
                breeze += (white-breeze)*.14f;
                pitch += (target-pitch)*samplePeriod*13;
                master += (running-master)*samplePeriod*60;
                hornLevel += (horn-hornLevel)*samplePeriod*150;
                remoteLevel += (distant-remoteLevel)*samplePeriod*50;
                engine += tau*pitch*samplePeriod;
                tone += tau*425*samplePeriod;
                remote += tau*349*samplePeriod;
                double motor = Math.Sin(engine)+.64*Math.Sin(2*engine)+.28*Math.Sin(4*engine+rumble);
                double mix = motor*(.047+.047*gas)+rumble*(.22*crowd+.12)+breeze*wind*wind*.24
                    +hornLevel*.12*(Math.Sin(tone)+Math.Sin(tone*1.19))
                    +remoteLevel*.035*(Math.Sin(remote)+Math.Sin(remote*1.13))
                    +knock*(.45*breeze+.2*white);
                float value = (float)(mix*master);
                for (int c=0; c<channels; c++) data[i+c] = value;
            }
        }
    }
}
