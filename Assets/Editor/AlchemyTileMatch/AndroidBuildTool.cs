using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Giai đoạn 7: cài Player Settings cho Android (màn dọc, tên app, mã gói) và build APK.
    /// Menu Tools > Alchemy Tile Match > Build Android APK (Development) hoặc (Release).
    /// Development Build có bảng DEBUG; Release thì không.
    /// </summary>
    public static class AndroidBuildTool
    {
        public const string ProductName = "Alchemy Tile Match";
        public const string ApplicationId = "com.alchemytilematch.game";
        public const string OutputFolder = "Builds/Android";

        [MenuItem("Tools/Alchemy Tile Match/Apply Android Player Settings", priority = 50)]
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, ApplicationId);
            // Màn dọc cố định (xác nhận 29/11/2026), không xoay ngang.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            // Chỉ ARM64 (người dùng 04/12/2026): bỏ ARMv7 32-bit để APK nhẹ hơn ~25 MB; máy Android 32-bit rất cũ không cài được.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false; // APK để cài thử trực tiếp
            // Chỉ OpenGL ES 3 (07/12/2026): với Vulkan, bản Development sập ngay khi mở trên BlueStacks
            // (SIGSEGV trong vulkan.default.so, vk_common_SetDebugUtilsObjectNameEXT). Game 2D không cần Vulkan.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            // Dự án để mặc định ETC (ETC1): ảnh có alpha / kích thước lẻ bị lưu RGBA32 không nén (APK 258 MB, 04/12/2026).
            PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.ASTC, TextureCompressionFormat.ETC2 };
            AppIconInstaller.Apply(); // icon app (05/12/2026)
            UiArt.ConfigureQuality(); // ảnh Assets/Art nén ASTC trên Android (tránh RGBA32 không nén làm APK nặng)
            AssetDatabase.SaveAssets();
            Debug.Log($"[Build] Đã cài Player Settings Android: {ProductName}, {ApplicationId}, màn dọc.");
        }

        [MenuItem("Tools/Alchemy Tile Match/Build Android APK (Development)", priority = 51)]
        private static void BuildDevelopmentFromMenu() => Build(true);

        [MenuItem("Tools/Alchemy Tile Match/Build Android APK (Release)", priority = 52)]
        private static void BuildReleaseFromMenu() => Build(false);

        /// <summary>Lối vào dòng lệnh: build APK Development (có bảng DEBUG).</summary>
        public static void BatchBuildDevelopment()
        {
            if (!Build(true)) throw new Exception("[Build] Build APK thất bại, xem log phía trên.");
        }

        /// <summary>Lối vào dòng lệnh: build APK Release (không có bảng DEBUG).</summary>
        public static void BatchBuildRelease()
        {
            if (!Build(false)) throw new Exception("[Build] Build APK thất bại, xem log phía trên.");
        }

        /// <summary>Build APK với 5 scene đang bật trong Build Settings. Trả về true khi thành công.</summary>
        public static bool Build(bool development)
        {
            ApplyPlayerSettings();
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0 || !scenes[0].EndsWith("Boot.unity"))
            {
                Debug.LogError("[Build] Build Settings phải có Boot đứng đầu. Chạy Tools > Alchemy Tile Match > Build Scenes.");
                return false;
            }

            Directory.CreateDirectory(OutputFolder);
            string file = $"{OutputFolder}/AlchemyTileMatch_{(development ? "dev" : "release")}_{DateTime.Now:yyyyMMdd_HHmm}.apk";
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = file,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool ok = report.summary.result == BuildResult.Succeeded;
            if (ok) Debug.Log($"[Build] Thành công: {file} ({report.summary.totalSize / (1024f * 1024f):F1} MB).");
            else Debug.LogError($"[Build] Thất bại ({report.summary.result}), {report.summary.totalErrors} lỗi.");
            return ok;
        }
    }
}
