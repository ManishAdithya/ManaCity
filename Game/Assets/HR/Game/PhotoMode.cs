using System;
using System.Collections;
using System.IO;
using HR.Core;
using UnityEngine;

namespace HR.Game
{
    // Open after Rider.Update has interpolated this frame's pose. A camera
    // from the previous frame can be behind the rider at road speed.
    [DefaultExecutionOrder(20)]
    public sealed class PhotoMode : MonoBehaviour, IGameSystem
    {
        public int Order => 175;
        const float Reach = 60, Radius = .16f;
        const int Solid = 1<<Layers.Static;
        Camera view;
        Vector3 origin, position, savedPosition;
        Quaternion savedRotation;
        float yaw, pitch, lens, volume, elapsed, testAt;
        CursorLockMode cursor;
        bool visible, shooting, fading, test, automated;
        int size, opened;
        internal static int ClosedFrame = -1;

        public void Begin(WorldData w)
        {
            view = Hub.Camera;
            Photo.On = false;
            Photo.Open = Open;
            Photo.Close = Close;
            Photo.Shoot = Shoot;
            size = Streets.Arg("-superSize")=="2" || Streets.Arg("-supersize")=="2" ? 2 : 1;
            test = float.TryParse(Streets.Arg("-photo"),System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,out testAt);
        }

        void Open()
        {
            var ride = Ride.Main;
            if (Photo.On || ride.browsing || (ride.screen!=ScreenMode.Playing && ride.screen!=ScreenMode.Paused)) return;
            if (ride.screen==ScreenMode.Paused) ride.Show(ScreenMode.Playing);
            view.GetComponent<RiderView>().PreparePhoto();
            opened = Time.frameCount;
            Photo.On = true;
            Photo.Hidden = false;
            Time.timeScale = 0;
            cursor = Cursor.lockState;
            visible = Cursor.visible;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (!fading) volume = AudioListener.volume;
            fading = true;
            origin = Relief.Lift(Hub.Player.position);
            view.transform.GetPositionAndRotation(out savedPosition,out savedRotation);
            lens = view.fieldOfView;
            position = savedPosition;
            var angles = savedRotation.eulerAngles;
            yaw = angles.y;
            pitch = Mathf.DeltaAngle(0,angles.x);
            Photo.Roll = Mathf.DeltaAngle(0,angles.z);
            Photo.Fov = Mathf.Clamp(Photo.Fov,12,100);
            ShowRider();
            view.fieldOfView = Photo.Fov;
        }

        // In the seated eye box keep the same hands and unobstructed view.
        // As soon as the camera flies outside, show the entire seated figure.
        void ShowRider()
        {
            Rider.Main.model.Outside(RiderView.Cinematic || (position-savedPosition).sqrMagnitude>.16f);
        }

        void Close()
        {
            if (!Photo.On || shooting) return;
            ClosedFrame = Time.frameCount;
            Photo.On = Photo.Hidden = false;
            view.transform.SetPositionAndRotation(savedPosition,savedRotation);
            view.fieldOfView = lens;
            Rider.Main.model.Outside(RiderView.Cinematic);
            Cursor.lockState = cursor;
            Cursor.visible = visible;
            Ride.Main.Show(ScreenMode.Playing);
        }

        static bool Held(KeyCode key) => Streets.Held(key);
        static float Axis(bool plus,bool minus) => (plus ? 1 : 0)-(minus ? 1 : 0);

        void Update()
        {
            float dt = Mathf.Min(.06f,Time.unscaledDeltaTime);
            if (fading)
            {
                float target = Photo.On ? volume*.12f : volume;
                AudioListener.volume = Mathf.MoveTowards(AudioListener.volume,target,dt*3);
                if (!Photo.On && AudioListener.volume==target) fading = false;
            }
            bool toggle = Streets.Down(KeyCode.P);
            if (!Photo.On)
            {
                if (Ride.Main.screen!=ScreenMode.Playing || Ride.Main.browsing || !Hub.WorldReady()) return;
                if (test && (elapsed+=Time.unscaledDeltaTime)>=testAt)
                {
                    test = false;
                    automated = true;
                    Open();
                    Shoot();
                }
                else if (toggle) Open();
                return;
            }
            if (opened==Time.frameCount || shooting) return;
            if (toggle || Streets.Down(KeyCode.Escape)) { Close(); return; }
            if (Streets.Down(KeyCode.H)) Photo.Hidden = !Photo.Hidden;
            Photo.Fov = Mathf.Clamp(Photo.Fov-Input.mouseScrollDelta.y*3,12,100);
            Photo.Roll = Mathf.DeltaAngle(0,Photo.Roll+Axis(Held(KeyCode.Z),Held(KeyCode.X))*dt*42);
            float sensitivity = .95f*Photo.Fov/55;
            yaw += Input.GetAxisRaw("Mouse X")*sensitivity;
            pitch = Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*sensitivity,-89.9f,89.9f);
            var q = Quaternion.Euler(pitch,yaw,Photo.Roll);
            float forward = Axis(Held(KeyCode.W),Held(KeyCode.S));
            float across = Axis(Held(KeyCode.D),Held(KeyCode.A));
            float up = Axis(Held(KeyCode.E) || Held(KeyCode.Space),Held(KeyCode.Q) || Held(KeyCode.LeftControl) || Held(KeyCode.RightControl));
            var move = q*new Vector3(across,0,forward)+Vector3.up*up;
            float speed = Held(KeyCode.LeftShift) || Held(KeyCode.RightShift) ? 16 : 4;
            if (move.sqrMagnitude>0) Fly(Vector3.ClampMagnitude(move,1)*(speed*dt));
            ShowRider();
            view.transform.SetPositionAndRotation(position,q);
            view.fieldOfView = Photo.Fov;
            if (Streets.Down(KeyCode.Return) || Streets.Down(KeyCode.KeypadEnter) || Streets.Down(KeyCode.Mouse0)) Shoot();
        }

        // Work in drawn metres, undoing the lift only for the collision queries.
        // The floor and railings of an elevated road are on a separate storey.
        static Vector3 Flat(Vector3 p,float level)
        {
            p.y += level-Relief.Lift(new Vector3(p.x,level,p.z)).y;
            return p;
        }

        static bool Blocked(Vector3 a,Vector3 b,float level)
        {
            var start = Flat(a,level);
            var end = Flat(b,level);
            var span = end-start;
            return Physics.CheckSphere(end,Radius,Solid,QueryTriggerInteraction.Ignore) ||
                span.sqrMagnitude>1e-8f && Physics.SphereCast(start,Radius,span,out _,span.magnitude,Solid,QueryTriggerInteraction.Ignore);
        }

        public static Vector3 Constrain(Vector3 anchor,Vector3 from,Vector3 wanted)
        {
            Vector3 next = anchor+Vector3.ClampMagnitude(wanted-anchor,Reach);
            float ground = Relief.Lift(new Vector3(next.x,0,next.z)).y;
            float minimum = ground+.25f;
            var deck = Relief.Deck(next.x,next.z,out float top,0);
            if (deck!=null)
            {
                if (from.y>=top-.25f) minimum = Mathf.Max(minimum,top+.25f);
                else if (next.y>top-1.1f) return from;
            }
            next.y = Mathf.Max(next.y,minimum);
            if ((next-anchor).sqrMagnitude>Reach*Reach+.001f || Blocked(from,next,0) ||
                deck!=null && Blocked(from,next,Relief.Storey)) return from;
            return next;
        }

        void Fly(Vector3 move)
        {
            // Short swept steps also catch the edge of a cutting. If the
            // diagonal is blocked, slide along the wall instead of sticking.
            int steps = Mathf.CeilToInt(move.magnitude/.3f);
            move /= steps;
            for (int i=0; i<steps; i++)
            {
                var next = Constrain(origin,position,position+move);
                if (next==position)
                {
                    next = Constrain(origin,next,next+Vector3.up*move.y);
                    next = Constrain(origin,next,next+Vector3.right*move.x);
                    next = Constrain(origin,next,next+Vector3.forward*move.z);
                }
                position = next;
            }
        }

        void Shoot()
        {
            if (Photo.On && !shooting) StartCoroutine(Capture());
        }

        IEnumerator Capture()
        {
            shooting = true;
            bool hidden = Photo.Hidden;
            Photo.Hidden = true;
            // Canvas overlays render after the camera. Suppress even a pause
            // backdrop or a notification that was mid-fade when P was pressed.
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            for (int i=0; i<canvases.Length; i++)
            {
                if (!canvases[i].enabled) canvases[i] = null;
                else canvases[i].enabled = false;
            }
            Texture2D image = null;
            string path = null;
            try
            {
                yield return new WaitForEndOfFrame();
                image = ScreenCapture.CaptureScreenshotAsTexture(size);
                var png = image.EncodeToPNG();
                string file = $"Chowrastha-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png";
                var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (!string.IsNullOrEmpty(pictures)) path = Save(Path.Combine(pictures,Hub.Title),file,png);
                path ??= Save(Application.persistentDataPath,file,png);
                if (path!=null) Debug.Log($"HR PHOTO {image.width}x{image.height} {path}");
            }
            finally
            {
                if (image) Destroy(image);
                foreach (var c in canvases) if (c) c.enabled = true;
                Photo.Hidden = hidden;
                shooting = false;
            }
            if (path!=null) Photo.Saved(path);
            else Debug.LogError("Could not save the picture to Pictures or the game folder.");
            if (automated)
            {
                automated = false;
                Close();
            }
        }

        static string Save(string folder,string file,byte[] png)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder,file);
                File.WriteAllBytes(path,png);
                return path;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException)
            {
                Debug.LogWarning($"Photo folder unavailable: {e.Message}");
                return null;
            }
        }

        void OnDestroy()
        {
            if (Photo.On) { Cursor.lockState = cursor; Cursor.visible = visible; Time.timeScale = 1; }
            if (fading) AudioListener.volume = volume;
            Photo.On = false;
            Photo.Open = Photo.Close = Photo.Shoot = () => { };
        }
    }
}
