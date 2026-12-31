using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Novara.Core;
using Novara.Lighting;
using Novara.Performance;
using Novara.Player;
using Novara.Simulation;
using Novara.Vehicles;

namespace Novara.UI
{
    public sealed class MobileHUD : MonoBehaviour
    {
        [SerializeField] private Font arabicFont;

        private InputController _input;
        private PlayerController _player;
        private VehicleController _heroVehicle;
        private VehicleCamera _vehicleCam;
        private LightingManager _lighting;
        private QualitySettingsManager _quality;
        private PerformanceMonitor _perf;

        private GameObject _onFootPanel;
        private GameObject _drivingPanel;
        private GameObject _settingsPanel;
        private GameObject _perfPanel;
        private Text _speedText;
        private Text _gearText;
        private Text _clockText;
        private Text _cashText;
        private Text _wantedText;
        private Text _perfText;
        private RectTransform _minimapPlayerDot;
        private RectTransform _minimapCarDot;
        private Text _enterExitLabel;
        private GameObject _enterExitBtnObj;
        private bool _lastPromptShow;
        private bool _lastPromptDriving;
        private float _uiTick;
        private bool _showPerf = true;
        private bool _slice500mMode;

        public void ConfigureMinimapMode(bool slice500m) => _slice500mMode = slice500m;

        public void SetActiveVehicle(VehicleController vehicle) => _heroVehicle = vehicle;

        public void SetInteractPrompt(bool show, bool driving)
        {
            bool visible = show || driving;
            if (_enterExitBtnObj != null && _enterExitBtnObj.activeSelf != visible)
                _enterExitBtnObj.SetActive(visible);
            if (_enterExitLabel != null && (driving != _lastPromptDriving || show != _lastPromptShow))
                _enterExitLabel.text = ArabicTextShaper.Fix(driving ? "نزول" : "ركوب");
            _lastPromptShow = show;
            _lastPromptDriving = driving;
        }

        public void Initialize(InputController input, PlayerController player, VehicleController heroVehicle,
            VehicleCamera vehicleCam, LightingManager lighting, QualitySettingsManager quality,
            PerformanceMonitor perf, Font fontOverride = null, string startupErrorBanner = null)
        {
            _input = input;
            _player = player;
            _heroVehicle = heroVehicle;
            _vehicleCam = vehicleCam;
            _lighting = lighting;
            _quality = quality;
            _perf = perf;
            if (fontOverride != null) arabicFont = fontOverride;
            if (arabicFont == null) arabicFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            EnsureEventSystem();
            BuildCanvasHierarchy();
            if (!string.IsNullOrEmpty(startupErrorBanner))
            {
                var canvasRect = GetComponentInChildren<Canvas>()?.GetComponent<RectTransform>();
                if (canvasRect != null)
                {
                    var errBox = CreatePanel("StartupErrorBanner", canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                        new Vector2(0f, 16f), new Vector2(1100f, 96f), new Color(0.55f, 0.06f, 0.06f, 0.90f));
                    errBox.pivot = new Vector2(0.5f, 0f);
                    var errTxt = CreateText("StartupErrorText", errBox, startupErrorBanner, 18,
                        new Vector2(0.5f, 0.5f), new Vector2(1060f, 84f), Color.white, TextAnchor.MiddleLeft);
                    errTxt.text = startupErrorBanner;
                }
            }
            GameState.OnVehicleModeChanged += HandleModeChanged;
            HandleModeChanged(GameState.IsDriving);
        }

        private void OnDestroy()
        {
            GameState.OnVehicleModeChanged -= HandleModeChanged;
        }

        private void HandleModeChanged(bool driving)
        {
            if (_onFootPanel != null) _onFootPanel.SetActive(!driving);
            if (_drivingPanel != null) _drivingPanel.SetActive(driving);
            SetInteractPrompt(driving, driving);
        }

        private void Update()
        {
            _uiTick -= Time.unscaledDeltaTime;
            if (_uiTick > 0f) return;
            _uiTick = 0.12f;

            if (_lighting != null && _clockText != null)
            {
                int hh = Mathf.FloorToInt(_lighting.HourOfDay);
                int mm = Mathf.FloorToInt((_lighting.HourOfDay - hh) * 60f);
                _clockText.text = $"{hh:00}:{mm:00}";
            }

            if (_cashText != null)
                _cashText.text = $"${GameState.Cash:N0}";

            if (_wantedText != null)
            {
                string stars = new string('★', GameState.WantedStars) + new string('☆', 5 - GameState.WantedStars);
                _wantedText.text = stars;
            }

            if (GameState.IsDriving && _heroVehicle != null)
            {
                if (_speedText != null) _speedText.text = $"{Mathf.RoundToInt(_heroVehicle.SpeedKmh)}";
                if (_gearText != null) _gearText.text = $"D{_heroVehicle.CurrentGear}";
            }

            UpdateMinimapDots();

            if (_showPerf && _perf != null && _perfText != null)
            {
                string tier = _quality != null ? _quality.ActiveProfile.Tier.ToString() : "Perf";
                _perfText.text =
                    $"FPS: {_perf.Fps:F0} ({_perf.FrameTimeMs:F1}ms) [{tier}] | DC: {_perf.DrawCalls}\n" +
                    $"Tris: {_perf.Triangles / 1000f:F0}k | RAM: {_perf.MemoryMb:F0}MB | AI: {_perf.ActiveTraffic}C/{_perf.ActivePedestrians}P";
            }
        }

        private Vector2 WorldToMinimap(float wx, float wz)
        {
            if (_slice500mMode)
            {
                // X[-100..400], Z[-100..400] -> [-66..66] inside 156x156 frame
                float nx = Mathf.Clamp01((wx + 100f) / 500f) * 2f - 1f;
                float nz = Mathf.Clamp01((wz + 100f) / 500f) * 2f - 1f;
                return new Vector2(nx * 66f, nz * 66f);
            }
            const float halfWorld = 75f;
            const float mapRadius = 56f;
            return new Vector2(
                Mathf.Clamp(wx / halfWorld, -1f, 1f) * mapRadius,
                Mathf.Clamp(wz / halfWorld, -1f, 1f) * mapRadius);
        }

        private void UpdateMinimapDots()
        {
            if (_minimapPlayerDot != null && _player != null)
            {
                Vector3 p = _player.transform.position;
                _minimapPlayerDot.anchoredPosition = WorldToMinimap(p.x, p.z);
            }
            if (_minimapCarDot != null && _heroVehicle != null)
            {
                Vector3 c = _heroVehicle.transform.position;
                _minimapCarDot.anchoredPosition = WorldToMinimap(c.x, c.z);
            }
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildCanvasHierarchy()
        {
            var canvasGo = new GameObject("NovaraMobileHUDCanvas");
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

            // Touch look drag area spanning full background behind buttons
            var lookPad = CreatePanel("TouchLookPad", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            lookPad.gameObject.AddComponent<TouchLookDragZone>().Bind(_input);

            // Top-left: Real Minimap (160x160)
            var mapFrame = CreatePanel("MinimapFrame", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(160, 160), new Color(0.06f, 0.09f, 0.14f, 0.86f));
            mapFrame.pivot = new Vector2(0, 1);
            if (_slice500mMode)
            {
                // Green Plaza & Pocket Park
                CreatePanel("MapPlaza", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToMinimap(-43f, 42f), new Vector2(24f, 20f), new Color(0.24f, 0.56f, 0.42f, 0.72f));
                CreatePanel("MapPark", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToMinimap(356f, 175f), new Vector2(18f, 28f), new Color(0.20f, 0.62f, 0.34f, 0.72f));
                // 5 real roads (Grand Central Blvd, Local Z=245, Downtown West, Civic Divider, Local X=305)
                CreatePanel("MapBlvd", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToMinimap(150f, 100f), new Vector2(132f, 6f), new Color(0.45f, 0.50f, 0.58f, 0.95f));
                CreatePanel("MapLocZ", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToMinimap(150f, 245f), new Vector2(132f, 3.5f), new Color(0.40f, 0.45f, 0.52f, 0.92f));
                CreatePanel("MapDTW", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToMinimap(18f, 150f), new Vector2(4f, 132f), new Color(0.42f, 0.47f, 0.54f, 0.95f));
                CreatePanel("MapCivic", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToMinimap(200f, 150f), new Vector2(5f, 132f), new Color(0.42f, 0.47f, 0.54f, 0.95f));
                CreatePanel("MapLocX", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToMinimap(305f, 150f), new Vector2(3.5f, 132f), new Color(0.40f, 0.45f, 0.52f, 0.92f));
                // Roundabout & Novara Spire landmark pin
                CreateCirclePanel("MapRoundabout", mapFrame, new Vector2(0.5f, 0.5f), WorldToMinimap(200f, 100f), new Vector2(13f, 13f), new Color(0.55f, 0.62f, 0.70f, 0.95f));
                CreateCirclePanel("MapSpire", mapFrame, new Vector2(0.5f, 0.5f), WorldToMinimap(69f, 298f), new Vector2(8f, 8f), new Color(0.95f, 0.25f, 0.25f, 1f));
            }
            else
            {
                CreatePanel("MapRoadEW", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 6), new Color(0.36f, 0.40f, 0.46f, 0.9f));
                CreatePanel("MapRoadNS", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 98), new Color(0.36f, 0.40f, 0.46f, 0.9f));
            }
            _minimapCarDot = CreateCirclePanel("CarDot", mapFrame, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10), new Color(0.98f, 0.78f, 0.22f, 1f));
            _minimapPlayerDot = CreateCirclePanel("PlayerDot", mapFrame, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9), new Color(0.24f, 0.90f, 1.0f, 1f));

            // Top-right: Clock, Money, Wanted Stars, Settings Button
            var status = CreatePanel("StatusBar", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(280, 118), new Color(0.06f, 0.09f, 0.14f, 0.80f));
            status.pivot = new Vector2(1, 1);
            _clockText = CreateText("ClockText", status, "12:30", 24, new Vector2(0.5f, 0.78f), new Vector2(250, 34), Color.white, TextAnchor.MiddleRight);
            _cashText = CreateText("CashText", status, "$25,000", 23, new Vector2(0.5f, 0.48f), new Vector2(250, 34), new Color(0.45f, 0.95f, 0.58f), TextAnchor.MiddleRight);
            _wantedText = CreateText("WantedText", status, "☆☆☆☆☆", 20, new Vector2(0.5f, 0.18f), new Vector2(250, 30), new Color(0.98f, 0.82f, 0.28f), TextAnchor.MiddleRight);

            var settingsBtn = CreateActionButton("SettingsBtn", root, "إعدادات", new Vector2(1, 1), new Vector2(-320, -20), new Vector2(142, 62),
                () => { if (_settingsPanel != null) _settingsPanel.SetActive(!_settingsPanel.activeSelf); });
            settingsBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

            // Top-center: Slim 2-line Performance Overlay (leaves skyline & towers unobstructed!)
            _perfPanel = CreatePanel("PerfOverlay", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(520, 62), new Color(0.03f, 0.05f, 0.08f, 0.68f)).gameObject;
            _perfPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1);
            _perfText = CreateText("PerfText", _perfPanel.GetComponent<RectTransform>(), "FPS: --", 16, new Vector2(0.5f, 0.5f), new Vector2(500, 56), new Color(0.86f, 0.96f, 0.88f), TextAnchor.MiddleCenter);

            // Enter / Exit Vehicle button (right middle, context-aware when near any drivable car)
            var enterBtn = CreateActionButton("EnterExitBtn", root, "ركوب", new Vector2(1, 0.44f), new Vector2(-24, 0), new Vector2(148, 68),
                () => _input?.TriggerVirtualInteract());
            enterBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            _enterExitBtnObj = enterBtn.gameObject;
            _enterExitLabel = enterBtn.GetComponentInChildren<Text>();
            _enterExitBtnObj.SetActive(false);

            // On-Foot Controls (Circular left virtual joystick + Right Sprint & Jump)
            _onFootPanel = CreatePanel("OnFootPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0)).gameObject;
            var onFootRect = _onFootPanel.GetComponent<RectTransform>();
            var joyBg = CreateCirclePanel("VirtualJoystick", onFootRect, new Vector2(0, 0), new Vector2(165, 165), new Vector2(210, 210), new Color(1, 1, 1, 0.16f));
            var joyKnob = CreateCirclePanel("JoystickKnob", joyBg, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88, 88), new Color(0.24f, 0.78f, 0.98f, 0.68f));
            joyBg.gameObject.AddComponent<VirtualJoystickWidget>().Bind(_input, joyKnob, 76f);

            CreateHoldButton("JumpBtn", onFootRect, "قفز", new Vector2(1, 0), new Vector2(-115, 150), new Vector2(142, 96),
                down => { if (down) _input?.TriggerVirtualJump(); });
            CreateHoldButton("SprintBtn", onFootRect, "جري", new Vector2(1, 0), new Vector2(-278, 120), new Vector2(142, 96),
                down => _input?.SetVirtualSprint(down));

            // Driving Controls (Larger steer arrows + Clear pedals + Unobstructed Speedometer right above pedals!)
            _drivingPanel = CreatePanel("DrivingPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0)).gameObject;
            var drvRect = _drivingPanel.GetComponent<RectTransform>();
            CreateHoldButton("SteerLeft", drvRect, "◀", new Vector2(0, 0), new Vector2(132, 132), new Vector2(150, 126),
                down => _input?.SetVirtualSteer(down ? -1f : 0f));
            CreateHoldButton("SteerRight", drvRect, "▶", new Vector2(0, 0), new Vector2(304, 132), new Vector2(150, 126),
                down => _input?.SetVirtualSteer(down ? 1f : 0f));

            CreateHoldButton("GasPedal", drvRect, "انطلاق", new Vector2(1, 0), new Vector2(-108, 138), new Vector2(136, 146),
                down => _input?.SetVirtualGas(down ? 1f : 0f));
            CreateHoldButton("BrakePedal", drvRect, "فرامل", new Vector2(1, 0), new Vector2(-264, 118), new Vector2(134, 112),
                down => _input?.SetVirtualBrake(down ? 1f : 0f));
            CreateHoldButton("HandbrakeBtn", drvRect, "يدوي", new Vector2(1, 0), new Vector2(-412, 102), new Vector2(118, 86),
                down => _input?.SetVirtualHandbrake(down));
            var camBtn = CreateActionButton("CamModeBtn", drvRect, "كاميرا", new Vector2(1, 0.56f), new Vector2(-24, 0), new Vector2(146, 64),
                () => _vehicleCam?.CycleMode());
            camBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

            // Speedometer placed cleanly above Gas pedal (leaves car rear bumper, wheels & shadow 100% visible!)
            var speedBox = CreatePanel("Speedometer", drvRect, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 240), new Vector2(174, 96), new Color(0.06f, 0.09f, 0.14f, 0.86f));
            speedBox.pivot = new Vector2(1f, 0f);
            _speedText = CreateText("SpeedText", speedBox, "0", 38, new Vector2(0.5f, 0.64f), new Vector2(154, 48), new Color(0.95f, 0.98f, 1f), TextAnchor.MiddleCenter);
            _gearText = CreateText("GearText", speedBox, "D1", 20, new Vector2(0.5f, 0.24f), new Vector2(154, 28), new Color(0.32f, 0.86f, 1f), TextAnchor.MiddleCenter);
            _drivingPanel.SetActive(false);

            // Settings Drawer (hidden by default)
            _settingsPanel = CreatePanel("SettingsPanel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 460), new Color(0.05f, 0.08f, 0.13f, 0.94f)).gameObject;
            var sRect = _settingsPanel.GetComponent<RectTransform>();
            CreateText("SettingsTitle", sRect, "إعدادات الأداء والوقت", 28, new Vector2(0.5f, 0.90f), new Vector2(500, 48), Color.white, TextAnchor.MiddleCenter);
            CreateActionButton("QPerf", sRect, "أداء (Performance)", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(400, 58), () => _quality?.ApplyTier(QualityTier.Performance));
            CreateActionButton("QBal", sRect, "متوازن (Balanced)", new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(400, 58), () => _quality?.ApplyTier(QualityTier.Balanced));
            CreateActionButton("QHigh", sRect, "جودة عالية (Quality)", new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(400, 58), () => _quality?.ApplyTier(QualityTier.Quality));

            CreateActionButton("TDay", sRect, "نهار", new Vector2(0.22f, 0.27f), Vector2.zero, new Vector2(140, 54), () => _lighting?.SetTimePreset(TimeOfDayPreset.Day));
            CreateActionButton("TSun", sRect, "غروب", new Vector2(0.50f, 0.27f), Vector2.zero, new Vector2(140, 54), () => _lighting?.SetTimePreset(TimeOfDayPreset.Sunset));
            CreateActionButton("TNight", sRect, "ليل", new Vector2(0.78f, 0.27f), Vector2.zero, new Vector2(140, 54), () => _lighting?.SetTimePreset(TimeOfDayPreset.Night));

            CreateActionButton("TogglePerf", sRect, "إخفاء / إظهار عداد الأداء", new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(400, 54),
                () => { _showPerf = !_showPerf; if (_perfPanel != null) _perfPanel.SetActive(_showPerf); });
            _settingsPanel.SetActive(false);
        }

        private Material _uiSafeMaterial;
        private Sprite _circleSprite;

        private Material GetSafeUiMaterial()
        {
            if (_uiSafeMaterial != null) return _uiSafeMaterial;
            Shader s = Shader.Find("UI/Default");
            if (s == null) s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s != null) _uiSafeMaterial = new Material(s) { name = "Mat_Novara_UISafe" };
            return _uiSafeMaterial;
        }

        private Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01((1f - d) * 14f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _circleSprite;
        }

        private RectTransform CreateCirclePanel(string name, RectTransform parent, Vector2 anchor,
            Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            var rt = CreatePanel(name, parent, anchor, anchor, anchoredPos, size, bgColor);
            var img = rt.GetComponent<Image>();
            if (img != null) img.sprite = GetCircleSprite();
            return rt;
        }

        private RectTransform CreatePanel(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            Material safeMat = GetSafeUiMaterial();
            if (safeMat != null) img.material = safeMat;
            img.raycastTarget = bgColor.a > 0f || name == "TouchLookPad" || name == "VirtualJoystick";
            return rt;
        }

        private Text CreateText(string name, RectTransform parent, string rawText, int fontSize,
            Vector2 anchor, Vector2 size, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            var txt = go.AddComponent<Text>();
            txt.font = arabicFont;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            // Prevent tall Arabic font line-height (IBMPlexSansArabic ~1.75x) from hiding whole lines via Truncate
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.raycastTarget = false;
            Material safeMat = GetSafeUiMaterial();
            if (safeMat != null) txt.material = safeMat;
            txt.text = ArabicTextShaper.Fix(rawText);
            return txt;
        }

        private Button CreateActionButton(string name, RectTransform parent, string labelAr, Vector2 anchor,
            Vector2 offset, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var rt = CreatePanel(name, parent, anchor, anchor, offset, size, new Color(0.11f, 0.19f, 0.30f, 0.88f));
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText("Label", rt, labelAr, 24, new Vector2(0.5f, 0.5f), size, Color.white, TextAnchor.MiddleCenter);
            return btn;
        }

        private void CreateHoldButton(string name, RectTransform parent, string labelAr, Vector2 anchor,
            Vector2 offset, Vector2 size, System.Action<bool> onHoldChanged)
        {
            var rt = CreatePanel(name, parent, anchor, anchor, offset, size, new Color(0.14f, 0.24f, 0.36f, 0.80f));
            rt.gameObject.AddComponent<HoldButtonTrigger>().Bind(onHoldChanged);
            CreateText("Label", rt, labelAr, 25, new Vector2(0.5f, 0.5f), size, Color.white, TextAnchor.MiddleCenter);
        }
    }

    public sealed class VirtualJoystickWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private InputController _input;
        private RectTransform _knob;
        private RectTransform _bg;
        private float _radius;

        public void Bind(InputController input, RectTransform knob, float radius)
        {
            _input = input;
            _knob = knob;
            _bg = GetComponent<RectTransform>();
            _radius = radius;
        }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (_bg == null || _knob == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_bg, eventData.position, eventData.pressEventCamera, out Vector2 local);
            Vector2 clamped = Vector2.ClampMagnitude(local, _radius);
            _knob.anchoredPosition = clamped;
            _input?.SetVirtualMove(clamped / _radius);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_knob != null) _knob.anchoredPosition = Vector2.zero;
            _input?.SetVirtualMove(Vector2.zero);
        }
    }

    public sealed class HoldButtonTrigger : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private System.Action<bool> _callback;
        public void Bind(System.Action<bool> cb) => _callback = cb;
        public void OnPointerDown(PointerEventData eventData) => _callback?.Invoke(true);
        public void OnPointerUp(PointerEventData eventData) => _callback?.Invoke(false);
        public void OnPointerExit(PointerEventData eventData) => _callback?.Invoke(false);
    }

    public sealed class TouchLookDragZone : MonoBehaviour, IDragHandler
    {
        private InputController _input;
        public void Bind(InputController input) => _input = input;
        public void OnDrag(PointerEventData eventData) => _input?.AddVirtualLookDelta(eventData.delta * 0.45f);
    }
}
