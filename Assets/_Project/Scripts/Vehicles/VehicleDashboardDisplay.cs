using System;
using UnityEngine;
using Novara.Simulation;

namespace Novara.Vehicles
{
    /// <summary>
    /// Replaces the car's static dashboard atlas with a live speed/gear readout.
    /// The atlas that ships inside the hero car is a fixed set of gauges frozen at "0 km/h"
    /// (one tile is a pale beige panel that reads as a white block in the cockpit camera).
    /// This component keeps the same mesh and UVs, but swaps in a generated texture drawn
    /// inside exactly the UV rectangle the screen mesh samples, so the readout tracks speed.
    /// </summary>
    public sealed class VehicleDashboardDisplay : MonoBehaviour
    {
        [SerializeField] private VehicleController vehicle;
        [SerializeField] private string screenMaterialToken = "Screens";
        [SerializeField] private int textureHeight = 256;
        [SerializeField] private int maxTextureWidth = 1024;
        [SerializeField] private float refreshHz = 6f;

        private Renderer _screen;
        private int _materialIndex = -1;
        private Material _liveMaterial;
        private Texture2D _texture;
        private Color32[] _pixels;
        private float _accum;
        private int _lastSpeed = int.MinValue;
        private int _lastGear = int.MinValue;
        private int _textureWidth = 512;
        private float _uMin;
        private float _uMax = 1f;
        private float _vMin;
        private float _vMax = 1f;

        public bool IsBound => _screen != null && _liveMaterial != null;
        public Texture2D LiveTexture => _texture;

        private void Awake()
        {
            if (vehicle == null) vehicle = GetComponent<VehicleController>();
            BindScreen();
        }

        public void BindScreen()
        {
            if (_screen != null) return;
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null || string.IsNullOrEmpty(mats[m].name)) continue;
                    if (mats[m].name.IndexOf(screenMaterialToken, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    _screen = renderers[i];
                    _materialIndex = m;
                    break;
                }
                if (_screen != null) break;
            }
            if (_screen == null || _materialIndex < 0) return;

            ReadScreenUvBounds(_screen);
            _textureWidth = ResolveTextureWidth(_screen);

            _texture = new Texture2D(_textureWidth, textureHeight, TextureFormat.RGBA32, false)
            {
                name = "Novara_LiveDashboardScreen"
            };
            _pixels = new Color32[_textureWidth * textureHeight];

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            _liveMaterial = new Material(shader) { name = "Mat_LiveDashboardScreen" };
            _liveMaterial.SetTexture("_BaseMap", _texture);
            _liveMaterial.SetTexture("_MainTex", _texture);
            _liveMaterial.SetColor("_BaseColor", Color.white);

            Material[] screenMats = _screen.sharedMaterials;
            screenMats[_materialIndex] = _liveMaterial;
            _screen.sharedMaterials = screenMats;
            _screen.receiveShadows = false;

            Refresh(true);
        }

        private void ReadScreenUvBounds(Renderer renderer)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            Vector2[] uv = mesh != null ? mesh.uv : null;
            if (uv == null || uv.Length == 0) return;

            float uMin = float.MaxValue, uMax = float.MinValue, vMin = float.MaxValue, vMax = float.MinValue;
            for (int i = 0; i < uv.Length; i++)
            {
                if (uv[i].x < uMin) uMin = uv[i].x;
                if (uv[i].x > uMax) uMax = uv[i].x;
                if (uv[i].y < vMin) vMin = uv[i].y;
                if (uv[i].y > vMax) vMax = uv[i].y;
            }
            if (uMax - uMin < 0.001f || vMax - vMin < 0.001f) return;
            _uMin = uMin;
            _uMax = uMax;
            _vMin = vMin;
            _vMax = vMax;
        }

        /// <summary>
        /// Sizes the texture so the UV window the mesh samples has the same aspect ratio as the
        /// physical screen, which keeps the digits from being stretched on a wide, short dash.
        /// </summary>
        private int ResolveTextureWidth(Renderer renderer)
        {
            float panelAspect = 4f;
            var filter = renderer.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh != null)
            {
                Vector3 size = mesh.bounds.size;
                if (size.y > 0.001f && size.x > 0.001f) panelAspect = Mathf.Clamp(size.x / size.y, 1.2f, 8f);
            }
            float vSpan = Mathf.Clamp(_vMax - _vMin, 0.05f, 1f);
            int w = Mathf.RoundToInt(vSpan * textureHeight * panelAspect);
            return Mathf.Clamp(w, 64, maxTextureWidth);
        }

        private void Update()
        {
            if (_screen == null)
            {
                _accum += Time.deltaTime;
                if (_accum > 1f) { _accum = 0f; BindScreen(); }
                return;
            }

            _accum += Time.deltaTime;
            float interval = 1f / Mathf.Max(1f, refreshHz);
            if (_accum < interval) return;
            _accum = 0f;
            Refresh(false);
        }

        /// <summary>Redraws the panel when speed or gear changed (or unconditionally when forced).</summary>
        public void Refresh(bool force)
        {
            if (_texture == null) return;
            int speed = vehicle != null ? Mathf.RoundToInt(vehicle.SpeedKmh) : 0;
            int gear = vehicle != null ? vehicle.CurrentGear : 0;
            bool reverse = speed < -1;
            int shown = speed < 0 ? -speed : speed;
            if (!force && shown == _lastSpeed && gear == _lastGear) return;
            _lastSpeed = shown;
            _lastGear = gear;

            byte[] rgba = DashboardScreenRaster.RenderSpeedPanel(shown, gear, reverse,
                _textureWidth, textureHeight, _uMin, _uMax, _vMin, _vMax);
            for (int i = 0; i < _pixels.Length; i++)
            {
                int b = i * 4;
                _pixels[i] = new Color32(rgba[b], rgba[b + 1], rgba[b + 2], rgba[b + 3]);
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply();
        }
    }
}
