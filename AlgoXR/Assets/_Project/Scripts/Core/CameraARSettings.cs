using System;
using UnityEngine;

namespace AlgoXR.Core
{
    /// <summary>
    /// Calibration and look settings for Camera AR mode: the iPhone (Continuity Camera)
    /// or any webcam supplies the live background, and these values describe where
    /// that real camera is relative to the table so the virtual board lines up.
    ///
    /// World convention: the TABLE is the plane y = 0. The virtual camera sits at
    /// (0, cameraHeight, 0), looks along +z and is tilted down by cameraTilt. The board
    /// lies on the table at (boardX, boardLift, boardDistance), turned by boardYaw.
    /// Saved to PlayerPrefs, so the calibration survives restarts.
    /// </summary>
    [Serializable]
    public sealed class CameraARSettings
    {
        public const string PrefsKey = "AlgoXR.CameraAR.v1";

        [Header("Real camera (match the phone on its stand)")]
        public float cameraHeight = 0.40f;   // metres above the table
        public float cameraTilt = 35f;       // degrees looking down
        public float cameraRoll = 0f;        // degrees, if the phone isn't level
        public float verticalFov = 48f;      // degrees, of the full video frame

        [Header("Board on the table")]
        public float boardX = 0f;            // metres, + is right
        public float boardDistance = 0.60f;  // metres in front of the camera
        public float boardYaw = 0f;          // degrees
        public float boardSize = 0.30f;      // metres (edge length)
        public float boardLift = 0f;         // metres above the table

        [Header("Look")]
        public bool showTableGrid = true;
        public bool showBoardBase = true;
        public bool mirrorVideo = false;
        public float videoBrightness = 1f;   // 0.2 – 1
        public float lightIntensity = 1.25f;
        public string preferredDevice = string.Empty;

        public CameraARSettings Clone() => (CameraARSettings)MemberwiseClone();

        public static CameraARSettings Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return new CameraARSettings();
            try
            {
                return JsonUtility.FromJson<CameraARSettings>(json) ?? new CameraARSettings();
            }
            catch (ArgumentException)
            {
                return new CameraARSettings();
            }
        }

        public static bool HasSaved => PlayerPrefs.HasKey(PrefsKey);

        public void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// The Unity camera's vertical field of view that matches the video on screen.
        /// The video is scaled to FILL the window (like a phone camera app): if the
        /// window is wider than the video, the top and bottom are cropped, so the
        /// visible vertical angle shrinks: tan(v'/2) = tan(v/2) · videoAspect / screenAspect.
        /// </summary>
        public static float VisibleVerticalFov(float videoVerticalFov, float videoAspect, float screenAspect)
        {
            if (videoAspect <= 0f || screenAspect <= 0f || screenAspect <= videoAspect)
            {
                return videoVerticalFov; // full height visible (sides cropped instead)
            }
            float halfTan = Mathf.Tan(videoVerticalFov * 0.5f * Mathf.Deg2Rad) * videoAspect / screenAspect;
            return 2f * Mathf.Atan(halfTan) * Mathf.Rad2Deg;
        }
    }
}
