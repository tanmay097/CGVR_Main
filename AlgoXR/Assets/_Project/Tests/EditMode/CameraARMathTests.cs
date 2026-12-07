using AlgoXR.Core;
using NUnit.Framework;
using UnityEngine;

namespace AlgoXR.Tests
{
    /// <summary>Camera AR: matching the Unity camera's field of view to the cropped video.</summary>
    public class CameraARMathTests
    {
        [Test]
        public void SameAspect_KeepsTheVideoFov()
        {
            Assert.AreEqual(48f, CameraARSettings.VisibleVerticalFov(48f, 16f / 9f, 16f / 9f), 1e-3f);
        }

        [Test]
        public void NarrowerWindow_CropsTheSides_SoVerticalFovIsUnchanged()
        {
            Assert.AreEqual(48f, CameraARSettings.VisibleVerticalFov(48f, 16f / 9f, 4f / 3f), 1e-3f);
        }

        [Test]
        public void WiderWindow_CropsTopAndBottom_SoVerticalFovShrinks()
        {
            // 4:3 video in a 16:9 window: tan(v'/2) = tan(30°) · (4/3) / (16/9) = tan(30°) · 0.75.
            float expected = 2f * Mathf.Atan(Mathf.Tan(30f * Mathf.Deg2Rad) * 0.75f) * Mathf.Rad2Deg;
            float fov = CameraARSettings.VisibleVerticalFov(60f, 4f / 3f, 16f / 9f);
            Assert.AreEqual(expected, fov, 1e-3f);
            Assert.Less(fov, 60f);
        }

        [Test]
        public void Settings_RoundTripThroughJson()
        {
            var s = new CameraARSettings { boardX = 0.12f, cameraTilt = 41f, preferredDevice = "iPhone Camera" };
            var back = JsonUtility.FromJson<CameraARSettings>(JsonUtility.ToJson(s));
            Assert.AreEqual(0.12f, back.boardX, 1e-6f);
            Assert.AreEqual(41f, back.cameraTilt, 1e-6f);
            Assert.AreEqual("iPhone Camera", back.preferredDevice);
        }
    }
}
