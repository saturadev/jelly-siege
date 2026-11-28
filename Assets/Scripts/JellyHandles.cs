#if UNITY_EDITOR && SATURA_SPACE
using System.Collections;
using SaturaSpace;
using UnityEngine;

namespace Jelly
{
    public static class JellyHandles
    {
        static Game G => Game.I;

        [SaturaHandle("Starts the game from the title screen")]
        public static string StartGame() { G.StartGame(); return State(); }

        [SaturaHandle("Jumps to a level (0-based), builds it and starts it")]
        public static string GoLevel(int level) { G.GoLevel(level); return State(); }

        [SaturaHandle("Turns the player-side autopilot on or off")]
        public static string Bot(bool on) { G.bot = on; return State(); }

        [SaturaHandle("Sets how often the player bot thinks (seconds)")]
        public static string BotDelay(float s) { G.botDelay = s; return State(); }

        [SaturaHandle("Sends all blobs from hive a to hive b (ids)")]
        public static string Send(int a, int b) { bool ok = G.SendIds(a, b); return (ok ? "sent " : "refused ") + State(); }

        [SaturaHandle("Turns the rival AI on or off")]
        public static string Rivals(bool on) { G.rivalsOn = on; return State(); }

        [SaturaHandle("Sets Time.timeScale")]
        public static string Speed(float s) { Time.timeScale = s; return State(); }

        [SaturaHandle("Waits game seconds or until the state matches (Title, Intro, Play, Result or any)")]
        public static IEnumerator Wait(float seconds, string until)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                if (until != "any" && G.state.ToString() == until) break;
                yield return null;
            }
            yield return State();
        }

        [SaturaHandle("Starts filming the game camera with UI to numbered JPGs in dir at fps, size w x h")]
        public static string RecStart(string dir, int fps, int w, int h) { FrameRecorder.Begin(dir, fps, w, h); return "recording " + dir; }

        [SaturaHandle("Stops filming, returns the frame count")]
        public static int RecStop() => FrameRecorder.End();

        [SaturaHandle("Saves one frame of the game camera with UI as a JPG")]
        public static string Snap(string path)
        {
            var cam = G.cam; var canvas = G.GetComponentInChildren<Canvas>();
            var rt = new RenderTexture(540, 960, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            float oldAspect = cam.aspect;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 0.6f;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = rt;
            var tex = new Texture2D(540, 960, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 540, 960), 0, 0); tex.Apply(); RenderTexture.active = null;
            System.IO.File.WriteAllBytes(path, tex.EncodeToJPG(90));
            rt.Release();
            return path;
        }

        [SaturaHandle("Simulates a real mouse swipe from hive a over optional hive via (-1 none) to hive b, through the Input System")]
        public static IEnumerator Drag(int a, int via, int b)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
            Vector2 S(int id) => G.cam.WorldToScreenPoint(G.hives[id].pos + Vector3.up * 0.4f);
            void Put(Vector2 p, bool down) { UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = p, buttons = (ushort)(down ? 1 : 0) }); }
            var pa = S(a); Put(pa, false); yield return null; Put(pa, true); yield return null; yield return null;
            var pts = via >= 0 ? new[] { S(via), S(b) } : new[] { S(b) };
            var cur = pa;
            foreach (var p in pts)
            {
                for (int i = 1; i <= 12; i++) { Put(Vector2.Lerp(cur, p, i / 12f), true); yield return null; }
                cur = p;
            }
            yield return null;
            Put(cur, false); yield return null; yield return null;
            yield return State();
        }

        [SaturaHandle("Game state summary")]
        public static string State()
        {
            var g = G;
            string hs = "";
            foreach (var h in g.hives) hs += h.id + ":" + (h.owner < 0 ? "N" : h.owner.ToString()) + h.n + " ";
            return $"state={g.state} level={g.level} t={g.playT:0.0} blobs={g.BlobCount} streams={g.streams.Count} you={g.TeamTotal(0)} riv={g.TeamTotal(1) + g.TeamTotal(2) + g.TeamTotal(3)} hives0={g.HiveCount(0)} caps={g.captures} lost={g.lost} clashes={g.clashes} sends={g.sends} last='{g.lastEvent}' fps={1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):0} | {hs}";
        }
    }
}
#endif
