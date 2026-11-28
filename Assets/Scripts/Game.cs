using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Jelly
{
    public enum GameState { Title, Intro, Play, Result }

    public class Hive
    {
        public int id, owner, n;
        public bool big;
        public Vector3 pos;
        public float islandR, domeR, growAcc;
        public Transform root, dome, labelT, ring, crown;
        public MeshRenderer domeRenderer, ringRenderer;
        public TextMeshPro label;
        public float squish, squishV, punch, flipT = -9f, lastHit = -9f, yaw;
        public int shown = -999;
        public int Cap => big ? 60 : 35;
        public float GrowEvery => big ? 0.6f : 0.95f;
    }

    public class Blob
    {
        public int team;
        public Hive from, to;
        public Vector3 basePos, lateral, dir;
        public float total, phase, y;
    }

    public class Stream
    {
        public Hive from, to;
        public int team, left;
        public float acc;
    }

    /// Builds the whole game at start and runs it: swipe from your jelly hives to send blob armies
    /// across the sea, take over every island.
    public class Game : MonoBehaviour
    {
        [SerializeField] Material litTemplate;
        [SerializeField] Shader fxShader, seaShader;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Material fontOutline;
        [SerializeField] AudioClip music;

        public static Game I;
        public static float clock;
        public const float BlobSpeed = 2.7f, BlobScale = 0.4f, ClashR = 0.32f;

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static Color HDR(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        public static readonly Color[] TeamCol = { Hex("#3b9dff"), Hex("#ff4b5c"), Hex("#ffc43a"), Hex("#a46cff") };
        public static readonly Color NeutralCol = Hex("#cfc8de");
        public static readonly string[] TeamName = { "BLUE", "RED", "YELLOW", "PURPLE" };
        public static Color Col(int owner) => owner < 0 ? NeutralCol : TeamCol[owner];

        public GameState state;
        public int level, bestLevel, sends;
        public bool bot, win, rivalsOn = true;
        public float botDelay = 0.8f, stateT, playT;
        public string levelName = "";
        public string lastEvent = "";
        public int captures, lost, clashes;

        public Camera cam;
        Transform world, levelRoot;
        public readonly List<Hive> hives = new List<Hive>();
        public readonly List<Blob> blobs = new List<Blob>();
        public readonly List<Stream> streams = new List<Stream>();
        readonly Stack<Blob> blobPool = new Stack<Blob>();
        Material[] teamMats; Material neutralMat, eyeWhite, eyePupil, grassMat, grass2Mat, sandMat, trunkMat, leafMat, leaf2Mat, rockMat, flowerMat, flower2Mat, goldMat;
        Material fxRing, fxSel, fxTarget, fxLine, puffMat, confMat, glowMat, seaMat;
        Material[] bodyInst;
        ParticleSystem puffPs, confPs, glowPs;
        Sfx sfx;
        readonly List<Matrix4x4>[] teamMx = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        readonly List<Matrix4x4> eyeMx = new List<Matrix4x4>();
        Matrix4x4[] mxBuf = new Matrix4x4[1023];
        readonly List<(Transform t, float age, float life, float size, Color c, MaterialPropertyBlock mpb, MeshRenderer r)> waves = new List<(Transform, float, float, float, Color, MaterialPropertyBlock, MeshRenderer)>();
        float shake; Vector3 camBase; Quaternion camRot;
        float[] aiT = new float[4];
        int[,] incoming = new int[32, 4];
        float botT, resultTapT;

        // input
        bool pointerWasDown, dragging;
        readonly List<Hive> sel = new List<Hive>();
        Hive tapSel, hover;
        Vector2 pressPos; Vector3 pointerWorld;
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        Transform pointerDot;

        // UI
        Canvas canvas;
        GameObject hud, titleScreen, resultScreen;
        TextMeshProUGUI levelText, nameText, hintText, bannerText, bannerSub, titleTap, titleBest, resTitle, resSub, resTap, shareText;
        RectTransform restartBtn, barRt, handRt;
        Image[] barSeg = new Image[4];
        float barW = 860f, bannerT = -9f;
        bool tutorial;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            UIKit.Font = font; UIKit.Outline = fontOutline;
            try { bestLevel = PlayerPrefs.GetInt("jelly_best", 0); level = PlayerPrefs.GetInt("jelly_level", 0); } catch { bestLevel = 0; level = 0; }

            teamMats = new Material[4];
            for (int i = 0; i < 4; i++) teamMats[i] = Lit("Team" + i, TeamCol[i], 0.82f);
            neutralMat = Lit("Neutral", NeutralCol, 0.6f);
            eyeWhite = Lit("EyeWhite", Color.white, 0.9f);
            eyePupil = Lit("Pupil", Hex("#1d1b33"), 0.95f);
            grassMat = Lit("Grass", Hex("#76d86a"), 0.15f);
            grass2Mat = Lit("Grass2", Hex("#62c95e"), 0.15f);
            sandMat = Lit("Sand", Hex("#ffe1a3"), 0.1f);
            trunkMat = Lit("Trunk", Hex("#b07850"), 0.1f);
            leafMat = Lit("Leaf", Hex("#3fb75a"), 0.25f);
            leaf2Mat = Lit("Leaf2", Hex("#2ea35a"), 0.25f);
            rockMat = Lit("Rock", Hex("#bcb6cf"), 0.2f);
            flowerMat = Lit("Flower", Hex("#ff7fb5"), 0.3f);
            flower2Mat = Lit("Flower2", Hex("#fff4d6"), 0.3f);
            goldMat = Lit("Gold", Hex("#ffd34d"), 0.85f, 0.4f);
            foreach (var m in new[] { eyeWhite, eyePupil }) m.enableInstancing = true;
            foreach (var m in teamMats) m.enableInstancing = true;

            fxRing = Fx("Wave", Color.white, 0f, false, false);
            fxSel = Fx("Sel", new Color(1f, 1f, 1f, 0.95f), 0f, false, false);
            fxTarget = Fx("Target", Hex("#fff36b"), 0f, false, false);
            fxLine = Fx("Line", Color.white, 0f, false, true);
            puffMat = Fx("Puff", Color.white, 3f, false);
            confMat = Fx("Confetti", Color.white, 0f, false);
            glowMat = Fx("Glow", HDR(Color.white, 1.7f), 1f, true);
            seaMat = new Material(seaShader) { name = "Sea" };
            seaMat.SetColor("_Deep", Hex("#1a8fe0")); seaMat.SetColor("_Shallow", Hex("#5ee6dd")); seaMat.SetColor("_Foam", Color.white);

            SetupWorld();
            sfx = gameObject.AddComponent<Sfx>();
            sfx.Init(music);
            BuildUI();
            BuildLevel();
            ShowTitle();
        }

        Material Lit(string name, Color c, float smooth, float metal = 0f)
        {
            var m = new Material(litTemplate) { name = name };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            return m;
        }

        Material Fx(string name, Color c, float soft, bool additive, bool vc = true)
        {
            var m = new Material(fxShader) { name = name };
            m.SetColor("_Color", c); m.SetFloat("_Soft", soft); m.SetFloat("_UseVC", vc ? 1f : 0f);
            m.SetFloat("_Add", additive ? 1f : 0f);
            m.SetFloat("_Src", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            m.SetFloat("_Dst", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            return m;
        }

        // ------------------------------------------------------------------ world

        void SetupWorld()
        {
            cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#1a8fe0");
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 120f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.renderShadows = true;
            camBase = new Vector3(0, 19.5f, -11.2f);
            cam.transform.position = camBase;
            cam.transform.LookAt(new Vector3(0, 0, -0.45f));
            camRot = cam.transform.rotation;
            FitCamera();

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.shadowDistance = 45f;

            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
            var lg = new GameObject("Sun");
            var sun = lg.AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = Hex("#fff3e0"); sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.45f; sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.25f;
            lg.transform.rotation = Quaternion.Euler(58f, -28f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#cfe6ff");
            RenderSettings.ambientEquatorColor = Hex("#bfe6ef");
            RenderSettings.ambientGroundColor = Hex("#7fb8d0");
            RenderSettings.ambientIntensity = 1f;

            var vgo = new GameObject("Post");
            var vol = vgo.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 10;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.45f); bloom.threshold.Override(1.05f); bloom.scatter.Override(0.6f);
            var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.24f); vig.smoothness.Override(0.5f);
            var ca = prof.Add<ColorAdjustments>(true); ca.saturation.Override(14f); ca.contrast.Override(10f); ca.postExposure.Override(0.05f);
            vol.sharedProfile = prof;

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            world = new GameObject("World").transform;
            MeshKit.Obj("Sea", world, MeshKit.Sea, seaMat, new Vector3(0, 0, 4f), Vector3.one);

            puffPs = MakePs("Puff", puffMat, -0.05f, 800, true);
            confPs = MakePs("Confetti", confMat, 0.9f, 1200, false);
            glowPs = MakePs("Glow", glowMat, 0.2f, 800, false);

            for (int i = 0; i < 12; i++)
            {
                var lgo = new GameObject("Arrow" + i);
                lgo.transform.SetParent(world, false);
                var lr = lgo.AddComponent<LineRenderer>();
                lr.sharedMaterial = fxLine; lr.positionCount = 2; lr.useWorldSpace = true;
                lr.widthCurve = new AnimationCurve(new Keyframe(0, 0.42f), new Keyframe(0.85f, 0.3f), new Keyframe(1f, 0.05f));
                lr.numCapVertices = 4; lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
                lr.alignment = LineAlignment.TransformZ;
                lgo.transform.rotation = Quaternion.Euler(90f, 0, 0);
                lr.enabled = false;
                lines.Add(lr);
            }
            pointerDot = MeshKit.Obj("PointerDot", world, MeshKit.Ring, fxSel, Vector3.zero, Vector3.one * 0.9f).transform;
            pointerDot.gameObject.SetActive(false);
        }

        void FitCamera()
        {
            float aspect = Mathf.Max(0.3f, cam.aspect);
            float baseV = 39.5f, baseAspect = 9f / 16f;
            float v = baseV;
            if (aspect < baseAspect) v = 2f * Mathf.Atan(Mathf.Tan(baseV * 0.5f * Mathf.Deg2Rad) * baseAspect / aspect) * Mathf.Rad2Deg;
            cam.fieldOfView = Mathf.Min(v, 70f);
        }

        ParticleSystem MakePs(string name, Material mat, float gravity, int max, bool grow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.6f; main.startSpeed = 0f; main.startSize = 0.3f; main.gravityModifier = gravity; main.maxParticles = max;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(grow ? 0.7f : 1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, grow ? AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f) : AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            if (!grow) { var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f); var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.dampen = 0.06f; lv.limit = 30f; }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        void Emit(ParticleSystem ps, Vector3 p, Vector3 v, Color c, float size, float life)
        {
            var e = new ParticleSystem.EmitParams { position = p, velocity = v, startColor = c, startSize = size, startLifetime = life, applyShapeToPosition = false, rotation = Random.Range(0f, 360f) };
            ps.Emit(e, 1);
        }

        void Wave(Vector3 p, Color c, float size, float life)
        {
            var go = MeshKit.Obj("Wave", world, MeshKit.Ring, fxRing, p, Vector3.one * 0.1f);
            var mpb = new MaterialPropertyBlock();
            var r = go.GetComponent<MeshRenderer>();
            waves.Add((go.transform, 0f, life, size, c, mpb, r));
        }

        // ------------------------------------------------------------------ level

        public void BuildLevel()
        {
            if (levelRoot) Destroy(levelRoot.gameObject);
            levelRoot = new GameObject("Level").transform;
            hives.Clear();
            foreach (var b in blobs) blobPool.Push(b);
            blobs.Clear(); streams.Clear(); sel.Clear(); tapSel = null; hover = null; dragging = false;
            captures = lost = clashes = sends = 0;
            var defs = Levels.Get(level, out levelName);
            var isl = new Vector4[16];
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                var h = new Hive { id = i, owner = d.owner, n = d.n, big = d.big, pos = new Vector3(d.x, 0, d.z) };
                h.islandR = d.big ? 1.12f : 0.86f;
                h.domeR = d.big ? 0.72f : 0.55f;
                h.root = new GameObject("Hive" + i).transform; h.root.SetParent(levelRoot, false); h.root.position = h.pos;
                var island = MeshKit.Obj("Island", h.root, MeshKit.Island(h.islandR, level * 31 + i * 7 + 3), grassMat, Vector3.zero, Vector3.one, true);
                island.GetComponent<MeshRenderer>().sharedMaterials = new[] { (i % 2 == 0) ? grassMat : grass2Mat, sandMat };
                Decorate(h, level * 97 + i * 13);
                var dome = MeshKit.Obj("Jelly", h.root, MeshKit.Blob, Body(h.owner), new Vector3(0, 0.34f, 0), Vector3.one, true);
                h.domeRenderer = dome.GetComponent<MeshRenderer>();
                h.domeRenderer.sharedMaterials = new[] { Body(h.owner), eyeWhite, eyePupil };
                h.dome = dome.transform;
                h.yaw = 180f + Random.Range(-15f, 15f);
                if (h.big)
                {
                    h.crown = new GameObject("Crown").transform; h.crown.SetParent(h.dome, false); h.crown.localPosition = new Vector3(0, 0.74f, 0);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * Mathf.PI * 2f / 5f;
                        MeshKit.Obj("Spike", h.crown, MeshKit.Cone, goldMat, new Vector3(Mathf.Cos(a) * 0.14f, 0, Mathf.Sin(a) * 0.14f), new Vector3(0.11f, 0.2f, 0.11f), true);
                    }
                    MeshKit.Obj("Band", h.crown, MeshKit.Cylinder, goldMat, new Vector3(0, 0.01f, 0), new Vector3(0.36f, 0.03f, 0.36f), true);
                }
                var ring = MeshKit.Obj("Ring", h.root, MeshKit.Ring, fxSel, new Vector3(0, 0.37f, 0), Vector3.one * (h.domeR * 3.1f));
                h.ring = ring.transform; h.ringRenderer = ring.GetComponent<MeshRenderer>(); ring.SetActive(false);
                var lgo = new GameObject("Count");
                lgo.transform.SetParent(h.root, false);
                var tmp = lgo.AddComponent<TextMeshPro>();
                tmp.font = font; if (fontOutline) tmp.fontSharedMaterial = fontOutline;
                tmp.fontSize = h.big ? 7.2f : 6.2f; tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
                tmp.textWrappingMode = TextWrappingModes.NoWrap; tmp.rectTransform.sizeDelta = new Vector2(4f, 2f);
                h.label = tmp; h.labelT = lgo.transform;
                hives.Add(h);
                isl[i] = new Vector4(h.pos.x, 0, h.pos.z, h.islandR * 1.08f);
            }
            seaMat.SetVectorArray("_Isl", isl);
            seaMat.SetFloat("_IslN", defs.Length);
            for (int t = 0; t < 4; t++) aiT[t] = 0f;
            UpdateHives(0f, true);
        }

        Material Body(int owner) => owner < 0 ? neutralMat : teamMats[owner];

        void Decorate(Hive h, int seed)
        {
            var rng = new System.Random(seed);
            int trees = h.big ? 3 : 2;
            float baseA = (float)rng.NextDouble() * 6.28f;
            for (int k = 0; k < trees + 3; k++)
            {
                float a = baseA + k * 2.1f + (float)rng.NextDouble() * 0.6f;
                // keep the front (toward camera, -z) clear for the number and the face
                if (Mathf.Sin(a) < -0.55f) a += 2.2f;
                float r = h.islandR * (0.68f + (float)rng.NextDouble() * 0.12f);
                var p = new Vector3(Mathf.Cos(a) * r, 0.33f, Mathf.Sin(a) * r);
                if (k < trees)
                {
                    float s = 0.75f + (float)rng.NextDouble() * 0.4f;
                    var t = new GameObject("Tree").transform; t.SetParent(h.root, false); t.localPosition = p;
                    MeshKit.Obj("Trunk", t, MeshKit.Cylinder, trunkMat, new Vector3(0, 0.15f * s, 0), new Vector3(0.09f, 0.15f, 0.09f) * s, true);
                    MeshKit.Obj("Leaves", t, MeshKit.Sphere, k % 2 == 0 ? leafMat : leaf2Mat, new Vector3(0, 0.42f * s, 0), new Vector3(0.42f, 0.38f, 0.42f) * s, true);
                    MeshKit.Obj("Leaves2", t, MeshKit.Sphere, k % 2 == 0 ? leafMat : leaf2Mat, new Vector3(0.08f, 0.6f * s, 0.02f), new Vector3(0.28f, 0.26f, 0.28f) * s, true);
                }
                else if (k == trees)
                {
                    MeshKit.Obj("Rock", h.root, MeshKit.Sphere, rockMat, p + new Vector3(0, 0.03f, 0), new Vector3(0.26f, 0.15f, 0.21f), true);
                }
                else
                {
                    var m = rng.Next(2) == 0 ? flowerMat : flower2Mat;
                    for (int f = 0; f < 3; f++)
                        MeshKit.Obj("Flower", h.root, MeshKit.Sphere, m, p + new Vector3((float)rng.NextDouble() * 0.2f - 0.1f, 0.03f, (float)rng.NextDouble() * 0.2f - 0.1f), Vector3.one * 0.07f, false);
                }
            }
        }

        // ------------------------------------------------------------------ flow

        void ShowTitle()
        {
            state = GameState.Title; stateT = 0f;
            titleScreen.SetActive(true); resultScreen.SetActive(false); hud.SetActive(false);
            titleBest.text = bestLevel > 0 ? "BEST: LEVEL " + (bestLevel + 1) : "";
        }

        public void StartGame()
        {
            titleScreen.SetActive(false); resultScreen.SetActive(false); hud.SetActive(true);
            sfx.Music(true);
            StartLevel();
        }

        public void StartLevel()
        {
            state = GameState.Intro; stateT = 0f; playT = 0f;
            resultScreen.SetActive(false); hud.SetActive(true);
            levelText.text = "LEVEL " + (level + 1);
            nameText.text = levelName.ToUpper();
            int rivals = 0; var seen = new HashSet<int>();
            foreach (var h in hives) if (h.owner > 0 && seen.Add(h.owner)) rivals++;
            Banner("LEVEL " + (level + 1), rivals == 1 ? "BEAT THE " + TeamName[First(seen)] + " JELLIES" : "BEAT " + rivals + " RIVAL COLOURS");
            tutorial = level == 0 && sends == 0;
            sfx.StartJingle();
            lastEvent = "start";
        }

        int First(HashSet<int> s) { foreach (var x in s) return x; return 1; }

        public void NextLevel()
        {
            level++;
            try { PlayerPrefs.SetInt("jelly_level", level); PlayerPrefs.Save(); } catch { }
            BuildLevel();
            StartLevel();
        }

        public void Restart()
        {
            BuildLevel();
            StartLevel();
        }

        public void GoLevel(int l)
        {
            level = Mathf.Max(0, l);
            titleScreen.SetActive(false);
            sfx.Music(true);
            BuildLevel();
            StartLevel();
        }

        void EndLevel(bool won)
        {
            state = GameState.Result; stateT = 0f; win = won;
            dragging = false; sel.Clear(); tapSel = null;
            resultScreen.SetActive(true);
            resTitle.text = won ? "VICTORY!" : "OVERRUN!";
            resTitle.color = won ? Hex("#ffe14d") : Hex("#ff6b7a");
            resSub.text = won ? "LEVEL " + (level + 1) + " TAKEN IN " + Mathf.RoundToInt(playT) + " S" : "THE JELLIES GOT YOU";
            resTap.text = won ? "TAP FOR THE NEXT LEVEL" : "TAP TO TRY AGAIN";
            if (won)
            {
                sfx.Clear();
                if (level + 1 > bestLevel) { bestLevel = level + 1; try { PlayerPrefs.SetInt("jelly_best", bestLevel); PlayerPrefs.Save(); } catch { } }
                foreach (var h in hives) Burst(h, TeamCol[0], 18);
            }
            else sfx.Fail();
            lastEvent = won ? "win" : "lose";
        }

        // ------------------------------------------------------------------ sending

        public bool Send(Hive from, Hive to)
        {
            if (from == null || to == null || from == to || from.n < 1) return false;
            foreach (var s in streams) if (s.from == from && s.team == from.owner) { s.to = to; s.left = from.n; return true; }
            streams.Add(new Stream { from = from, to = to, team = from.owner, left = from.n, acc = 1f });
            if (from.owner == 0) { sfx.Whoosh(); sends++; tutorial = false; }
            from.squishV -= 2.2f;
            for (int i = 0; i < 6; i++) Emit(puffPs, from.pos + new Vector3(Random.Range(-0.4f, 0.4f), 0.5f, Random.Range(-0.4f, 0.4f)), Vector3.up * 0.4f, Color.Lerp(Col(from.owner), Color.white, 0.5f), 0.5f, 0.5f);
            return true;
        }

        public bool SendIds(int a, int b) => a >= 0 && b >= 0 && a < hives.Count && b < hives.Count && Send(hives[a], hives[b]);

        void UpdateStreams(float dt)
        {
            for (int i = streams.Count - 1; i >= 0; i--)
            {
                var s = streams[i];
                if (s.from.owner != s.team || s.left <= 0 || s.from.n <= 0) { streams.RemoveAt(i); continue; }
                float rate = Mathf.Max(3.6f, s.left / 1.1f); // waves per second (3 blobs per wave)
                s.acc += dt * rate;
                while (s.acc >= 1f && s.left > 0 && s.from.n > 0)
                {
                    s.acc -= 1f;
                    for (int lane = -1; lane <= 1 && s.left > 0 && s.from.n > 0; lane++)
                    {
                        Spawn(s.from, s.to, s.team, lane);
                        s.left--; s.from.n--;
                    }
                }
            }
        }

        void Spawn(Hive from, Hive to, int team, int lane)
        {
            var b = blobPool.Count > 0 ? blobPool.Pop() : new Blob();
            var d = to.pos - from.pos; d.y = 0; float len = d.magnitude; var dir = d / Mathf.Max(0.001f, len);
            var perp = new Vector3(-dir.z, 0, dir.x);
            b.team = team; b.from = from; b.to = to; b.dir = dir;
            b.basePos = from.pos + dir * (from.domeR * 0.7f) + new Vector3(Random.Range(-0.05f, 0.05f), 0, Random.Range(-0.05f, 0.05f));
            b.lateral = perp * (lane * 0.3f + Random.Range(-0.04f, 0.04f));
            b.total = Mathf.Max(0.5f, len);
            b.phase = Random.Range(0f, 6.28f);
            b.y = 0.34f;
            blobs.Add(b);
            sfx.Blip(team);
        }

        void UpdateBlobs(float dt)
        {
            for (int i = blobs.Count - 1; i >= 0; i--)
            {
                var b = blobs[i];
                var to = b.to;
                var d = to.pos - b.basePos; d.y = 0;
                float dist = d.magnitude;
                if (dist < to.domeR * 0.75f) { Arrive(b); blobs.RemoveAt(i); blobPool.Push(b); continue; }
                b.dir = d / dist;
                b.basePos += b.dir * BlobSpeed * dt;
                b.phase += dt * 13f;
                bool land = (b.basePos - b.from.pos).sqrMagnitude < b.from.islandR * b.from.islandR * 0.9f || dist < to.islandR * 0.95f;
                float gy = land ? 0.34f : 0.0f;
                b.y = Mathf.MoveTowards(b.y, gy, dt * 3f);
            }
        }

        Vector3 BlobPos(Blob b)
        {
            var d = b.to.pos - b.basePos; d.y = 0;
            float f = Mathf.Clamp01((d.magnitude - b.to.domeR) / Mathf.Max(0.5f, b.total * 0.35f));
            var p = b.basePos + b.lateral * f;
            p.y = b.y + Mathf.Abs(Mathf.Sin(b.phase)) * 0.2f;
            return p;
        }

        void Arrive(Blob b)
        {
            var h = b.to;
            h.squishV -= 1.1f; h.punch = 1f; h.lastHit = Time.time;
            if (h.owner == b.team) { h.n++; if (b.team == 0) sfx.Squish(true); return; }
            h.n--;
            Emit(puffPs, BlobPos(b) + Vector3.up * 0.2f, Vector3.up * 0.6f, Color.Lerp(TeamCol[b.team], Color.white, 0.3f), 0.35f, 0.35f);
            if (b.team == 0 || h.owner == 0) sfx.Squish(b.team == 0);
            if (h.n < 0)
            {
                int old = h.owner;
                h.owner = b.team; h.n = 1; h.flipT = Time.time; h.growAcc = 0f;
                h.domeRenderer.sharedMaterials = new[] { Body(h.owner), eyeWhite, eyePupil };
                Burst(h, TeamCol[b.team], 34);
                Wave(h.pos + Vector3.up * 0.38f, TeamCol[b.team], h.islandR * 3.4f, 0.7f);
                if (b.team == 0) { captures++; sfx.Capture(true); shake = Mathf.Max(shake, 0.25f); lastEvent = "captured " + h.id; }
                else if (old == 0) { lost++; sfx.Capture(false); shake = Mathf.Max(shake, 0.18f); lastEvent = "lost " + h.id; }
                foreach (var s in streams) if (s.from == h) s.left = 0;
                if (sel.Contains(h) && h.owner != 0) sel.Remove(h);
                if (tapSel == h) tapSel = null;
            }
        }

        void Burst(Hive h, Color c, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var v = new Vector3(Random.Range(-1f, 1f), Random.Range(1.6f, 3.6f), Random.Range(-1f, 1f)) * 2.2f;
                Emit(confPs, h.pos + Vector3.up * 0.9f, v, i % 3 == 0 ? Color.white : Color.Lerp(c, Color.white, Random.Range(0f, 0.3f)), Random.Range(0.14f, 0.24f), Random.Range(0.8f, 1.3f));
            }
            for (int i = 0; i < 8; i++) Emit(puffPs, h.pos + new Vector3(Random.Range(-0.6f, 0.6f), 0.45f, Random.Range(-0.6f, 0.6f)), Vector3.up * 0.5f, Color.Lerp(c, Color.white, 0.55f), 0.9f, 0.7f);
            for (int i = 0; i < 10; i++) Emit(glowPs, h.pos + Vector3.up * 0.7f, Random.onUnitSphere * 3f + Vector3.up * 2f, Color.Lerp(c, Color.white, 0.4f), 0.22f, 0.5f);
        }

        // clashes: blobs of different colours that meet pop each other, one for one
        const int GridSize = 1024;
        readonly int[] cellHead = new int[GridSize];
        int[] nextIdx = new int[2048];
        Vector3[] posCache = new Vector3[2048];
        bool[] dead = new bool[2048];

        void Clashes()
        {
            int n = blobs.Count;
            if (n < 2) return;
            if (nextIdx.Length < n) { nextIdx = new int[n * 2]; posCache = new Vector3[n * 2]; dead = new bool[n * 2]; }
            for (int i = 0; i < GridSize; i++) cellHead[i] = -1;
            const float cs = 0.6f;
            for (int i = 0; i < n; i++)
            {
                var p = blobs[i].basePos + blobs[i].lateral * 0.5f; posCache[i] = p; dead[i] = false;
                int cx = Mathf.FloorToInt(p.x / cs), cz = Mathf.FloorToInt(p.z / cs);
                int k = Cell(cx, cz);
                nextIdx[i] = cellHead[k]; cellHead[k] = i;
            }
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                if (dead[i]) continue;
                var p = posCache[i]; int team = blobs[i].team;
                int cx = Mathf.FloorToInt(p.x / cs), cz = Mathf.FloorToInt(p.z / cs);
                for (int dx = -1; dx <= 1 && !dead[i]; dx++)
                for (int dz = -1; dz <= 1 && !dead[i]; dz++)
                {
                    for (int j = cellHead[Cell(cx + dx, cz + dz)]; j >= 0; j = nextIdx[j])
                    {
                        if (j == i || dead[j] || blobs[j].team == team) continue;
                        var q = posCache[j];
                        float ddx = q.x - p.x, ddz = q.z - p.z;
                        if (ddx * ddx + ddz * ddz < ClashR * ClashR)
                        {
                            dead[i] = dead[j] = true; any = true; clashes++;
                            var mid = (BlobPos(blobs[i]) + BlobPos(blobs[j])) * 0.5f + Vector3.up * 0.15f;
                            for (int e = 0; e < 3; e++)
                            {
                                Emit(glowPs, mid, Random.onUnitSphere * 2.2f + Vector3.up, Color.Lerp(TeamCol[blobs[i].team], Color.white, 0.4f), 0.16f, 0.35f);
                                Emit(glowPs, mid, Random.onUnitSphere * 2.2f + Vector3.up, Color.Lerp(TeamCol[blobs[j].team], Color.white, 0.4f), 0.16f, 0.35f);
                            }
                            Emit(puffPs, mid, Vector3.up * 0.4f, new Color(1, 1, 1, 0.8f), 0.45f, 0.3f);
                            if (team == 0 || blobs[j].team == 0) sfx.Pop();
                            break;
                        }
                    }
                }
            }
            if (!any) return;
            int w = 0;
            for (int i = 0; i < n; i++)
            {
                if (dead[i]) { blobPool.Push(blobs[i]); continue; }
                blobs[w++] = blobs[i];
            }
            blobs.RemoveRange(w, n - w);
        }

        static int Cell(int x, int z) { unchecked { return (int)(((uint)(x * 73856093) ^ (uint)(z * 19349663)) % GridSize); } }

        // ------------------------------------------------------------------ AI

        void CountIncoming()
        {
            if (incoming.GetLength(0) < hives.Count) incoming = new int[hives.Count + 8, 4];
            System.Array.Clear(incoming, 0, incoming.Length);
            foreach (var b in blobs) incoming[b.to.id, b.team]++;
            foreach (var s in streams) incoming[s.to.id, s.team] += Mathf.Min(s.left, s.from.n);
        }

        readonly List<Hive> mine = new List<Hive>();
        readonly List<Hive> srcs = new List<Hive>();
        readonly List<Hive> bestSrcs = new List<Hive>();

        /// Picks an attack for this team: the best target its nearby hives can take, or a reinforcement.
        public bool Think(int team, float margin, float playerBias)
        {
            mine.Clear();
            foreach (var h in hives) if (h.owner == team) mine.Add(h);
            if (mine.Count == 0) return false;
            Hive best = null; float bestScore = float.MinValue;
            foreach (var t in hives)
            {
                if (t.owner == team) continue;
                float def = t.n;
                if (t.owner >= 0) def += incoming[t.id, t.owner];
                for (int k = 0; k < 4; k++) if (k != team && k != t.owner) def -= incoming[t.id, k] * 0.5f;
                def -= incoming[t.id, team];
                Hive closest = null; float cd = 99f;
                foreach (var s in mine) { float dd = Vector3.Distance(s.pos, t.pos); if (dd < cd) { cd = dd; closest = s; } }
                if (t.owner >= 0) def += cd / BlobSpeed / t.GrowEvery;
                srcs.Clear();
                mine.Sort((a, b) => Vector3.Distance(a.pos, t.pos).CompareTo(Vector3.Distance(b.pos, t.pos)));
                float sum = 0f, distSum = 0f;
                foreach (var s in mine)
                {
                    if (s.n < 4) continue;
                    bool busy = false; foreach (var st in streams) if (st.from == s) busy = true;
                    if (busy) continue;
                    // don't strip a hive that is itself under attack
                    int threat = 0; for (int k = 0; k < 4; k++) if (k != team) threat += incoming[s.id, k];
                    if (threat > s.n * 0.6f) continue;
                    srcs.Add(s); sum += s.n; distSum += Vector3.Distance(s.pos, t.pos);
                    if (sum > def + margin) break;
                    if (srcs.Count >= 3) break;
                }
                if (srcs.Count == 0 || sum <= def + margin) continue;
                float score = (sum - def) * 0.08f - distSum / srcs.Count * 0.9f - srcs.Count * 0.6f + (t.owner < 0 ? 1.2f : 0f) + (t.big ? 1.6f : 0f) + (t.owner == 0 ? playerBias : 0f) - def * 0.05f;
                if (score > bestScore) { bestScore = score; best = t; bestSrcs.Clear(); bestSrcs.AddRange(srcs); }
            }
            if (best != null)
            {
                foreach (var s in bestSrcs) Send(s, best);
                return true;
            }
            // reinforce a threatened hive from the strongest neighbour
            foreach (var h in mine)
            {
                int threat = 0; for (int k = 0; k < 4; k++) if (k != team) threat += incoming[h.id, k];
                if (threat <= h.n + incoming[h.id, team]) continue;
                Hive helper = null; float hd = 99f;
                foreach (var s in mine) { if (s == h || s.n < 6) continue; float dd = Vector3.Distance(s.pos, h.pos); if (dd < hd) { hd = dd; helper = s; } }
                if (helper != null) { Send(helper, h); return true; }
            }
            return false;
        }

        float RivalInterval => Mathf.Max(1.0f, 3.4f - level * 0.28f);
        float RivalMargin => level == 0 ? 5f : Mathf.Max(1f, 3f - level * 0.25f);

        void UpdateAI(float dt)
        {
            CountIncoming();
            float grace = level == 0 ? 4f : 1.5f;
            if (playT > grace && rivalsOn)
            {
                for (int t = 1; t < 4; t++)
                {
                    aiT[t] -= dt;
                    if (aiT[t] > 0f) continue;
                    aiT[t] = RivalInterval * Random.Range(0.75f, 1.25f);
                    Think(t, RivalMargin, level == 0 ? -3f : 0.4f);
                }
            }
            if (bot && !dragging)
            {
                botT -= dt;
                if (botT <= 0f) { botT = botDelay * Random.Range(0.8f, 1.2f); Think(0, 2f, 0.8f); }
            }
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            clock = Time.unscaledTime;
            float dt = Time.deltaTime;
            stateT += dt;
            FitCamera();
            HandlePointer();

            if (state == GameState.Title)
            {
                if (bot && stateT > 1.2f) StartGame();
            }
            else if (state == GameState.Intro)
            {
                if (stateT > 1.3f) { state = GameState.Play; stateT = 0f; }
            }
            else if (state == GameState.Play)
            {
                playT += dt;
                Grow(dt);
                UpdateAI(dt);
                CheckEnd();
            }
            else if (state == GameState.Result)
            {
                Grow(dt * 0.5f);
                if (bot && stateT > 2.2f) { if (win) NextLevel(); else Restart(); }
            }
            if (state != GameState.Title)
            {
                UpdateStreams(dt);
                UpdateBlobs(dt);
                Clashes();
            }
            UpdateHives(dt, false);
            DrawBlobs();
            UpdateWaves(dt);
            UpdateCamera(dt);
            UpdateUI(dt);
        }

        void Grow(float dt)
        {
            foreach (var h in hives)
            {
                if (h.owner < 0) continue;
                if (h.n >= h.Cap) { h.growAcc = 0f; continue; }
                h.growAcc += dt;
                if (h.growAcc >= h.GrowEvery) { h.growAcc -= h.GrowEvery; h.n++; if (h.owner == 0) { h.punch = Mathf.Max(h.punch, 0.35f); } }
            }
        }

        void CheckEnd()
        {
            bool[] alive = new bool[4];
            foreach (var h in hives) if (h.owner >= 0) alive[h.owner] = true;
            foreach (var b in blobs) alive[b.team] = true;
            if (!alive[0]) { EndLevel(false); return; }
            if (!alive[1] && !alive[2] && !alive[3]) EndLevel(true);
        }

        void UpdateHives(float dt, bool snap)
        {
            float t = Time.time;
            foreach (var h in hives)
            {
                // spring squish
                h.squishV += (-h.squish * 90f - h.squishV * 9f) * dt;
                h.squish += h.squishV * dt;
                h.squish = Mathf.Clamp(h.squish, -0.35f, 0.35f);
                float idle = Mathf.Sin(t * 2.4f + h.id * 1.7f) * 0.025f;
                float grow = 0.82f + 0.36f * Mathf.Sqrt(Mathf.Clamp01(h.n / (float)h.Cap));
                float flip = Mathf.Clamp01((t - h.flipT) / 0.45f);
                float pop = flip < 1f ? 1f + Mathf.Sin(flip * Mathf.PI) * 0.35f : 1f;
                float s = (h.big ? 1.42f : 1.08f) * grow * pop;
                float sq = h.squish + idle;
                h.dome.localScale = new Vector3(s * (1f - sq * 0.6f), s * (1f + sq), s * (1f - sq * 0.6f));
                // look at the pointer while you drag from it, otherwise at the camera with a little sway
                float targetYaw = 180f + Mathf.Sin(t * 0.7f + h.id) * 12f;
                if (h.owner == 0 && dragging && sel.Contains(h))
                {
                    var d = pointerWorld - h.pos; d.y = 0;
                    if (d.sqrMagnitude > 0.2f) targetYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                }
                h.yaw = Mathf.LerpAngle(h.yaw, targetYaw, snap ? 1f : dt * 6f);
                h.dome.localRotation = Quaternion.Euler(0, h.yaw, 0);
                // number
                if (h.shown != h.n) { h.label.text = h.n.ToString(); h.shown = h.n; }
                h.punch = Mathf.MoveTowards(h.punch, 0f, dt * 4f);
                float ls = 1f + h.punch * 0.28f;
                h.labelT.localScale = Vector3.one * ls;
                h.labelT.position = h.pos + new Vector3(0, 0.34f + h.dome.localScale.y * 0.82f + 0.45f, -0.25f);
                h.labelT.rotation = camRot;
                h.label.color = h.owner < 0 ? Hex("#f2eefa") : Color.Lerp(Color.white, Col(h.owner), 0.12f);
                h.label.enabled = state != GameState.Title;
                // selection ring
                bool on = state == GameState.Play || state == GameState.Intro;
                bool selected = on && (sel.Contains(h) || tapSel == h);
                bool targeted = on && (dragging || tapSel != null) && hover == h && !sel.Contains(h);
                h.ring.gameObject.SetActive(selected || targeted);
                if (selected || targeted)
                {
                    h.ringRenderer.sharedMaterial = targeted ? fxTarget : fxSel;
                    float pr = 1f + Mathf.Sin(t * 8f) * 0.05f;
                    h.ring.localScale = Vector3.one * h.domeR * 3.1f * pr * (targeted ? 1.1f : 1f);
                }
            }
        }

        void DrawBlobs()
        {
            for (int k = 0; k < 4; k++) teamMx[k].Clear();
            eyeMx.Clear();
            foreach (var b in blobs)
            {
                var p = BlobPos(b);
                float hop = Mathf.Abs(Mathf.Sin(b.phase));
                float sq = (1f - hop) * 0.22f;
                var s = new Vector3(BlobScale * (1f + sq * 0.5f), BlobScale * (1f - sq), BlobScale * (1f + sq * 0.5f));
                var m = Matrix4x4.TRS(p, Quaternion.LookRotation(b.dir), s);
                teamMx[b.team].Add(m); eyeMx.Add(m);
            }
            for (int k = 0; k < 4; k++) Draw(teamMats[k], 0, teamMx[k]);
            Draw(eyeWhite, 1, eyeMx);
            Draw(eyePupil, 2, eyeMx);
        }

        void Draw(Material mat, int sub, List<Matrix4x4> list)
        {
            if (list.Count == 0) return;
            var rp = new RenderParams(mat) { shadowCastingMode = sub == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * 60f) };
            for (int i = 0; i < list.Count; i += 1023)
            {
                int c = Mathf.Min(1023, list.Count - i);
                list.CopyTo(i, mxBuf, 0, c);
                Graphics.RenderMeshInstanced(rp, MeshKit.Blob, sub, mxBuf, c);
            }
        }

        void UpdateWaves(float dt)
        {
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                var w = waves[i];
                w.age += dt;
                float k = w.age / w.life;
                if (k >= 1f) { Destroy(w.t.gameObject); waves.RemoveAt(i); continue; }
                w.t.localScale = Vector3.one * Mathf.Lerp(0.4f, w.size, 1f - (1f - k) * (1f - k));
                var c = Color.Lerp(w.c, Color.white, 0.4f); c.a = 1f - k;
                w.mpb.SetColor("_Color", c); w.r.SetPropertyBlock(w.mpb);
                waves[i] = w;
            }
        }

        void UpdateCamera(float dt)
        {
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.2f);
            float s = shake * shake;
            var off = new Vector3(Mathf.PerlinNoise(clock * 25f, 1f) - 0.5f, 0, Mathf.PerlinNoise(1f, clock * 25f) - 0.5f) * s * 2.2f;
            cam.transform.position = camBase + off;
            cam.transform.rotation = camRot;
        }

        // ------------------------------------------------------------------ input

        Hive PickHive(Vector3 wp, float extra = 0.25f)
        {
            Hive best = null; float bd = 99f;
            foreach (var h in hives)
            {
                var d = wp - h.pos; d.y = 0; float dist = d.magnitude;
                if (dist < h.islandR + extra && dist < bd) { bd = dist; best = h; }
            }
            return best;
        }

        bool ScreenToWorld(Vector2 sp, out Vector3 wp)
        {
            var ray = cam.ScreenPointToRay(sp);
            var plane = new Plane(Vector3.up, new Vector3(0, 0.4f, 0));
            if (plane.Raycast(ray, out float e)) { wp = ray.GetPoint(e); return true; }
            wp = Vector3.zero; return false;
        }

        bool OverButton(Vector2 sp) => restartBtn != null && hud.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(restartBtn, sp, null);

        void HandlePointer()
        {
            var ptr = Pointer.current;
            bool down = ptr != null && ptr.press.isPressed;
            Vector2 pos = ptr != null ? ptr.position.ReadValue() : Vector2.zero;
            // per-frame flags catch a quick tap whose press and release land in the same frame
            bool pressed = ptr != null && (ptr.press.wasPressedThisFrame || (down && !pointerWasDown));
            bool released = ptr != null && (ptr.press.wasReleasedThisFrame || (!down && pointerWasDown));
            pointerWasDown = down;
            if (ptr != null && ScreenToWorld(pos, out var wp)) pointerWorld = wp;

            if (state == GameState.Title) { if (released) StartGame(); HideLines(); return; }
            if (state == GameState.Result) { if (released && stateT > 0.8f) { if (win) NextLevel(); else Restart(); } HideLines(); return; }
            if (state != GameState.Play && state != GameState.Intro) { HideLines(); return; }
            if (pressed && OverButton(pos)) { Restart(); return; }

            hover = (dragging || tapSel != null) ? PickHive(pointerWorld) : null;
            if (pressed)
            {
                pressPos = pos;
                var h = PickHive(pointerWorld);
                if (tapSel != null && h != null && h != tapSel)
                {
                    if (h.owner == 0 && tapSel.owner == 0 && false) { }
                    Send(tapSel, h); tapSel = null; dragging = false; sel.Clear();
                }
                else if (h != null && h.owner == 0)
                {
                    dragging = true; sel.Clear(); sel.Add(h); sfx.Select(); h.squishV -= 0.8f;
                }
                else tapSel = null;
            }
            if (dragging && down)
            {
                var h = PickHive(pointerWorld, 0f);
                if (h != null && h.owner == 0 && !sel.Contains(h) && (pos - pressPos).magnitude > 12f) { sel.Add(h); sfx.Select(); h.squishV -= 0.8f; }
            }
            if (dragging && released)
            {
                dragging = false;
                var target = PickHive(pointerWorld);
                bool moved = (pos - pressPos).magnitude > 20f;
                if (target != null && !(sel.Count == 1 && sel[0] == target))
                {
                    // the last hive you slid over is the target when you let go on your own hive
                    foreach (var s in sel) if (s != target && s.owner == 0) Send(s, target);
                    sel.Clear();
                }
                else if (!moved && sel.Count == 1) { tapSel = sel[0]; sel.Clear(); }
                else sel.Clear();
            }
            DrawLines();
        }

        void HideLines() { foreach (var l in lines) l.enabled = false; pointerDot.gameObject.SetActive(false); }

        void DrawLines()
        {
            int i = 0;
            var srcList = dragging ? sel : (tapSel != null ? new List<Hive> { tapSel } : null);
            if (srcList != null && (dragging || tapSel != null))
            {
                var end = hover != null && !srcList.Contains(hover) ? hover.pos : pointerWorld;
                foreach (var s in srcList)
                {
                    if (i >= lines.Count) break;
                    var lr = lines[i++];
                    var a = s.pos + Vector3.up * 0.42f; var b = end; b.y = 0.42f;
                    var d = b - a; if (d.magnitude < 0.3f) { lr.enabled = false; continue; }
                    a += d.normalized * s.domeR * 0.9f;
                    if (hover != null && !srcList.Contains(hover)) b -= d.normalized * hover.domeR * 1.2f;
                    lr.enabled = true; lr.SetPosition(0, a); lr.SetPosition(1, b);
                    var c = Color.Lerp(TeamCol[0], Color.white, 0.55f); c.a = 0.9f;
                    lr.startColor = c; var c2 = Color.white; c2.a = 0.95f; lr.endColor = c2;
                }
                pointerDot.gameObject.SetActive(hover == null || srcList.Contains(hover));
                pointerDot.position = new Vector3(pointerWorld.x, 0.42f, pointerWorld.z);
            }
            else pointerDot.gameObject.SetActive(false);
            for (; i < lines.Count; i++) lines[i].enabled = false;
        }

        // ------------------------------------------------------------------ UI

        void BuildUI()
        {
            var cgo = new GameObject("Canvas");
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            var panel = new Color(0.08f, 0.16f, 0.36f, 0.55f);
            var topL = Vector2.up; var topR = Vector2.one; var topC = new Vector2(0.5f, 1f); var botC = new Vector2(0.5f, 0f); var mid = new Vector2(0.5f, 0.5f);

            hud = new GameObject("HUD", typeof(RectTransform)); hud.transform.SetParent(cgo.transform, false); UIKit.Stretch((RectTransform)hud.transform);
            var pill = UIKit.Img("LevelPill", hud.transform, UIKit.Rounded, panel, topL, new Vector2(200, -95), new Vector2(320, 88));
            levelText = UIKit.Text("Level", pill.transform, "LEVEL 1", 52, Color.white, mid, new Vector2(0, 2), new Vector2(320, 88));
            nameText = UIKit.Text("Name", hud.transform, "", 40, new Color(1, 1, 1, 0.92f), topC, new Vector2(0, -175), new Vector2(900, 60));
            var rb = UIKit.Img("Restart", hud.transform, UIKit.Circle, panel, topR, new Vector2(-100, -95), new Vector2(100, 100));
            restartBtn = rb.rectTransform;
            UIKit.Img("RingIcon", rb.transform, UIKit.Ring, Color.white, mid, Vector2.zero, new Vector2(54, 54));
            UIKit.Img("Arrow", rb.transform, UIKit.Diamond, Color.white, mid, new Vector2(16, 22), new Vector2(26, 26));

            var bar = UIKit.Img("Bar", hud.transform, UIKit.Rounded, panel, botC, new Vector2(0, 120), new Vector2(barW + 24, 66));
            barRt = bar.rectTransform;
            for (int i = 0; i < 4; i++)
            {
                barSeg[i] = UIKit.Img("Seg" + i, bar.transform, UIKit.Rounded, TeamCol[i], new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(0, 42));
                barSeg[i].rectTransform.pivot = new Vector2(0f, 0.5f);
            }
            shareText = UIKit.Text("Share", bar.transform, "", 36, Color.white, mid, new Vector2(0, 2), new Vector2(barW, 60));
            hintText = UIKit.Text("Hint", hud.transform, "SWIPE FROM YOUR BLUE JELLY", 50, Color.white, botC, new Vector2(0, 215), new Vector2(1040, 70));
            var hand = UIKit.Img("Hand", hud.transform, UIKit.Circle, new Color(1, 1, 1, 0.85f), mid, Vector2.zero, new Vector2(70, 70));
            UIKit.Img("HandRing", hand.transform, UIKit.Ring, new Color(1, 1, 1, 0.9f), mid, Vector2.zero, new Vector2(120, 120));
            handRt = hand.rectTransform;

            bannerText = UIKit.Text("Banner", cgo.transform, "", 130, Hex("#ffe14d"), mid, new Vector2(0, 360), new Vector2(1000, 170));
            bannerSub = UIKit.Text("BannerSub", cgo.transform, "", 52, Color.white, mid, new Vector2(0, 250), new Vector2(1040, 80));

            titleScreen = new GameObject("Title", typeof(RectTransform)); titleScreen.transform.SetParent(cgo.transform, false); UIKit.Stretch((RectTransform)titleScreen.transform);
            UIKit.Img("Shade", titleScreen.transform, UIKit.VGrad, new Color(0.05f, 0.12f, 0.35f, 0.55f), topC, new Vector2(0, -430), new Vector2(1600, 860));
            UIKit.Text("Logo1", titleScreen.transform, "JELLY", 210, Hex("#6fc0ff"), topC, new Vector2(0, -270), new Vector2(1000, 230));
            UIKit.Text("Logo2", titleScreen.transform, "SIEGE", 230, Hex("#ff6b9a"), topC, new Vector2(0, -470), new Vector2(1000, 250));
            UIKit.Text("Tag", titleScreen.transform, "SWIPE. SWARM. TAKE EVERY ISLAND.", 46, Color.white, topC, new Vector2(0, -640), new Vector2(1040, 70));
            titleTap = UIKit.Text("Tap", titleScreen.transform, "TAP TO PLAY", 80, Color.white, botC, new Vector2(0, 330), new Vector2(1000, 110));
            titleBest = UIKit.Text("Best", titleScreen.transform, "", 44, Hex("#ffe14d"), botC, new Vector2(0, 230), new Vector2(1000, 70));

            resultScreen = new GameObject("Result", typeof(RectTransform)); resultScreen.transform.SetParent(cgo.transform, false); UIKit.Stretch((RectTransform)resultScreen.transform);
            var rp = UIKit.Img("Panel", resultScreen.transform, UIKit.Rounded, new Color(0.06f, 0.12f, 0.32f, 0.72f), mid, new Vector2(0, 120), new Vector2(940, 520));
            resTitle = UIKit.Text("Title", rp.transform, "VICTORY!", 150, Hex("#ffe14d"), mid, new Vector2(0, 120), new Vector2(940, 180));
            resSub = UIKit.Text("Sub", rp.transform, "", 50, Color.white, mid, new Vector2(0, -10), new Vector2(940, 70));
            resTap = UIKit.Text("Tap", rp.transform, "", 56, Hex("#8fd3ff"), mid, new Vector2(0, -150), new Vector2(940, 80));
            resultScreen.SetActive(false);
        }

        public void Banner(string a, string b) { bannerText.text = a; bannerSub.text = b; bannerT = 0f; }

        void UpdateUI(float dt)
        {
            float t = clock;
            if (titleScreen.activeSelf) titleTap.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 4f) * 0.05f);
            if (resultScreen.activeSelf)
            {
                float k = Mathf.Clamp01(stateT / 0.35f);
                resultScreen.transform.localScale = Vector3.one * (k < 1f ? Mathf.LerpUnclamped(0.6f, 1f, 1f + 2.2f * Mathf.Pow(k - 1f, 3) + 1.2f * Mathf.Pow(k - 1f, 2)) : 1f);
                resTap.alpha = stateT > 0.8f ? 0.7f + 0.3f * Mathf.Sin(t * 5f) : 0f;
            }
            if (bannerT >= 0f)
            {
                bannerT += dt;
                float a = bannerT < 0.15f ? bannerT / 0.15f : bannerT > 1.5f ? Mathf.Clamp01(1f - (bannerT - 1.5f) / 0.3f) : 1f;
                float s = bannerT < 0.25f ? Mathf.Lerp(1.4f, 1f, bannerT / 0.25f) : 1f;
                bannerText.alpha = a; bannerSub.alpha = a;
                bannerText.transform.localScale = Vector3.one * s;
                if (bannerT > 1.8f) { bannerT = -1f; bannerText.text = ""; bannerSub.text = ""; }
            }
            if (!hud.activeSelf) return;
            // power bar
            float[] tot = new float[4]; float all = 0f;
            foreach (var h in hives) if (h.owner >= 0) tot[h.owner] += h.n;
            foreach (var b in blobs) tot[b.team] += 1f;
            for (int i = 0; i < 4; i++) all += tot[i];
            float x = 12f;
            for (int i = 0; i < 4; i++)
            {
                float w = all > 0 ? barW * tot[i] / all : 0f;
                var rt = barSeg[i].rectTransform;
                float cur = rt.sizeDelta.x;
                w = Mathf.Lerp(cur, w, Mathf.Clamp01(dt * 8f));
                rt.sizeDelta = new Vector2(w, 42); rt.anchoredPosition = new Vector2(x, 0);
                barSeg[i].enabled = w > 2f;
                x += w;
            }
            shareText.text = all > 0 ? "YOU " + Mathf.RoundToInt(100f * tot[0] / all) + "%" : "";
            bool showHint = tutorial && state != GameState.Result;
            hintText.alpha = showHint ? 0.75f + 0.25f * Mathf.Sin(t * 4f) : 0f;
            handRt.gameObject.SetActive(showHint && state == GameState.Play);
            if (showHint && state == GameState.Play)
            {
                Hive a = null, b = null; float bd = 99f;
                foreach (var h in hives) if (h.owner == 0) a = h;
                if (a != null) foreach (var h in hives) if (h.owner < 0) { float d = Vector3.Distance(h.pos, a.pos); if (d < bd) { bd = d; b = h; } }
                if (a != null && b != null)
                {
                    float k = Mathf.Repeat(t * 0.6f, 1f);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.15f) / 0.6f));
                    var sa = cam.WorldToScreenPoint(a.pos + Vector3.up * 0.5f); var sb = cam.WorldToScreenPoint(b.pos + Vector3.up * 0.5f);
                    var sp = Vector3.Lerp(sa, sb, e);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, sp, null, out var lp);
                    handRt.anchoredPosition = lp;
                    float alpha = k < 0.1f ? k / 0.1f : k > 0.85f ? (1f - k) / 0.15f : 1f;
                    foreach (var img in handRt.GetComponentsInChildren<Image>()) { var c = img.color; c.a = 0.9f * alpha; img.color = c; }
                    handRt.localScale = Vector3.one * (k < 0.15f ? 1.2f - k : 1f);
                }
            }
        }

        public int BlobCount => blobs.Count;
        public int HiveCount(int team) { int c = 0; foreach (var h in hives) if (h.owner == team) c++; return c; }
        public int TeamTotal(int team) { int c = 0; foreach (var h in hives) if (h.owner == team) c += h.n; foreach (var b in blobs) if (b.team == team) c++; return c; }
    }
}
