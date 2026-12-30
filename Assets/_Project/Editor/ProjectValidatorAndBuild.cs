using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Novara.Core;
using Novara.Lighting;
using Novara.Simulation;

namespace Novara.EditorTools
{
    public static class ProjectValidatorAndBuild
    {
        private const string ScenePath = "Assets/_Project/Scenes/NovaraVerticalSlice.unity";
        private const string ApkOutput = "Builds/Android/ShadowsOfNovaraUnity.apk";

        [MenuItem("Novara/2. Validate Project")]
        public static void ValidateProject()
        {
            int errors = 0;
            if (!File.Exists(ScenePath))
            {
                Debug.LogError($"[NovaraValidate] Missing scene: {ScenePath}");
                errors++;
            }
            else
            {
                EditorSceneManager.OpenScene(ScenePath);
                var allObjects = Object.FindObjectsByType<GameObject>();
                foreach (var go in allObjects)
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                    if (missing > 0)
                    {
                        Debug.LogError($"[NovaraValidate] {missing} missing script(s) on {go.name}");
                        errors += missing;
                    }
                }
                var renderers = Object.FindObjectsByType<Renderer>();
                foreach (var r in renderers)
                {
                    var mats = r.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] == null || mats[m].shader == null || mats[m].shader.name == "Hidden/InternalErrorShader")
                        {
                            Debug.LogError($"[NovaraValidate] Broken/missing shader on {r.name} material slot {m}");
                            errors++;
                        }
                    }
                }
            }

            string pkgId = PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android);
            if (pkgId != "com.novara.shadows.unity")
            {
                Debug.LogError($"[NovaraValidate] Unexpected Android package id: {pkgId}");
                errors++;
            }

            if (errors > 0)
            {
                Debug.LogError($"[NovaraValidate] FAILED with {errors} error(s).");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            Debug.Log("[NovaraValidate] PASSED — zero missing scripts, zero broken shaders, and valid Android config.");
        }

        [MenuItem("Novara/3. Build Android APK (IL2CPP ARM64)")]
        public static void BuildAndroidApk()
        {
            NovaraEditorSceneBuilder.EnsureAlwaysIncludedShaders();
            NovaraEditorSceneBuilder.BuildCompleteVerticalSlice();
            Directory.CreateDirectory(Path.GetDirectoryName(ApkOutput));

            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.novara.shadows.unity");
            PlayerSettings.productName = "Shadows of Novara Unity";
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkOutput,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[NovaraBuild] Android APK build FAILED: {report.summary.result}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            Debug.Log($"[NovaraBuild] Android APK SUCCEEDED: {ApkOutput} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
        }

        [MenuItem("Novara/4. Capture 8 Showcase Screenshots")]
        public static void CaptureShowcaseShots()
        {
            if (!File.Exists(ScenePath))
                NovaraEditorSceneBuilder.BuildCompleteVerticalSlice();
            EditorSceneManager.OpenScene(ScenePath);

            string outDir = "Captures/Showcase";
            Directory.CreateDirectory(outDir);

            var layout = new CityLayoutData();
            var camGo = new GameObject("ShowcaseTempCam");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 260f;
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>())
            {
                if (l.type == LightType.Directional) { sun = l; break; }
            }

            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            RenderTexture.active = rt;

            foreach (var pose in layout.ShowcaseCameras)
            {
                LightingState s = LightingAndQualityProfiles.EvaluateLighting(
                    LightingAndQualityProfiles.PresetToHour(pose.SuggestedTime));
                if (sun != null)
                {
                    sun.transform.rotation = Quaternion.Euler(s.SunPitchDeg, s.SunYawDeg, 0f);
                    sun.color = new Color(s.SunColor.R, s.SunColor.G, s.SunColor.B);
                    sun.intensity = s.SunIntensity;
                }
                RenderSettings.ambientSkyColor = new Color(s.AmbientSky.R, s.AmbientSky.G, s.AmbientSky.B);
                RenderSettings.fogColor = new Color(s.FogColor.R, s.FogColor.G, s.FogColor.B);
                RenderSettings.fogDensity = s.FogDensity;

                camGo.transform.position = new Vector3(pose.Position.X, pose.Position.Y, pose.Position.Z);
                camGo.transform.LookAt(new Vector3(pose.LookAt.X, pose.LookAt.Y, pose.LookAt.Z));
                cam.Render();
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, $"{pose.Id}.png"), tex.EncodeToPNG());
            }

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
            Debug.Log($"[NovaraShowcase] Captured {layout.ShowcaseCameras.Count} real Unity screenshots to {outDir}/");
        }
    }
}
