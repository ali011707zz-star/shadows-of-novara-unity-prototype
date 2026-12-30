using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Novara.Core;
using Novara.City;
using Novara.Player;
using Novara.Vehicles;

namespace Novara.Tests.PlayMode
{
    public sealed class NovaraPlayModeTests
    {
        [UnityTest]
        public IEnumerator VerticalSlice_LoadsWithPlayerRoadsVehicleAndColliders()
        {
            SceneManager.LoadScene("NovaraVerticalSlice");
            yield return null;
            yield return null;

            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(boot, "GameBootstrap missing in scene");

            var player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(player, "PlayerController missing after bootstrap");
            Assert.IsNotNull(player.GetComponent<CharacterController>(), "Player CharacterController missing");

            var roadGen = Object.FindAnyObjectByType<RoadGenerator>();
            Assert.IsNotNull(roadGen, "RoadGenerator missing");
            Assert.IsNotNull(roadGen.AsphaltMesh, "Road asphalt mesh not generated");
            Assert.GreaterOrEqual(roadGen.GetComponentsInChildren<MeshCollider>().Length, 2, "Road/sidewalk colliders missing");

            var vehicle = Object.FindAnyObjectByType<VehicleController>();
            Assert.IsNotNull(vehicle, "Hero VehicleController missing");
            Assert.IsNotNull(vehicle.GetComponent<Rigidbody>(), "Hero vehicle Rigidbody missing");
            Assert.AreEqual(4, vehicle.GetComponentsInChildren<WheelCollider>().Length, "Hero vehicle must have 4 WheelColliders");
        }
    }
}
