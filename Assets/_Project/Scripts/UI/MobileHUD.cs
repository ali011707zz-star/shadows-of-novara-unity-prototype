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
        private CityLayoutData _layout;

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
        private Text _districtText;
        private Text _waypointDistText;
        private RectTransform _minimapPlayerDot;
        private RectTransform _minimapCarDot;
        private RectTransform _minimapWaypointDot;
        private Text _enterExitLabel;

        private bool _hasWaypoint;
        private Vector2 _waypointWorldXZ;
        private DistrictId _lastDistrict = DistrictId.Perimeter;
        private float _uiTick;
        private bool _showPerf = true;

        private const float MinimapHalfWorld = CityLayoutData.WorldHalfExtent;
        private const float MinimapSizePx = 196f;

        public void Initialize(InputController input, PlayerController player, VehicleController heroVehicle,
            VehicleCamera vehicleCam, LightingManager lighting, QualitySettingsManager quality,
            PerformanceMonitor perf, Font fontOverride = null, CityLayoutData layout = null)
        {
            _input = input;
            _player = player;
            _heroVehicle = heroVehicle;
            _vehicleCam = vehicleCam;
            _lighting = lighting;
            _quality = quality;
            _perf = perf;
            _layout = layout ?? new CityLayoutData();

            if (fontOverride != null) arabicFont = fontOverride;
            if (arabicFont == null) arabicFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            EnsureEventSystem();
            BuildCanvasHierarchy();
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
            if (_enterExitLabel != null)
                _enterExitLabel.text = ArabicTextShaper.Fix(driving ? "نزول" : "ركوب");
        }

        public void SetWaypointWorld(Vector2 worldXZ)
        {
            _hasWaypoint = true;
            _waypointWorldXZ = new Vector2(
                Mathf.Clamp(worldXZ.x, -MinimapHalfWorld, MinimapHalfWorld),
                Mathf.Clamp(worldXZ.y, -MinimapHalfWorld, MinimapHalfWorld));
            if (_minimapWaypointDot != null)
            {
                _minimapWaypointDot.gameObject.SetActive(true);
                float mapR = MinimapSizePx * 0.46f;
                _minimapWaypointDot.anchoredPosition = new Vector2(
                    Mathf.Clamp(_waypointWorldXZ.x / MinimapHalfWorld, -1f, 1f) * mapR,
                    Mathf.Clamp(_waypointWorldXZ.y / MinimapHalfWorld, -1f, 1f) * mapR);
            }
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

            UpdateMinimapAndDistrict();

            if (_showPerf && _perf != null && _perfText != null)
            {
                string tier = _quality != null ? _quality.ActiveProfile.Tier.ToString() : "Perf";
                _perfText.text =
                    $"FPS: {_perf.Fps:F0}  ({_perf.FrameTimeMs:F1} ms)  [{tier}]\n" +
                    $"DC: {_perf.DrawCalls} | Batches: {_perf.Batches} | Tris: {_perf.Triangles / 1000f:F1}k\n" +
                    $"RAM: {_perf.MemoryMb:F1} MB | Lights: {_perf.ActiveLights} | AI: {_perf.ActiveTraffic}C/{_perf.ActivePedestrians}P";
            }
        }

        private void UpdateMinimapAndDistrict()
        {
            float mapRadius = MinimapSizePx * 0.46f;
            Transform activeActor = (GameState.IsDriving && _heroVehicle != null)
                ? _heroVehicle.transform
                : (_player != null ? _player.transform : null);

            if (activeActor != null)
            {
                Vector3 p = activeActor.position;
                if (_minimapPlayerDot != null)
                {
                    _minimapPlayerDot.anchoredPosition = new Vector2(
                        Mathf.Clamp(p.x / MinimapHalfWorld, -1f, 1f) * mapRadius,
                        Mathf.Clamp(p.z / MinimapHalfWorld, -1f, 1f) * mapRadius);
                    // Rotate directional arrow to match actor heading
                    _minimapPlayerDot.localRotation = Quaternion.Euler(0f, 0f, -activeActor.eulerAngles.y);
                }

                DistrictId dist = CityLayoutData.GetDistrictAt(p.x, p.z);
                if (dist != _lastDistrict && _districtText != null)
                {
                    _lastDistrict = dist;
                    _districtText.text = ArabicTextShaper.Fix(CityLayoutData.GetDistrictArabicName(dist));
                }

                if (_hasWaypoint && _waypointDistText != null)
                {
                    float d = Vector2.Distance(new Vector2(p.x, p.z), _waypointWorldXZ);
                    if (d < 16f)
                    {
                        _hasWaypoint = false;
                        if (_minimapWaypointDot != null) _minimapWaypointDot.gameObject.SetActive(false);
                        _waypointDistText.text = ArabicTextShaper.Fix("اضغط الخريطة لتحديد وجهة");
                    }
                    else
                    {
                        _waypointDistText.text = ArabicTextShaper.Fix($"الوجهة: {Mathf.RoundToInt(d)}m");
                    }
                }
            }

            if (_minimapCarDot != null && _heroVehicle != null)
            {
                Vector3 c = _heroVehicle.transform.position;
                _minimapCarDot.anchoredPosition = new Vector2(
                    Mathf.Clamp(c.x / MinimapHalfWorld, -1f, 1f) * mapRadius,
                    Mathf.Clamp(c.z / MinimapHalfWorld, -1f, 1f) * mapRadius);
                _minimapCarDot.gameObject.SetActive(!GameState.IsDriving);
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

            // Top-Left: Real Interactive City Minimap + District Name + Waypoint distance
            var miniFrame = CreatePanel("MinimapFrame", root, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(22, -22), new Vector2(MinimapSizePx + 14f, MinimapSizePx + 58f), new Color(0.05f, 0.08f, 0.13f, 0.86f));
            miniFrame.pivot = new Vector2(0f, 1f);

            var miniMapRect = CreatePanel("MinimapCanvas", miniFrame, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -7f), new Vector2(MinimapSizePx, MinimapSizePx), Color.white);
            miniMapRect.pivot = new Vector2(0.5f, 1f);
            var miniImg = miniMapRect.GetComponent<Image>();
            if (miniImg != null)
                miniImg.sprite = BuildCityMinimapSprite(_layout);
            miniMapRect.gameObject.AddComponent<MinimapTapWidget>().Bind(this, miniMapRect, MinimapHalfWorld);

            _minimapCarDot = CreateCirclePanel("MinimapCar", miniMapRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 12), new Color(1f, 0.82f, 0.18f, 1f));
            _minimapWaypointDot = CreateCirclePanel("MinimapWaypoint", miniMapRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14), new Color(1f, 0.25f, 0.35f, 1f));
            _minimapWaypointDot.gameObject.SetActive(false);

            // Directional Player Arrow
            _minimapPlayerDot = CreatePanel("MinimapPlayerArrow", miniMapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(18, 18), new Color(0.24f, 0.86f, 1f, 1f));
            var arrowImg = _minimapPlayerDot.GetComponent<Image>();
            if (arrowImg != null) arrowImg.sprite = GetArrowSprite();

            _districtText = CreateText("DistrictBanner", miniFrame, "وسط المدينة — الأبراج", 17,
                new Vector2(0.5f, 0.14f), new Vector2(MinimapSizePx, 24), new Color(0.95f, 0.98f, 1f), TextAnchor.MiddleCenter);
            _waypointDistText = CreateText("WaypointText", miniFrame, "اضغط الخريطة لتحديد وجهة", 13,
                new Vector2(0.5f, 0.045f), new Vector2(MinimapSizePx, 20), new Color(0.70f, 0.86f, 0.98f), TextAnchor.MiddleCenter);

            // Top-Right: Clock + Cash + Wanted Stars + Settings Button
            var statusBox = CreatePanel("StatusBox", root, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-22, -22), new Vector2(246, 114), new Color(0.05f, 0.08f, 0.13f, 0.84f));
            statusBox.pivot = new Vector2(1f, 1f);
            _clockText = CreateText("ClockText", statusBox, "15:30", 24, new Vector2(0.5f, 0.80f), new Vector2(220, 30), Color.white, TextAnchor.MiddleRight);
            _cashText = CreateText("CashText", statusBox, "$25,000", 22, new Vector2(0.5f, 0.48f), new Vector2(220, 28), new Color(0.45f, 0.95f, 0.55f), TextAnchor.MiddleRight);
            _wantedText = CreateText("WantedText", statusBox, "☆☆☆☆☆", 20, new Vector2(0.5f, 0.18f), new Vector2(220, 26), new Color(1f, 0.84f, 0.30f), TextAnchor.MiddleRight);

            var setBtn = CreateActionButton("SettingsBtn", root, "إعدادات", new Vector2(1, 1), new Vector2(-280, -22), new Vector2(132, 58),
                () => { if (_settingsPanel != null) _settingsPanel.SetActive(!_settingsPanel.activeSelf); });
            setBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

            // Top-Center: Performance Overlay
            _perfPanel = CreatePanel("PerfOverlay", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0, -18), new Vector2(490, 74), new Color(0.04f, 0.06f, 0.10f, 0.72f)).gameObject;
            var perfRect = _perfPanel.GetComponent<RectTransform>();
            perfRect.pivot = new Vector2(0.5f, 1f);
            _perfText = CreateText("PerfText", perfRect, "FPS: 30", 16, new Vector2(0.5f, 0.5f), new Vector2(476, 66), new Color(0.86f, 0.96f, 0.88f), TextAnchor.MiddleCenter);

            // Shared Enter/Exit Vehicle Button
            var enterBtn = CreateActionButton("EnterExitBtn", root, "ركوب", new Vector2(1, 0.36f), new Vector2(-24, 0), new Vector2(150, 72),
                () => _input?.TriggerVirtualInteract());
            enterBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            _enterExitLabel = enterBtn.GetComponentInChildren<Text>();

            // On-Foot Controls
            _onFootPanel = CreatePanel("OnFootPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0)).gameObject;
            var onFootRect = _onFootPanel.GetComponent<RectTransform>();
            var joyBg = CreateCirclePanel("VirtualJoystick", onFootRect, new Vector2(0, 0), new Vector2(165, 165), new Vector2(210, 210), new Color(1, 1, 1, 0.16f));
            var joyKnob = CreateCirclePanel("JoystickKnob", joyBg, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88, 88), new Color(0.24f, 0.78f, 0.98f, 0.68f));
            joyBg.gameObject.AddComponent<VirtualJoystickWidget>().Bind(_input, joyKnob, 76f);

            CreateHoldButton("JumpBtn", onFootRect, "قفز", new Vector2(1, 0), new Vector2(-115, 150), new Vector2(138, 92),
                down => { if (down) _input?.TriggerVirtualJump(); });
            CreateHoldButton("SprintBtn", onFootRect, "جري", new Vector2(1, 0), new Vector2(-275, 120), new Vector2(138, 92),
                down => _input?.SetVirtualSprint(down));

            // Driving Controls
            _drivingPanel = CreatePanel("DrivingPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0)).gameObject;
            var drvRect = _drivingPanel.GetComponent<RectTransform>();
            CreateHoldButton("SteerLeft", drvRect, "◀", new Vector2(0, 0), new Vector2(125, 125), new Vector2(135, 115),
                down => _input?.SetVirtualSteer(down ? -1f : 0f));
            CreateHoldButton("SteerRight", drvRect, "▶", new Vector2(0, 0), new Vector2(285, 125), new Vector2(135, 115),
                down => _input?.SetVirtualSteer(down ? 1f : 0f));
            CreateHoldButton("GasPedal", drvRect, "وقود", new Vector2(1, 0), new Vector2(-110, 145), new Vector2(130, 145),
                down => _input?.SetVirtualGas(down ? 1f : 0f));
            CreateHoldButton("BrakePedal", drvRect, "فرامل", new Vector2(1, 0), new Vector2(-260, 120), new Vector2(130, 110),
                down => _input?.SetVirtualBrake(down ? 1f : 0f));
            CreateHoldButton("HandbrakeBtn", drvRect, "يدوي", new Vector2(1, 0), new Vector2(-405, 105), new Vector2(115, 82),
                down => _input?.SetVirtualHandbrake(down));

            var camBtn = CreateActionButton("CamModeBtn", drvRect, "كاميرا", new Vector2(1, 0.50f), new Vector2(-24, 0), new Vector2(146, 66),
                () => _vehicleCam?.CycleMode());
            camBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

            var speedBox = CreatePanel("Speedometer", drvRect, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(196, 116), new Color(0.06f, 0.09f, 0.14f, 0.84f));
            speedBox.pivot = new Vector2(0.5f, 0f);
            _speedText = CreateText("SpeedText", speedBox, "0", 42, new Vector2(0.5f, 0.64f), new Vector2(170, 56), new Color(0.95f, 0.98f, 1f), TextAnchor.MiddleCenter);
            _gearText = CreateText("GearText", speedBox, "D1", 22, new Vector2(0.5f, 0.24f), new Vector2(170, 34), new Color(0.32f, 0.86f, 1f), TextAnchor.MiddleCenter);
            _drivingPanel.SetActive(false);

            // Settings Drawer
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

        private static Sprite BuildCityMinimapSprite(CityLayoutData layout)
        {
            const int res = 192;
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            var pixels = new Color32[res * res];

            var colLand = new Color32(28, 34, 44, 245);
            var colBeach = new Color32(194, 174, 130, 255);
            var colSea = new Color32(22, 118, 158, 255);
            var colPark = new Color32(52, 112, 62, 255);
            var colPlaza = new Color32(118, 114, 106, 255);
            var colRoad = new Color32(182, 190, 204, 255);
            var colBldg = new Color32(58, 70, 88, 255);

            for (int py = 0; py < res; py++)
            {
                float wz = ((py / (float)(res - 1)) * 2f - 1f) * MinimapHalfWorld;
                for (int px = 0; px < res; px++)
                {
                    float wx = ((px / (float)(res - 1)) * 2f - 1f) * MinimapHalfWorld;
                    Color32 c = colLand;

                    if (wx >= CityLayoutData.SeaStartX) c = colSea;
                    else if (wx >= CityLayoutData.BeachStartX) c = colBeach;
                    else if (layout.PlazaRect.Contains(wx, wz)) c = colPlaza;
                    else
                    {
                        for (int k = 0; k < layout.ParkRects.Count; k++)
                        {
                            if (layout.ParkRects[k].Contains(wx, wz))
                            {
                                c = colPark;
                                break;
                            }
                        }
                    }

                    if (layout.IsPointOnAnyRoad(wx, wz, 2.2f))
                        c = colRoad;

                    pixels[py * res + px] = c;
                }
            }

            // Stamp building footprints subtly onto the minimap for true urban density readability
            for (int i = 0; i < layout.Buildings.Count; i++)
            {
                RectXZ fp = layout.Buildings[i].FootprintXZ;
                int x0 = Mathf.Clamp((int)(((fp.MinX / MinimapHalfWorld) * 0.5f + 0.5f) * (res - 1)), 0, res - 1);
                int x1 = Mathf.Clamp((int)(((fp.MaxX / MinimapHalfWorld) * 0.5f + 0.5f) * (res - 1)), 0, res - 1);
                int z0 = Mathf.Clamp((int)(((fp.MinZ / MinimapHalfWorld) * 0.5f + 0.5f) * (res - 1)), 0, res - 1);
                int z1 = Mathf.Clamp((int)(((fp.MaxZ / MinimapHalfWorld) * 0.5f + 0.5f) * (res - 1)), 0, res - 1);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                        pixels[z * res + x] = colBldg;
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        }

        private Material _uiSafeMaterial;
        private Sprite _circleSprite;
        private Sprite _arrowSprite;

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

        private Sprite GetArrowSprite()
        {
            if (_arrowSprite != null) return _arrowSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half; // +1 is tip (up)
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x - half) / half);
                    bool inside = ny >= -0.75f && ny <= 0.95f && nx <= (0.95f - ny) * 0.52f && !(ny < -0.35f && nx < 0.25f);
                    pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            _arrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _arrowSprite;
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
            img.raycastTarget = bgColor.a > 0f || name == "TouchLookPad" || name == "VirtualJoystick" || name == "MinimapCanvas";
            return rt;
        }

        private Text CreateText(string name, RectTransform parent, string content, int fontSize,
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
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            Material safeMat = GetSafeUiMaterial();
            if (safeMat != null) txt.material = safeMat;
            txt.text = ArabicTextShaper.Fix(content);
            return txt;
        }

        private Button CreateActionButton(string name, RectTransform parent, string label, Vector2 anchor,
            Vector2 anchoredPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var rt = CreatePanel(name, parent, anchor, anchor, anchoredPos, size, new Color(0.10f, 0.16f, 0.25f, 0.88f));
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText(name + "_Label", rt, label, 22, new Vector2(0.5f, 0.5f), size - new Vector2(12, 8), Color.white, TextAnchor.MiddleCenter);
            return btn;
        }

        private void CreateHoldButton(string name, RectTransform parent, string label, Vector2 anchor,
            Vector2 anchoredPos, Vector2 size, System.Action<bool> onHold)
        {
            var rt = CreatePanel(name, parent, anchor, anchor, anchoredPos, size, new Color(0.10f, 0.16f, 0.25f, 0.84f));
            rt.gameObject.AddComponent<HoldButtonTrigger>().Bind(onHold);
            CreateText(name + "_Label", rt, label, 22, new Vector2(0.5f, 0.5f), size - new Vector2(12, 8), Color.white, TextAnchor.MiddleCenter);
        }
    }

    public sealed class MinimapTapWidget : MonoBehaviour, IPointerDownHandler
    {
        private MobileHUD _hud;
        private RectTransform _mapRect;
        private float _halfWorld;

        public void Bind(MobileHUD hud, RectTransform mapRect, float halfWorld)
        {
            _hud = hud;
            _mapRect = mapRect;
            _halfWorld = halfWorld;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_hud == null || _mapRect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapRect, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                Vector2 sz = _mapRect.sizeDelta;
                if (sz.x > 1f && sz.y > 1f)
                {
                    // Pivot is (0.5, 1.0) so local.y is in [-sz.y..0]
                    float nx = Mathf.Clamp(local.x / (sz.x * 0.5f), -1f, 1f);
                    float ny = Mathf.Clamp((local.y + sz.y * 0.5f) / (sz.y * 0.5f), -1f, 1f);
                    _hud.SetWaypointWorld(new Vector2(nx * _halfWorld, ny * _halfWorld));
                }
            }
        }
    }

    public sealed class VirtualJoystickWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private InputController _input;
        private RectTransform _knob;
        private RectTransform _bg;
        private float _radius = 70f;

        public void Bind(InputController input, RectTransform knob, float radius)
        {
            _input = input;
            _knob = knob;
            _radius = radius;
            _bg = GetComponent<RectTransform>();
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
