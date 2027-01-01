using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;

namespace Novara.Tests.EditMode
{
    public sealed class NovaraEditModeTests
    {
        [Test]
        public void CityLayout_BuildingsStayInsideWorldBoundsAndDoNotOverlap()
        {
            var layout = new CityLayoutData();
            Assert.GreaterOrEqual(layout.Buildings.Count, 12);

            for (int i = 0; i < layout.Buildings.Count; i++)
            {
                var a = layout.Buildings[i];
                RectXZ ra = a.FootprintXZ;
                Assert.LessOrEqual(Mathf.Abs(ra.MinX), CityLayoutData.WorldHalfExtent, $"{a.Id} MinX out of bounds");
                Assert.LessOrEqual(Mathf.Abs(ra.MaxX), CityLayoutData.WorldHalfExtent, $"{a.Id} MaxX out of bounds");
                Assert.LessOrEqual(Mathf.Abs(ra.MinZ), CityLayoutData.WorldHalfExtent, $"{a.Id} MinZ out of bounds");
                Assert.LessOrEqual(Mathf.Abs(ra.MaxZ), CityLayoutData.WorldHalfExtent, $"{a.Id} MaxZ out of bounds");
                Assert.IsFalse(layout.IsPointOnAnyRoad(a.Position.X, a.Position.Z), $"{a.Id} center sits on a road!");

                for (int j = i + 1; j < layout.Buildings.Count; j++)
                {
                    var b = layout.Buildings[j];
                    Assert.IsFalse(ra.Overlaps(b.FootprintXZ, 0.5f), $"{a.Id} overlaps {b.Id}");
                }
            }
        }

        [Test]
        public void RoadNetwork_GeneratesUpwardWindingMeshesWithoutGaps()
        {
            var layout = new CityLayoutData();
            var bundle = RoadMeshDataBuilder.Build(layout);
            Assert.Greater(bundle.Asphalt.TriangleCount, 100);
            Assert.Greater(bundle.Sidewalks.TriangleCount, 80);
            Assert.Greater(bundle.Markings.TriangleCount, 60);
            Assert.IsTrue(bundle.Asphalt.HasValidWindingUpward());
            Assert.IsTrue(bundle.Sidewalks.HasValidWindingUpward());
            Assert.Greater(bundle.SampledLoopCenterline.Count, 60);
        }

        [Test]
        public void AndroidPlayerSettings_MatchRequirements()
        {
            Assert.AreEqual("com.novara.shadows.unity",
                PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android));
            Assert.AreEqual("Shadows of Novara Unity", PlayerSettings.productName);
            Assert.AreEqual(ScriptingImplementation.IL2CPP,
                PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android));
            Assert.AreEqual(AndroidArchitecture.ARM64, PlayerSettings.Android.targetArchitectures);
        }

        [Test]
        public void AndroidConfig_DefaultsToBalancedVisualQuality()
        {
            var config = ScriptableObject.CreateInstance<NovaraConfigAsset>();
            Assert.AreEqual(QualityTier.Balanced, config.defaultAndroidQuality);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void Scene_HasNoMissingScripts()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/NovaraVerticalSlice.unity");
            Assert.IsTrue(scene.IsValid());
            foreach (var go in Object.FindObjectsByType<GameObject>())
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go), $"Missing script on {go.name}");
        }

        [Test]
        public void ArabicShaper_ConnectsLettersAndKeepsDigitsLtr()
        {
            string fixedText = ArabicTextShaper.Fix("نوفارا 2026");
            Assert.IsTrue(fixedText.Contains("2026"));
            Assert.AreNotEqual("نوفارا 2026", fixedText);
        }
    }
}
