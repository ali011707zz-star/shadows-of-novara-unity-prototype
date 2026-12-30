// Minimal compile-time stubs covering ONLY the Unity 6.7 LTS (6000.7.0f1) APIs referenced by Novara scripts.
// Used strictly inside Tools/DotNetCheck to verify C# syntax, namespaces, types, and method signatures without Unity Editor.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum RuntimePlatform { Android, WindowsEditor, LinuxEditor }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public enum FogMode { Linear, Exponential, ExponentialSquared }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public enum RigidbodyInterpolation { None, Interpolate, Extrapolate }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public enum CameraClearFlags { Skybox = 1, Color = 2 }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum VerticalWrapMode { Truncate, Overflow }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    public enum TextureFormat { RGB24, RGBA32 }

    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }

    public class Object
    {
        public string name { get; set; } = "";
        public static implicit operator bool(Object o) => o != null;
        public static void Destroy(Object obj) { }
        public static void DestroyImmediate(Object obj) { }
        public static T Instantiate<T>(T original, Transform parent = null) where T : Object => original;
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>() where T : Object => Array.Empty<T>();
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized => magnitude > 1e-6f ? this / magnitude : zero;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float s) => new Vector2(a.x * s, a.y * s);
        public static Vector2 operator /(Vector2 a, float s) => new Vector2(a.x / s, a.y / s);
        public static Vector2 ClampMagnitude(Vector2 v, float m) => v.magnitude > m ? v.normalized * m : v;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public float sqrMagnitude => x * x + y * y + z * z;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float s) => new Vector3(a.x * s, a.y * s, a.z * s);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static float Distance(Vector3 a, Vector3 b) => 0f;
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    }

    public struct Quaternion
    {
        public static Quaternion identity => default;
        public Vector3 eulerAngles => Vector3.zero;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion LookRotation(Vector3 f, Vector3 u = default) => default;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => a;
        public static Quaternion operator *(Quaternion a, Quaternion b) => a;
        public static Vector3 operator *(Quaternion q, Vector3 v) => v;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color Lerp(Color a, Color b, float t) => a;
        public static Color operator *(Color a, Color b) => a;
        public static Color operator *(Color a, float s) => a;
        public static bool operator ==(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
        public static bool operator !=(Color a, Color b) => !(a == b);
        public override bool Equals(object o) => o is Color c && this == c;
        public override int GetHashCode() => HashCode.Combine(r, g, b, a);
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }

    public struct Rect { public Rect(float x, float y, float w, float h) { } }
    public struct Bounds { public Vector3 center, size, min, max; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; min = c; max = c; } public void Encapsulate(Bounds b) { } }
    public struct LayerMask { public static implicit operator LayerMask(int v) => default; public static implicit operator int(LayerMask m) => 0; public static int NameToLayer(string n) => 0; public static int GetMask(params string[] n) => 0; }
    public struct RaycastHit { public float distance; }
    public struct WheelHit { public Vector3 point; }
    public struct JointSpring { public float spring, damper, targetPosition; }
    public struct WheelFrictionCurve { public float extremumSlip, extremumValue, asymptoteSlip, asymptoteValue, stiffness; }
    public struct LOD { public LOD(float h, Renderer[] r) { } }

    public static class Mathf
    {
        public const float Rad2Deg = 57.29578f;
        public static float Abs(float v) => MathF.Abs(v);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Clamp(float v, float a, float b) => Math.Clamp(v, a, b);
        public static int Clamp(int v, int a, int b) => Math.Clamp(v, a, b);
        public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
        public static float Sqrt(float v) => MathF.Sqrt(v);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float a, float b, float d) => b;
        public static float SmoothDampAngle(float c, float t, ref float v, float s) => t;
        public static int FloorToInt(float v) => (int)MathF.Floor(v);
        public static int RoundToInt(float v) => (int)MathF.Round(v);
    }

    public static class Random { public static int Range(int a, int b) => a; public static float Range(float a, float b) => a; }
    public static class Time { public static float deltaTime => 0.016f; public static float unscaledDeltaTime => 0.016f; }
    public static class Application { public static bool isPlaying => true; public static bool isBatchMode => true; public static RuntimePlatform platform => RuntimePlatform.Android; public static int targetFrameRate { get; set; } }
    public static class Debug { public static void Log(object m) { } public static void LogWarning(object m) { } public static void LogError(object m) { } }
    public static class Physics { public static bool SphereCast(Vector3 o, float r, Vector3 d, out RaycastHit h, float dist, int mask, QueryTriggerInteraction q) { h = default; return false; } }
    public sealed class AudioListener : Behaviour { public static float volume { get; set; } }

    public class Component : Object
    {
        public GameObject gameObject { get; } = new GameObject();
        public Transform transform { get; } = new Transform();
        public T GetComponent<T>() where T : class => default;
        public T GetComponentInChildren<T>() where T : class => default;
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => Array.Empty<T>();
        public T AddComponent<T>() where T : Component => default;
    }

    public class Behaviour : Component { public bool enabled { get; set; } = true; }
    public class MonoBehaviour : Behaviour { protected void Invoke(string m, float t) { } }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject => default; }

    public class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string n) { name = n; }
        public Transform transform { get; } = new Transform();
        public string tag { get; set; } = "";
        public int layer { get; set; }
        public bool isStatic { get; set; }
        public bool activeSelf => true;
        public void SetActive(bool a) { }
        public T GetComponent<T>() where T : class => default;
        public T GetComponentInChildren<T>() where T : class => default;
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => Array.Empty<T>();
        public T AddComponent<T>() where T : Component => default;
        public static GameObject CreatePrimitive(PrimitiveType t) => new GameObject();
    }

    public class Transform : Component, IEnumerable<Transform>
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Vector3 localScale { get; set; } = Vector3.one;
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 forward => Vector3.forward;
        public Vector3 right => new Vector3(1, 0, 0);
        public Vector3 up => Vector3.up;
        public Vector3 eulerAngles => Vector3.zero;
        public int childCount => 0;
        public void SetParent(Transform p, bool stay = true) { }
        public Transform GetChild(int i) => this;
        public void LookAt(Vector3 t) { }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
        public Vector3 InverseTransformPoint(Vector3 p) => p;
        public IEnumerator<Transform> GetEnumerator() { yield break; }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 pivot { get; set; }
    }

    public static class RectTransformUtility { public static bool ScreenPointToLocalPointInRectangle(RectTransform r, Vector2 sp, Camera c, out Vector2 lp) { lp = Vector2.zero; return true; } }

    public class Shader : Object { public static Shader Find(string n) => new Shader(); }
    public class Texture : Object { }
    public class Texture2D : Texture { public Texture2D(int w, int h, TextureFormat f, bool m) { } public void SetPixels32(Color32[] p) { } public void ReadPixels(Rect r, int x, int y) { } public void Apply() { } public byte[] EncodeToPNG() => Array.Empty<byte>(); }
    public class Sprite : Object { public static Sprite Create(Texture2D t, Rect r, Vector2 p) => new Sprite(); }
    public class RenderTexture : Texture { public RenderTexture(int w, int h, int d) { } public static RenderTexture active { get; set; } }
    public class Font : Object { }
    public class AudioClip : Object { }
    public class AudioSource : Behaviour { public AudioClip clip { get; set; } public bool loop { get; set; } public bool playOnAwake { get; set; } public float spatialBlend { get; set; } public float volume { get; set; } public float pitch { get; set; } public bool isPlaying => false; public void Play() { } public void Stop() { } public void PlayOneShot(AudioClip c, float v) { } }
    public class Material : Object
    {
        public Material(Shader s) { shader = s; }
        public Shader shader { get; set; }
        public bool enableInstancing { get; set; }
        public int renderQueue { get; set; }
        public bool HasProperty(string n) => true;
        public Color GetColor(string n) => Color.white;
        public Vector4 GetVector(string n) => new Vector4(1, 1, 1, 1);
        public float GetFloat(string n) => 0f;
        public Texture GetTexture(string n) => null;
        public bool IsKeywordEnabled(string k) => false;
        public void SetColor(string n, Color c) { }
        public void SetFloat(string n, float v) { }
        public void SetTexture(string n, Texture t) { }
        public void SetTextureScale(string n, Vector2 v) { }
        public void EnableKeyword(string k) { }
        public void DisableKeyword(string k) { }
    }
    public class Mesh : Object { public Rendering.IndexFormat indexFormat { get; set; } public Vector3[] vertices { get; set; } public Vector3[] normals { get; set; } public Vector2[] uv { get; set; } public int[] triangles { get; set; } public void RecalculateBounds() { } }
    public class MeshFilter : Component { public Mesh sharedMesh { get; set; } }
    public class Renderer : Component { public Bounds bounds { get; set; } public Material sharedMaterial { get; set; } public Material[] sharedMaterials { get; set; } = Array.Empty<Material>(); public Rendering.ShadowCastingMode shadowCastingMode { get; set; } public bool receiveShadows { get; set; } }
    public class MeshRenderer : Renderer { }
    public class Collider : Component { public bool enabled { get; set; } = true; }
    public class BoxCollider : Collider { public Vector3 center { get; set; } public Vector3 size { get; set; } }
    public class MeshCollider : Collider { public Mesh sharedMesh { get; set; } public bool convex { get; set; } }
    public class CharacterController : Collider { public float height { get; set; } public float radius { get; set; } public Vector3 center { get; set; } public float stepOffset { get; set; } public float slopeLimit { get; set; } public bool isGrounded => true; public Vector3 velocity => Vector3.zero; public void Move(Vector3 v) { } }
    public class Rigidbody : Component { public float mass { get; set; } public float linearDamping { get; set; } public float angularDamping { get; set; } public Vector3 centerOfMass { get; set; } public Vector3 linearVelocity { get; set; } public RigidbodyInterpolation interpolation { get; set; } public void AddForce(Vector3 f) { } public void AddForceAtPosition(Vector3 f, Vector3 p) { } }
    public class WheelCollider : Collider { public float mass { get; set; } public float radius { get; set; } public float suspensionDistance { get; set; } public JointSpring suspensionSpring { get; set; } public WheelFrictionCurve forwardFriction { get; set; } public WheelFrictionCurve sidewaysFriction { get; set; } public float steerAngle { get; set; } public float motorTorque { get; set; } public float brakeTorque { get; set; } public bool GetGroundHit(out WheelHit h) { h = default; return true; } public void GetWorldPose(out Vector3 p, out Quaternion r) { p = Vector3.zero; r = Quaternion.identity; } }
    public class Light : Behaviour { public LightType type { get; set; } public Color color { get; set; } public float range { get; set; } public float spotAngle { get; set; } public float intensity { get; set; } public LightShadows shadows { get; set; } }
    public class ReflectionProbe : Behaviour
    {
        public Rendering.ReflectionProbeMode mode { get; set; }
        public Rendering.ReflectionProbeRefreshMode refreshMode { get; set; }
        public Rendering.ReflectionProbeTimeSlicingMode timeSlicingMode { get; set; }
        public Vector3 size { get; set; }
        public float intensity { get; set; }
        public int resolution { get; set; }
        public bool boxProjection { get; set; }
    }
    public class Camera : Behaviour { public static Camera main => null; public CameraClearFlags clearFlags { get; set; } public float nearClipPlane { get; set; } public float farClipPlane { get; set; } public float fieldOfView { get; set; } public RenderTexture targetTexture { get; set; } public void Render() { } }
    public class LODGroup : Component { public void SetLODs(LOD[] l) { } public void RecalculateBounds() { } }
    public class AnimationClip : Object { }
    public class RuntimeAnimatorController : Object { }
    public class Animator : Behaviour { public RuntimeAnimatorController runtimeAnimatorController { get; set; } public static int StringToHash(string s) => s.GetHashCode(); public void SetBool(int id, bool v) { } public void SetFloat(int id, float v, float d = 0f, float dt = 0f) { } public void SetTrigger(int id) { } }
    public class Canvas : Behaviour { public RenderMode renderMode { get; set; } public int sortingOrder { get; set; } }
    public static class Resources { public static T GetBuiltinResource<T>(string p) where T : Object => null; }
    public static class RenderSettings { public static Rendering.AmbientMode ambientMode { get; set; } public static Color ambientSkyColor { get; set; } public static Color ambientEquatorColor { get; set; } public static Color ambientGroundColor { get; set; } public static bool fog { get; set; } public static FogMode fogMode { get; set; } public static Color fogColor { get; set; } public static float fogDensity { get; set; } public static Material skybox { get; set; } }
    public static class QualitySettings { public static string[] names => new[] { "Performance", "Balanced", "Quality" }; public static float lodBias { get; set; } public static int vSyncCount { get; set; } public static Rendering.RenderPipelineAsset renderPipeline { get; set; } public static void SetQualityLevel(int i, bool apply = true) { } }

    namespace Rendering
    {
        public enum IndexFormat { UInt16, UInt32 }
        public enum AmbientMode { Skybox, Trilight, Flat }
        public enum ShadowCastingMode { Off, On }
        public enum ReflectionProbeMode { Baked, Custom, Realtime }
        public enum ReflectionProbeRefreshMode { OnAwake, EveryFrame, ViaScripting }
        public enum ReflectionProbeTimeSlicingMode { AllFacesAtOnce, IndividualFaces, NoTimeSlicing }
        public class RenderPipelineAsset : ScriptableObject { }
        public static class GraphicsSettings { public static RenderPipelineAsset defaultRenderPipeline { get; set; } public static RenderPipelineAsset currentRenderPipeline { get; set; } public static Object GetGraphicsSettings() => null; }
        public class VolumeParameter<T>
        {
            public bool overrideState { get; set; }
            public T value { get; set; }
            public VolumeParameter() { }
            public VolumeParameter(T v, bool ov = false) { value = v; overrideState = ov; }
        }
        public class FloatParameter : VolumeParameter<float> { public FloatParameter(float v = 0f) : base(v) { } }
        public class MinFloatParameter : VolumeParameter<float> { public MinFloatParameter(float v = 0f) : base(v) { } }
        public class ClampedFloatParameter : VolumeParameter<float> { public ClampedFloatParameter(float v = 0f) : base(v) { } }
        public class VolumeComponent : ScriptableObject { public bool active { get; set; } = true; }
        public class VolumeProfile : ScriptableObject
        {
            public bool TryGet<T>(out T component) where T : VolumeComponent { component = null; return false; }
            public T Add<T>(bool overrides = false) where T : VolumeComponent, new() => new T();
        }
        public class Volume : Behaviour
        {
            public bool isGlobal { get; set; }
            public float priority { get; set; }
            public VolumeProfile sharedProfile { get; set; }
        }
        namespace Universal
        {
            public class ScriptableRendererData : ScriptableObject { }
            public class UniversalRendererData : ScriptableRendererData { }
            public class UniversalAdditionalCameraData : Behaviour { public bool renderPostProcessing { get; set; } }
            public enum TonemappingMode { None, Neutral, ACES }
            public sealed class TonemappingModeParameter : VolumeParameter<TonemappingMode> { public TonemappingModeParameter(TonemappingMode v = TonemappingMode.None) : base(v) { } }
            public sealed class Tonemapping : VolumeComponent { public TonemappingModeParameter mode = new TonemappingModeParameter(); }
            public sealed class ColorAdjustments : VolumeComponent
            {
                public FloatParameter postExposure = new FloatParameter();
                public ClampedFloatParameter contrast = new ClampedFloatParameter();
                public ClampedFloatParameter saturation = new ClampedFloatParameter();
            }
            public sealed class Bloom : VolumeComponent
            {
                public MinFloatParameter threshold = new MinFloatParameter();
                public MinFloatParameter intensity = new MinFloatParameter();
                public ClampedFloatParameter scatter = new ClampedFloatParameter();
            }
            public class UniversalRenderPipelineAsset : RenderPipelineAsset
            {
                public float renderScale { get; set; }
                public float shadowDistance { get; set; }
                public int shadowCascadeCount { get; set; }
                public int maxAdditionalLightsCount { get; set; }
                public bool supportsHDR { get; set; }
                public int msaaSampleCount { get; set; }
                public bool useSRPBatcher { get; set; }
                public static UniversalRenderPipelineAsset Create(ScriptableRendererData r) => new UniversalRenderPipelineAsset();
            }
        }
    }

    namespace Profiling { public static class Profiler { public static long GetTotalAllocatedMemoryLong() => 0; } }
    namespace Events { public delegate void UnityAction(); public class UnityEvent { public void AddListener(UnityAction a) { } } }
    namespace SceneManagement { public struct Scene { public bool IsValid() => true; } public static class SceneManager { public static void LoadScene(string n) { } } }
    namespace UI
    {
        public class Graphic : Behaviour { public Color color { get; set; } public bool raycastTarget { get; set; } public Material material { get; set; } }
        public class Image : Graphic { public Sprite sprite { get; set; } }
        public class Text : Graphic { public Font font { get; set; } public int fontSize { get; set; } public TextAnchor alignment { get; set; } public VerticalWrapMode verticalOverflow { get; set; } public HorizontalWrapMode horizontalOverflow { get; set; } public string text { get; set; } }
        public class Button : Behaviour { public Events.UnityEvent onClick { get; } = new Events.UnityEvent(); }
        public class CanvasScaler : Behaviour { public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize } public ScaleMode uiScaleMode { get; set; } public Vector2 referenceResolution { get; set; } public float matchWidthOrHeight { get; set; } }
        public class GraphicRaycaster : Behaviour { }
    }
    namespace EventSystems
    {
        public class EventSystem : Behaviour { }
        public class PointerEventData { public Vector2 position; public Vector2 delta; public Camera pressEventCamera; }
        public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); }
        public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); }
        public interface IPointerExitHandler { void OnPointerExit(PointerEventData e); }
        public interface IDragHandler { void OnDrag(PointerEventData e); }
    }
    namespace InputSystem
    {
        public class KeyControl { public bool isPressed; public bool wasPressedThisFrame; }
        public class Keyboard { public static Keyboard current => null; public KeyControl wKey, sKey, aKey, dKey, upArrowKey, downArrowKey, leftArrowKey, rightArrowKey, leftShiftKey, rightShiftKey, spaceKey, fKey, eKey, cKey; }
        public class ButtonControl { public bool isPressed; }
        public class Vector2Control { public Vector2 ReadValue() => Vector2.zero; }
        public class Mouse { public static Mouse current => null; public ButtonControl rightButton; public Vector2Control delta; }
        namespace UI { public class InputSystemUIInputModule : Behaviour { } }
    }
    namespace TestTools { [AttributeUsage(AttributeTargets.Method)] public sealed class UnityTestAttribute : Attribute { } }
}

namespace Unity.Profiling
{
    public struct ProfilerCategory { public static ProfilerCategory Render => default; }
    public struct ProfilerRecorder : IDisposable
    {
        public bool Valid => true;
        public long LastValue => 0;
        public static ProfilerRecorder StartNew(ProfilerCategory c, string n) => default;
        public void Dispose() { }
    }
}

namespace UnityEditor
{
    public enum BuildTarget { Android }
    public enum ScriptingImplementation { Mono2x, IL2CPP }
    [Flags] public enum ImportAssetOptions { Default = 0, ForceSynchronousImport = 8 }
    [Flags] public enum AndroidArchitecture { None = 0, ARMv7 = 1, ARM64 = 2 }
    [Flags] public enum BuildOptions { None = 0 }
    [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItem : Attribute { public MenuItem(string p) { } }
    public class SerializedProperty
    {
        public UnityEngine.Object objectReferenceValue { get; set; }
        public bool isArray { get; set; }
        public int arraySize { get; set; }
        public SerializedProperty GetArrayElementAtIndex(int i) => new SerializedProperty();
        public void InsertArrayElementAtIndex(int i) { }
    }
    public class SerializedObject { public SerializedObject(UnityEngine.Object o) { } public SerializedProperty FindProperty(string n) => new SerializedProperty(); public void ApplyModifiedPropertiesWithoutUndo() { } }
    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string p) where T : UnityEngine.Object => null;
        public static UnityEngine.Object[] LoadAllAssetsAtPath(string p) => Array.Empty<UnityEngine.Object>();
        public static string GetAssetPath(UnityEngine.Object o) => "";
        public static string GenerateUniqueAssetPath(string p) => p;
        public static void CreateAsset(UnityEngine.Object o, string p) { }
        public static void AddObjectToAsset(UnityEngine.Object o, UnityEngine.Object a) { }
        public static void SaveAssets() { }
        public static void Refresh(ImportAssetOptions opts = ImportAssetOptions.Default) { }
    }
    public static class EditorUtility { public static void SetDirty(UnityEngine.Object o) { } }
    public static class EditorApplication { public static void Exit(int c) { } }
    public static class GameObjectUtility { public static int GetMonoBehavioursWithMissingScriptCount(UnityEngine.GameObject g) => 0; }
    public class EditorBuildSettingsScene { public EditorBuildSettingsScene(string p, bool e) { } }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes { get; set; } }
    public static class EditorUserBuildSettings { public static bool buildAppBundle { get; set; } }
    public static class PlayerSettings
    {
        public static string productName { get; set; }
        public static string GetApplicationIdentifier(Build.NamedBuildTarget t) => "com.novara.shadows.unity";
        public static void SetApplicationIdentifier(Build.NamedBuildTarget t, string id) { }
        public static ScriptingImplementation GetScriptingBackend(Build.NamedBuildTarget t) => ScriptingImplementation.IL2CPP;
        public static void SetScriptingBackend(Build.NamedBuildTarget t, ScriptingImplementation s) { }
        public static class Android { public static AndroidArchitecture targetArchitectures { get; set; } = AndroidArchitecture.ARM64; }
    }
    public struct BuildPlayerOptions { public string[] scenes; public string locationPathName; public BuildTarget target; public BuildOptions options; }
    public static class BuildPipeline { public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions o) => new Build.Reporting.BuildReport(); }
    namespace Build
    {
        public readonly struct NamedBuildTarget { public static NamedBuildTarget Android => default; }
        namespace Reporting { public enum BuildResult { Succeeded, Failed } public struct BuildSummary { public BuildResult result; public ulong totalSize; } public class BuildReport { public BuildSummary summary; } }
    }
    namespace SceneManagement { public enum NewSceneSetup { EmptyScene } public enum NewSceneMode { Single } public static class EditorSceneManager { public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup s, NewSceneMode m) => default; public static UnityEngine.SceneManagement.Scene OpenScene(string p) => default; public static bool SaveScene(UnityEngine.SceneManagement.Scene s, string p) => true; } }
    namespace Animations
    {
        public enum AnimatorControllerParameterType { Float, Int, Bool, Trigger }
        public enum BlendTreeType { Simple1D }
        public enum AnimatorConditionMode { If = 1, IfNot = 2 }
        public class AnimatorStateTransition { public bool hasExitTime; public float exitTime; public float duration; public void AddCondition(AnimatorConditionMode m, float t, string p) { } }
        public class AnimatorState { public UnityEngine.Object motion; public AnimatorStateTransition AddTransition(AnimatorState d) => new AnimatorStateTransition(); }
        public class AnimatorStateMachine { public AnimatorState defaultState; public AnimatorState AddState(string n) => new AnimatorState(); public AnimatorStateTransition AddAnyStateTransition(AnimatorState d) => new AnimatorStateTransition(); }
        public class AnimatorControllerLayer { public AnimatorStateMachine stateMachine = new AnimatorStateMachine(); }
        public class AnimatorController : UnityEngine.RuntimeAnimatorController { public AnimatorControllerLayer[] layers = { new AnimatorControllerLayer() }; public static AnimatorController CreateAnimatorControllerAtPath(string p) => new AnimatorController(); public void AddParameter(string n, AnimatorControllerParameterType t) { } }
        public class BlendTree : UnityEngine.Object { public string blendParameter; public BlendTreeType blendType; public void AddChild(UnityEngine.AnimationClip c, float t) { } }
    }
}

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Method)] public sealed class TestAttribute : Attribute { }
    public static class Assert
    {
        public static void IsTrue(bool c, string m = "") { }
        public static void IsFalse(bool c, string m = "") { }
        public static void IsNotNull(object o, string m = "") { }
        public static void AreEqual(object a, object b, string m = "") { }
        public static void AreNotEqual(object a, object b, string m = "") { }
        public static void Greater(float a, float b, string m = "") { }
        public static void GreaterOrEqual(float a, float b, string m = "") { }
        public static void LessOrEqual(float a, float b, string m = "") { }
    }
}
