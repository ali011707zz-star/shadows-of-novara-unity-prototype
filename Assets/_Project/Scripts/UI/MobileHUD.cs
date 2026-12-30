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
        private float _uiTick;
        private bool _showPerf = true;

        public void Initialize(InputController input, PlayerController player, VehicleController heroVehicle,
            VehicleCamera vehicleCam, LightingManager lighting, QualitySettingsManager quality,
            PerformanceMonitor perf, Font fontOverride = null)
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
                    $"FPS: {_perf.Fps:F0}  ({_perf.FrameTimeMs:F1} ms)  [{tier}]\n" +
                    $"DC: {_perf.DrawCalls} | Batches: {_perf.Batches} | Tris: {_perf.Triangles / 1000f:F1}k\n" +
                    $"RAM: {_perf.MemoryMb:F1} MB | Lights: {_perf.ActiveLights} | AI: {_perf.ActiveTraffic}C/{_perf.ActivePedestrians}P";
            }
        }

        private void UpdateMinimapDots()
        {
            const float halfWorld = 75f;
            const float mapRadius = 56f;
            if (_minimapPlayerDot != null && _player != null)
            {
                Vector3 p = _player.transform.position;
                _minimapPlayerDot.anchoredPosition = new Vector2(
                    Mathf.Clamp(p.x / halfWorld, -1f, 1f) * mapRadius,
                    Mathf.Clamp(p.z / halfWorld, -1f, 1f) * mapRadius);
            }
            if (_minimapCarDot != null && _heroVehicle != null)
            {
                Vector3 c = _heroVehicle.transform.position;
                _minimapCarDot.anchoredPosition = new Vector2(
                    Mathf.Clamp(c.x / halfWorld, -1f, 1f) * mapRadius,
                    Mathf.Clamp(c.z / halfWorld, -1f, 1f) * mapRadius);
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

            // Top-left: Minimap (132x132)
            var mapFrame = CreatePanel("MinimapFrame", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -28), new Vector2(148, 148), new Color(0.06f, 0.09f, 0.14f, 0.82f));
            mapFrame.pivot = new Vector2(0, 1);
            // Road cross hint
            CreatePanel("MapRoadEW", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130, 8), new Color(0.32f, 0.36f, 0.42f, 0.9f));
            CreatePanel("MapRoadNS", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 120), new Color(0.32f, 0.36f, 0.42f, 0.9f));
            _minimapCarDot = CreatePanel("CarDot", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 12), new Color(0.98f, 0.78f, 0.22f, 1f));
            _minimapPlayerDot = CreatePanel("PlayerDot", mapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10), new Color(0.24f, 0.88f, 1.0f, 1f));

            // Top-right: Clock, Money, Wanted Stars, Settings Button
            var status = CreatePanel("StatusBar", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), new Vector2(360, 118), new Color(0.06f, 0.09f, 0.14f, 0.76f));
            status.pivot = new Vector2(1, 1);
            _clockText = CreateText("ClockText", status, "12:30", 30, new Vector2(0.5f, 0.72f), new Vector2(320, 38), Color.white, TextAnchor.MiddleRight);
            _cashText = CreateText("CashText", status, "$25,000", 28, new Vector2(0.5f, 0.42f), new Vector2(320, 34), new Color(0.45f, 0.95f, 0.58f), TextAnchor.MiddleRight);
            _wantedText = CreateText("WantedText", status, "☆☆☆☆☆", 24, new Vector2(0.5f, 0.15f), new Vector2(320, 28), new Color(0.98f, 0.82f, 0.28f), TextAnchor.MiddleRight);

            CreateActionButton("SettingsBtn", root, "إعدادات", new Vector2(1, 1), new Vector2(-404, -28), new Vector2(140, 62),
                () => { if (_settingsPanel != null) _settingsPanel.SetActive(!_settingsPanel.activeSelf); });

            // Top-center: Performance Overlay
            _perfPanel = CreatePanel("PerfOverlay", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(540, 88), new Color(0.03f, 0.05f, 0.08f, 0.70f)).gameObject;
            _perfPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1);
            _perfText = CreateText("PerfText", _perfPanel.GetComponent<RectTransform>(), "FPS: --", 20, new Vector2(0.5f, 0.5f), new Vector2(516, 76), new Color(0.86f, 0.96f, 0.88f), TextAnchor.MiddleCenter);

            // Enter / Exit Vehicle button (right middle)
            var enterBtn = CreateActionButton("EnterExitBtn", root, "ركوب", new Vector2(1, 0.36f), new Vector2(-36, 0), new Vector2(150, 72),
                () => _input?.TriggerVirtualInteract());
            _enterExitLabel = enterBtn.GetComponentInChildren<Text>();

            // On-Foot Controls (Left virtual joystick + Right Sprint & Jump)
            _onFootPanel = CreatePanel("OnFootPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0)).gameObject;
            var onFootRect = _onFootPanel.GetComponent<RectTransform>();
            var joyBg = CreatePanel("VirtualJoystick", onFootRect, new Vector2(0, 0), new Vector2(0, 0), new Vector2(165, 165), new Vector2(210, 210), new Color(1, 1, 1, 0.14f));
            var joyKnob = CreatePanel("JoystickKnob", joyBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88, 88), new Color(0.24f, 0.78f, 0.98f, 0.58f));
            joyBg.gameObject.AddComponent<VirtualJoystickWidget>().Bind(_input, joyKnob, 76f);

            CreateHoldButton("JumpBtn", onFootRect, "قفز", new Vector2(1, 0), new Vector2(-120, 155), new Vector2(138, 92),
                down => { if (down) _input?.TriggerVirtualJump(); });
            CreateHoldButton("SprintBtn", onFootRect, "جري", new Vector2(1, 0), new Vector2(-280, 125), new Vector2(138, 92),
                down => _input?.SetVirtualSprint(down));

            // Driving Controls (Left Steer Arrows + Right Gas/Brake/Handbrake + Speedometer + Camera Mode)
            _drivingPanel = CreatePanel("DrivingPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0)).gameObject;
            var drvRect = _drivingPanel.GetComponent<RectTransform>();
            CreateHoldButton("SteerLeft", drvRect, "◀", new Vector2(0, 0), new Vector2(125, 125), new Vector2(135, 115),
                down => _input?.SetVirtualSteer(down ? -1f : 0f));
            CreateHoldButton("SteerRight", drvRect, "▶", new Vector2(0, 0), new Vector2(285, 125), new Vector2(135, 115),
                down => _input?.SetVirtualSteer(down ? 1f : 0f));

            CreateHoldButton("GasPedal", drvRect, "وقود", new Vector2(1, 0), new Vector2(-115, 145), new Vector2(130, 145),
                down => _input?.SetVirtualGas(down ? 1f : 0f));
            CreateHoldButton("BrakePedal", drvRect, "فرامل", new Vector2(1, 0), new Vector2(-265, 120), new Vector2(130, 110),
                down => _input?.SetVirtualBrake(down ? 1f : 0f));
            CreateHoldButton("HandbrakeBtn", drvRect, "يدوي", new Vector2(1, 0), new Vector2(-410, 105), new Vector2(115, 82),
                down => _input?.SetVirtualHandbrake(down));
            CreateActionButton("CamModeBtn", drvRect, "كاميرا", new Vector2(1, 0.50f), new Vector2(-36, 0), new Vector2(140, 62),
                () => _vehicleCam?.CycleMode());

            var speedBox = CreatePanel("Speedometer", drvRect, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 82), new Vector2(180, 102), new Color(0.06f, 0.09f, 0.14f, 0.80f));
            _speedText = CreateText("SpeedText", speedBox, "0", 46, new Vector2(0.5f, 0.62f), new Vector2(160, 56), new Color(0.95f, 0.98f, 1f), TextAnchor.MiddleCenter);
            _gearText = CreateText("GearText", speedBox, "D1", 22, new Vector2(0.5f, 0.22f), new Vector2(160, 26), new Color(0.32f, 0.86f, 1f), TextAnchor.MiddleCenter);
            _drivingPanel.SetActive(false);

            // Settings Drawer (hidden by default)
            _settingsPanel = CreatePanel("SettingsPanel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 460), new Color(0.05f, 0.08f, 0.13f, 0.94f)).gameObject;
            var sRect = _settingsPanel.GetComponent<RectTransform>();
            CreateText("SettingsTitle", sRect, "إعدادات الأداء والوقت", 30, new Vector2(0.5f, 0.90f), new Vector2(500, 46), Color.white, TextAnchor.MiddleCenter);
            CreateActionButton("QPerf", sRect, "أداء (Performance)", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(400, 56), () => _quality?.ApplyTier(QualityTier.Performance));
            CreateActionButton("QBal", sRect, "متوازن (Balanced)", new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(400, 56), () => _quality?.ApplyTier(QualityTier.Balanced));
            CreateActionButton("QHigh", sRect, "جودة عالية (Quality)", new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(400, 56), () => _quality?.ApplyTier(QualityTier.Quality));

            CreateActionButton("TDay", sRect, "نهار", new Vector2(0.22f, 0.27f), Vector2.zero, new Vector2(140, 52), () => _lighting?.SetTimePreset(TimeOfDayPreset.Day));
            CreateActionButton("TSun", sRect, "غروب", new Vector2(0.50f, 0.27f), Vector2.zero, new Vector2(140, 52), () => _lighting?.SetTimePreset(TimeOfDayPreset.Sunset));
            CreateActionButton("TNight", sRect, "ليل", new Vector2(0.78f, 0.27f), Vector2.zero, new Vector2(140, 52), () => _lighting?.SetTimePreset(TimeOfDayPreset.Night));

            CreateActionButton("TogglePerf", sRect, "إخفاء / إظهار عداد الأداء", new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(400, 52),
                () => { _showPerf = !_showPerf; if (_perfPanel != null) _perfPanel.SetActive(_showPerf); });
            _settingsPanel.SetActive(false);
        }

        private Material _uiSafeMaterial;

        private Material GetSafeUiMaterial()
        {
            if (_uiSafeMaterial != null) return _uiSafeMaterial;
            Shader s = Shader.Find("UI/Default");
            if (s == null) s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s != null) _uiSafeMaterial = new Material(s) { name = "Mat_Novara_UISafe" };
            return _uiSafeMaterial;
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
            var rt = CreatePanel(name, parent, anchor, anchor, offset, size, new Color(0.14f, 0.24f, 0.36f, 0.78f));
            rt.gameObject.AddComponent<HoldButtonTrigger>().Bind(onHoldChanged);
            CreateText("Label", rt, labelAr, 26, new Vector2(0.5f, 0.5f), size, Color.white, TextAnchor.MiddleCenter);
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
