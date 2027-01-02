using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Novara.Audio;
using Novara.Core;
using Novara.Performance;
using Novara.Player;
using Novara.Simulation;
using Novara.UI;

namespace Novara.Adventure
{
    /// <summary>
    /// Standalone runtime bootstrapper for the Port Novara BotW-style Coastal Adventure World.
    /// Drives Player (casual-man.glb), BoatController (sail to 3 offshore islands!),
    /// CoastalAtmosphereController (Dawn / Day / Sunset / Cobalt Night), smooth sailing camera pullback,
    /// and a clean, unobstructed Arabic touch HUD.
    /// </summary>
    public sealed class AdventureBootstrap : MonoBehaviour
    {
        [Header("Scene References (wired by NovaraEditorSceneBuilder)")]
        [SerializeField] private CoastalAdventureWorldBuilder worldBuilder;
        [SerializeField] private CoastalAtmosphereController atmosphere;
        [SerializeField] private PlayerController player;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Light sunLight;
        [SerializeField] private Font arabicFont;
        [SerializeField] private NovaraConfigAsset config;

        private InputController _input;
        private AudioController _audio;
        private ThirdPersonCameraController _footCam;
        private PerformanceMonitor _perf;
        private BoatController _activeBoat;
        private bool _sailing;
        private float _sailCamYaw;
        private float _sailCamPitch = 16f;
        private bool _initialized;

        // Clean minimal Arabic Adventure HUD elements
        private GameObject _onFootPanel;
        private GameObject _sailingPanel;
        private GameObject _settingsPanel;
        private GameObject _boatPromptBtn;
        private Text _boatPromptText;
        private Text _knotText;
        private Text _clockText;
        private Text _perfText;
        private RectTransform _mapPlayerDot;
        private RectTransform _mapBoatDot;
        private Material _uiMat;
        private Sprite _circleSprite;
        private float _uiTick;
        private bool _showPerf = true;

        private readonly System.Collections.Generic.List<string> _startupErrors = new System.Collections.Generic.List<string>();
        private bool _hudBuilt;

        private void Start()
        {
            if (_initialized) return;
            _initialized = true;

            TryInit("CameraAndSun", () =>
            {
                if (mainCamera == null) mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    var cGo = new GameObject("Main Camera") { tag = "MainCamera" };
                    mainCamera = cGo.AddComponent<Camera>();
                    cGo.AddComponent<AudioListener>();
                }
                mainCamera.clearFlags = CameraClearFlags.Skybox;
                mainCamera.backgroundColor = new Color(0.36f, 0.68f, 0.96f, 1f);
                mainCamera.nearClipPlane = 0.25f;
                mainCamera.farClipPlane = 1350f;

                if (sunLight == null)
                {
                    var lights = FindObjectsByType<Light>();
                    for (int i = 0; i < lights.Length; i++)
                        if (lights[i].type == LightType.Directional) { sunLight = lights[i]; break; }
                }
            });

            TryInit("CoastalWorld", () =>
            {
                if (worldBuilder == null) worldBuilder = FindAnyObjectByType<CoastalAdventureWorldBuilder>();
                if (worldBuilder != null)
                {
                    if (!worldBuilder.HasValidBakedWorld())
                        worldBuilder.GenerateWorld();
                    worldBuilder.EnsureRuntimeReferences();
                }
            });

            TryInit("CoreSystems", () =>
            {
                _input = GetOrAdd<InputController>("System_Input");
                _audio = GetOrAdd<AudioController>("System_Audio");
                _perf = GetOrAdd<PerformanceMonitor>("System_PerformanceMonitor");
                if (atmosphere == null) atmosphere = GetOrAdd<CoastalAtmosphereController>("System_Atmosphere");
            });

            TryInit("Atmosphere", () =>
            {
                if (atmosphere != null)
                {
                    atmosphere.Initialize(
                        sunLight,
                        worldBuilder != null ? worldBuilder.SkyMaterial : null,
                        worldBuilder != null ? worldBuilder.WaterMaterial : null,
                        worldBuilder != null ? worldBuilder.ArchMaterial : null,
                        worldBuilder != null ? worldBuilder.LighthouseBeacon : null);
                }
            });

            TryInit("PlayerAndCamera", () =>
            {
                if (player == null) player = FindAnyObjectByType<PlayerController>();
                if (player != null && mainCamera != null)
                {
                    player.Initialize(_input, mainCamera.transform, _audio, config);
                    _footCam = mainCamera.GetComponent<ThirdPersonCameraController>();
                    if (_footCam == null) _footCam = mainCamera.gameObject.AddComponent<ThirdPersonCameraController>();
                    _footCam.Initialize(player.transform, _input);
                    _footCam.SetActive(true);
                }
            });

            TryInit("HeroBoat", () =>
            {
                if (worldBuilder != null && worldBuilder.HeroBoat != null)
                {
                    worldBuilder.HeroBoat.Initialize(_input);
                    _sailCamYaw = worldBuilder.HeroBoat.transform.eulerAngles.y;
                }
            });

            TryInit("PlatformConfig", () =>
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;
                if (config != null)
                    AudioListener.volume = config.muteAudioOnStart ? 0f : config.masterVolume;
                if (arabicFont == null)
                    arabicFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            });

            TryInit("AdventureHUD", () =>
            {
                BuildAdventureHud();
                _hudBuilt = true;
            });
        }

        private void TryInit(string label, System.Action step)
        {
            try { step?.Invoke(); }
            catch (System.Exception ex)
            {
                string msg = $"{label}: {ex.GetType().Name} - {ex.Message}";
                _startupErrors.Add(msg);
                Debug.LogError($"[AdventureBootstrap] Startup step failed ({msg})\n{ex}");
            }
        }

        private void OnGUI()
        {
            if (_startupErrors.Count == 0 && _hudBuilt) return;
            GUI.color = new Color(0.95f, 0.25f, 0.25f, 1f);
            string summary = _startupErrors.Count > 0
                ? string.Join("\n", _startupErrors)
                : "Port Novara HUD failed to initialize (check logcat).";
            GUI.Box(new Rect(20, 20, Screen.width - 40, Mathf.Min(280, Screen.height - 40)), "Port Novara Startup Diagnostics\n" + summary);
        }

        private void Update()
        {
            if (player == null || _input == null) return;

            if (_sailing && _activeBoat != null)
            {
                SetPromptVisible(true, "نزول");
                if (_input.InteractPressed)
                    ExitBoat();
            }
            else
            {
                // Safety clamp: prevent player from falling into seabed and walking underneath beach/quay meshes!
                Vector3 pp = player.transform.position;
                if (pp.y < CoastalWorldMath.SeaLevel - 0.1f)
                {
                    player.transform.position = new Vector3(CoastalWorldMath.PlayerSpawnX, CoastalWorldMath.QuayY + 0.2f, CoastalWorldMath.PlayerSpawnZ);
                }

                BoatController nearest = BoatController.FindNearest(player.transform.position, 8.5f);
                SetPromptVisible(nearest != null, "ركوب القارب");
                if (nearest != null && _input.InteractPressed)
                    EnterBoat(nearest);
            }

            _uiTick -= Time.unscaledDeltaTime;
            if (_uiTick <= 0f)
            {
                _uiTick = 0.14f;
                RefreshHudReadouts();
            }
        }

        private void LateUpdate()
        {
            if (!_sailing || _activeBoat == null || mainCamera == null) return;

            Vector2 look = _input != null ? _input.LookDelta : Vector2.zero;
            _sailCamYaw += look.x * 0.25f;
            _sailCamPitch = CameraCollisionMath.ClampPitch(_sailCamPitch - look.y * 0.20f, 8f, 44f);

            Quaternion rot = Quaternion.Euler(_sailCamPitch, _sailCamYaw, 0f);
            Vector3 pivot = _activeBoat.transform.position + Vector3.up * 3.0f;
            Vector3 camPos = pivot + rot * (Vector3.back * 13.5f);
            camPos.y = Mathf.Max(CoastalWorldMath.SeaLevel + 2.2f, camPos.y);
            mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, camPos, Mathf.Clamp01(Time.deltaTime * 8f));
            mainCamera.transform.LookAt(pivot + Vector3.up * 0.6f);
        }

        private void EnterBoat(BoatController boat)
        {
            _activeBoat = boat;
            _sailing = true;
            _sailCamYaw = boat.transform.eulerAngles.y;
            boat.Initialize(_input);
            boat.SetPlayerInside(true);
            player.EnterVehicleSeat(boat.HelmSeatAnchor);
            _footCam?.SetActive(false);
            if (_onFootPanel != null) _onFootPanel.SetActive(false);
            if (_sailingPanel != null) _sailingPanel.SetActive(true);
        }

        private void ExitBoat()
        {
            if (_activeBoat == null) return;
            Vector3 exitPos = _activeBoat.ExitWorldPosition;
            _activeBoat.SetPlayerInside(false);
            player.ExitVehicleTo(exitPos, CoastalWorldMath.PlayerSpawnYawDeg);
            _sailing = false;
            _activeBoat = null;
            _footCam?.SetActive(true);
            if (_sailingPanel != null) _sailingPanel.SetActive(false);
            if (_onFootPanel != null) _onFootPanel.SetActive(true);
        }

        private void SetPromptVisible(bool visible, string labelAr)
        {
            if (_boatPromptBtn != null && _boatPromptBtn.activeSelf != visible)
                _boatPromptBtn.SetActive(visible);
            if (visible && _boatPromptText != null)
                _boatPromptText.text = ArabicTextShaper.Fix(labelAr);
        }

        private void RefreshHudReadouts()
        {
            if (atmosphere != null && _clockText != null)
            {
                int hh = Mathf.FloorToInt(atmosphere.HourOfDay);
                int mm = Mathf.FloorToInt((atmosphere.HourOfDay - hh) * 60f);
                _clockText.text = $"{hh:00}:{mm:00}";
            }
            if (_sailing && _activeBoat != null && _knotText != null)
                _knotText.text = $"{Mathf.RoundToInt(_activeBoat.SpeedKnots)} kt";
            if (_showPerf && _perf != null && _perfText != null)
            {
                _perfText.text = $"FPS: {_perf.Fps:F0} ({_perf.FrameTimeMs:F1}ms) | DC: {_perf.DrawCalls} | Tris: {_perf.Triangles / 1000f:F0}k";
            }
            if (_mapPlayerDot != null && player != null)
                _mapPlayerDot.anchoredPosition = WorldToMap(player.transform.position.x, player.transform.position.z);
            if (_mapBoatDot != null && worldBuilder != null && worldBuilder.HeroBoat != null)
                _mapBoatDot.anchoredPosition = WorldToMap(worldBuilder.HeroBoat.transform.position.x, worldBuilder.HeroBoat.transform.position.z);
        }

        private static Vector2 WorldToMap(float wx, float wz)
        {
            // Focused coastal cove + 3 offshore islands [-190..190, -190..160]
            float nx = Mathf.Clamp((wx) / 185f, -1f, 1f);
            float nz = Mathf.Clamp((wz + 15f) / 175f, -1f, 1f);
            return new Vector2(nx * 68f, nz * 68f);
        }

        private void BuildAdventureHud()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            var canvasGo = new GameObject("PortNovaraAdventureHUD");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform root = canvasGo.GetComponent<RectTransform>();

            // Fullscreen invisible touch-look drag pad behind buttons
            var lookPad = MakePanel("TouchLookPad", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            lookPad.gameObject.AddComponent<TouchLookDragZone>().Bind(_input);

            // Top-left stylized coastal minimap (padded clear of Android status bar/notch)
            var map = MakePanel("CoastalMinimap", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -54), new Vector2(154, 154), new Color(0.05f, 0.16f, 0.30f, 0.86f));
            map.pivot = new Vector2(0, 1);
            MakePanel("MapLandMain", map, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToMap(0f, 70f), new Vector2(132f, 60f), new Color(0.30f, 0.54f, 0.28f, 0.90f));
            MakePanel("MapTown", map, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToMap(0f, 45f), new Vector2(56f, 40f), new Color(0.76f, 0.62f, 0.48f, 0.92f));
            MakeCircle("MapPineIsle", map, WorldToMap(18f, -122f), new Vector2(18f, 18f), new Color(0.30f, 0.58f, 0.30f, 0.92f));
            MakeCircle("MapReefIsle", map, WorldToMap(122f, -138f), new Vector2(15f, 15f), new Color(0.62f, 0.56f, 0.46f, 0.92f));
            MakeCircle("MapAtollIsle", map, WorldToMap(-104f, -136f), new Vector2(15f, 15f), new Color(0.80f, 0.70f, 0.50f, 0.92f));
            MakeCircle("MapLighthouse", map, WorldToMap(112f, -26f), new Vector2(8f, 8f), new Color(0.95f, 0.28f, 0.24f, 1f));
            _mapBoatDot = MakeCircle("BoatDot", map, Vector2.zero, new Vector2(10f, 10f), new Color(1.0f, 0.86f, 0.28f, 1f));
            _mapPlayerDot = MakeCircle("PlayerDot", map, Vector2.zero, new Vector2(9f, 9f), new Color(0.24f, 0.95f, 1.0f, 1f));

            // Top-center compact FPS readout
            var perfBox = MakePanel("PerfBox", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -54), new Vector2(440, 42), new Color(0.04f, 0.08f, 0.14f, 0.64f));
            perfBox.pivot = new Vector2(0.5f, 1);
            _perfText = MakeText("PerfText", perfBox, "FPS: --", 16, new Vector2(0.5f, 0.5f), new Vector2(420, 36), new Color(0.88f, 0.98f, 0.90f), TextAnchor.MiddleCenter);

            // Top-right clock + quick Settings button (padded clear of Android status clock!)
            var clockBox = MakePanel("ClockBox", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-42, -54), new Vector2(138, 54), new Color(0.05f, 0.12f, 0.22f, 0.84f));
            clockBox.pivot = new Vector2(1, 1);
            _clockText = MakeText("ClockText", clockBox, "13:30", 24, new Vector2(0.5f, 0.5f), new Vector2(124, 42), Color.white, TextAnchor.MiddleCenter);

            var setBtn = MakeButton("SettingsBtn", root, "الوقت والجو", new Vector2(1, 1), new Vector2(-194, -54), new Vector2(168, 54),
                () => { if (_settingsPanel != null) _settingsPanel.SetActive(!_settingsPanel.activeSelf); });
            setBtn.GetComponent<RectTransform>().pivot = new Vector2(1, 1);

            // Context-aware Boat Boarding / Exit button
            var promptBtn = MakeButton("BoatPromptBtn", root, "ركوب القارب", new Vector2(1, 0.44f), new Vector2(-24, 0), new Vector2(190, 72),
                () => _input?.TriggerVirtualInteract());
            promptBtn.GetComponent<RectTransform>().pivot = new Vector2(1, 0.5f);
            _boatPromptBtn = promptBtn.gameObject;
            _boatPromptText = promptBtn.GetComponentInChildren<Text>();
            _boatPromptBtn.SetActive(false);

            // On-Foot Controls
            _onFootPanel = MakePanel("OnFootPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0)).gameObject;
            var footRect = _onFootPanel.GetComponent<RectTransform>();
            var joyBg = MakeCircle("VirtualJoystick", footRect, new Vector2(0, 0), new Vector2(210, 210), new Color(1, 1, 1, 0.16f));
            joyBg.anchorMin = joyBg.anchorMax = Vector2.zero;
            joyBg.anchoredPosition = new Vector2(165, 165);
            var joyKnob = MakeCircle("JoystickKnob", joyBg, Vector2.zero, new Vector2(88, 88), new Color(0.24f, 0.80f, 0.98f, 0.72f));
            joyBg.gameObject.AddComponent<VirtualJoystickWidget>().Bind(_input, joyKnob, 76f);

            MakeHoldButton("JumpBtn", footRect, "قفز", new Vector2(1, 0), new Vector2(-115, 150), new Vector2(142, 96),
                down => { if (down) _input?.TriggerVirtualJump(); });
            MakeHoldButton("SprintBtn", footRect, "جري", new Vector2(1, 0), new Vector2(-278, 120), new Vector2(142, 96),
                down => _input?.SetVirtualSprint(down));

            // Sailing Controls
            _sailingPanel = MakePanel("SailingPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0)).gameObject;
            var sailRect = _sailingPanel.GetComponent<RectTransform>();
            MakeHoldButton("SailLeft", sailRect, "◀", new Vector2(0, 0), new Vector2(132, 132), new Vector2(150, 126),
                down => _input?.SetVirtualSteer(down ? -1f : 0f));
            MakeHoldButton("SailRight", sailRect, "▶", new Vector2(0, 0), new Vector2(304, 132), new Vector2(150, 126),
                down => _input?.SetVirtualSteer(down ? 1f : 0f));
            MakeHoldButton("SailFwd", sailRect, "إبحار", new Vector2(1, 0), new Vector2(-118, 138), new Vector2(152, 138),
                down => _input?.SetVirtualGas(down ? 1f : 0f));
            MakeHoldButton("SailRev", sailRect, "تراجع", new Vector2(1, 0), new Vector2(-286, 120), new Vector2(142, 108),
                down => _input?.SetVirtualBrake(down ? 1f : 0f));
            var ktBox = MakePanel("KnotBox", sailRect, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 240), new Vector2(154, 72), new Color(0.05f, 0.14f, 0.24f, 0.84f));
            ktBox.pivot = new Vector2(1, 0);
            _knotText = MakeText("KnotText", ktBox, "0 kt", 28, new Vector2(0.5f, 0.5f), new Vector2(140, 56), new Color(0.95f, 0.98f, 1f), TextAnchor.MiddleCenter);
            _sailingPanel.SetActive(false);

            // Time-of-day drawer (Dawn / Day / Sunset / Cobalt Night!)
            _settingsPanel = MakePanel("AtmoPanel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540, 310), new Color(0.05f, 0.10f, 0.18f, 0.92f)).gameObject;
            var sRect = _settingsPanel.GetComponent<RectTransform>();
            MakeText("AtmoTitle", sRect, "أجواء بورت نوفارا", 28, new Vector2(0.5f, 0.82f), new Vector2(460, 48), Color.white, TextAnchor.MiddleCenter);
            MakeButton("BtnDawn", sRect, "فجر", new Vector2(0.20f, 0.48f), Vector2.zero, new Vector2(118, 62), () => atmosphere?.SetPreset(CoastalAtmospherePreset.Dawn));
            MakeButton("BtnDay", sRect, "نهار", new Vector2(0.40f, 0.48f), Vector2.zero, new Vector2(118, 62), () => atmosphere?.SetPreset(CoastalAtmospherePreset.Day));
            MakeButton("BtnSun", sRect, "غروب", new Vector2(0.60f, 0.48f), Vector2.zero, new Vector2(118, 62), () => atmosphere?.SetPreset(CoastalAtmospherePreset.Sunset));
            MakeButton("BtnNight", sRect, "ليل", new Vector2(0.80f, 0.48f), Vector2.zero, new Vector2(118, 62), () => atmosphere?.SetPreset(CoastalAtmospherePreset.Night));
            MakeButton("BtnPerf", sRect, "إخفاء / إظهار عداد FPS", new Vector2(0.5f, 0.18f), Vector2.zero, new Vector2(360, 54),
                () => { _showPerf = !_showPerf; perfBox.gameObject.SetActive(_showPerf); });
            _settingsPanel.SetActive(false);
        }

        private Material UiMat()
        {
            if (_uiMat != null) return _uiMat;
            Shader s = Shader.Find("UI/Default") ?? Shader.Find("Sprites/Default");
            if (s != null) _uiMat = new Material(s) { name = "Mat_Adventure_UI" };
            return _uiMat;
        }

        private Sprite CircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var px = new Color32[sz * sz];
            float h = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - h) / h, dy = (y - h) / h;
                    byte a = (byte)(Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * 14f) * 255f);
                    px[y * sz + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
            return _circleSprite;
        }

        private RectTransform MakeCircle(string name, RectTransform parent, Vector2 pos, Vector2 size, Color col)
        {
            var rt = MakePanel(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, col);
            var img = rt.GetComponent<Image>();
            if (img != null) img.sprite = CircleSprite();
            return rt;
        }

        private RectTransform MakePanel(string name, RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = col;
            Material m = UiMat();
            if (m != null) img.material = m;
            img.raycastTarget = col.a > 0f || name == "TouchLookPad" || name == "VirtualJoystick";
            return rt;
        }

        private Text MakeText(string name, RectTransform parent, string raw, int size, Vector2 anchor, Vector2 dims, Color col, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = Vector2.zero; rt.sizeDelta = dims;
            var t = go.AddComponent<Text>();
            t.font = arabicFont; t.fontSize = size; t.color = col; t.alignment = align;
            t.verticalOverflow = VerticalWrapMode.Overflow; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            Material m = UiMat();
            if (m != null) t.material = m;
            t.text = ArabicTextShaper.Fix(raw);
            return t;
        }

        private Button MakeButton(string name, RectTransform parent, string labelAr, Vector2 anchor, Vector2 offset, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var rt = MakePanel(name, parent, anchor, anchor, offset, size, new Color(0.10f, 0.22f, 0.36f, 0.88f));
            var b = rt.gameObject.AddComponent<Button>();
            b.onClick.AddListener(onClick);
            MakeText("Label", rt, labelAr, 23, new Vector2(0.5f, 0.5f), size, Color.white, TextAnchor.MiddleCenter);
            return b;
        }

        private void MakeHoldButton(string name, RectTransform parent, string labelAr, Vector2 anchor, Vector2 offset, Vector2 size, System.Action<bool> cb)
        {
            var rt = MakePanel(name, parent, anchor, anchor, offset, size, new Color(0.12f, 0.26f, 0.40f, 0.82f));
            rt.gameObject.AddComponent<HoldButtonTrigger>().Bind(cb);
            MakeText("Label", rt, labelAr, 25, new Vector2(0.5f, 0.5f), size, Color.white, TextAnchor.MiddleCenter);
        }

        private T GetOrAdd<T>(string childName) where T : Component
        {
            T existing = GetComponentInChildren<T>();
            if (existing != null) return existing;
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}
