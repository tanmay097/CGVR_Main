# Build guides

## macOS (current target)
**AlgoXR ▸ Setup ▸ Build macOS (Universal)** writes `Builds/macOS/AlgoXR.app` (Intel and Apple silicon, Mono).
Desktop and VR (XR Device Simulator) work in the app. AR shows the fallback dialog, because AR needs the Editor (XR Simulation) or a phone.

## Android AR (if you get an ARCore phone)
1. **Unity Hub ▸ Installs ▸ 6000.6.12f1 ▸ Add modules ▸ Android Build Support** (with OpenJDK, SDK and NDK).
2. **Package Manager ▸ Install by name:** `com.unity.xr.arcore` (same major version as AR Foundation, 6.x).
3. **File ▸ Build Profiles ▸ Android ▸ Switch Platform.**
4. **Project Settings ▸ XR Plug-in Management ▸ Android tab:** tick **Google ARCore**. Leave
   "Initialize XR on Startup" **off** (the AR scene starts XR itself).
5. **Project Settings ▸ XR Plug-in Management ▸ Project Validation:** click **Fix All**.
6. **Player ▸ Other Settings:**
   - Scripting Backend **IL2CPP**, Target Architectures **ARM64** only
   - Graphics APIs: **OpenGLES3** first (or Vulkan), Auto Graphics API off if validation asks
   - Minimum API Level **Android 7.0 (API 24)** or higher, Target API level automatic
   - Package name e.g. `com.cgvr.algoxr`
7. **Build Profiles ▸ Scene list:** `MainMenu`, `Desktop`, `AR` (VR isn't needed on a phone).
8. Phone: Developer options ▸ USB debugging on; install *Google Play Services for AR*. **Build And Run**.
9. Performance: the Mobile URP asset is already assigned to the Mobile quality level. 50×50 grids stay at about 10 draw calls.

## Meta Quest VR (if you get a headset)
1. Android Build Support as above, plus **Package Manager:** `com.unity.xr.openxr`.
2. **XR Plug-in Management ▸ Android:** tick **OpenXR**, then under OpenXR enable the **Meta Quest Support** feature group
   and add the **Oculus Touch Controller Profile** interaction profile.
3. Turn **Initialize XR on Startup** on for Android in this build profile (the VR scene expects XR running), and untick ARCore.
4. Player: IL2CPP, ARM64, minimum API 29 (Quest requirement), Vulkan or GLES3.
5. Remove or disable the `XR Device Simulator` object in the VR scene for the headset build.
6. Headset in Developer Mode (Meta Horizon app), USB-C cable, **Build And Run**.
   Note: Quest Link isn't available on macOS, so testing on the headset means building an APK.
