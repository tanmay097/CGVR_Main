// -----------------------------------------------------------------------------
// SetupSmokeTests.cs
// Proves the Unity Test Framework + the AlgoXR.Tests.EditMode assembly are wired
// up correctly. Real algorithm tests (Deliverable 6) will replace/extend this.
//
// Run: Window ▸ General ▸ Test Runner ▸ EditMode tab ▸ Run All.
// -----------------------------------------------------------------------------
using NUnit.Framework;
using UnityEngine;

namespace AlgoXR.Tests
{
    public class SetupSmokeTests
    {
        [Test]
        public void TestRunner_IsConfigured()
        {
            Assert.Pass("AlgoXR.Tests.EditMode assembly compiled and ran.");
        }

        [Test]
        public void Vector2Int_SupportsGridCoordinateMaths()
        {
            // Grid cells are addressed with Vector2Int throughout AlgoXR, so this
            // confirms the test assembly can use UnityEngine value types.
            var start = new Vector2Int(2, 3);
            var delta = new Vector2Int(5, 1);
            Assert.AreEqual(new Vector2Int(7, 4), start + delta);
        }
    }
}
