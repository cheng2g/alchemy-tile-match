using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Gán icon app (05/12/2026): ảnh Assets/Art/AppIcon/ICON_App.png cho Default Icon và Android Legacy/Round;
    /// Adaptive (Android 8+) dùng nền ICON_App_AdaptiveBackground (tranh thu 72% giữa, viền mờ) + lớp trước trong suốt.
    /// Gọi tự động trong AndroidBuildTool.ApplyPlayerSettings, hoặc menu Tools > Alchemy Tile Match > Apply App Icon.
    /// </summary>
    public static class AppIconInstaller
    {
        private const string Folder = "Assets/Art/AppIcon/";
        private const string IconPath = Folder + "ICON_App.png";
        private const string AdaptiveBackgroundPath = Folder + "ICON_App_AdaptiveBackground.png";
        private const string AdaptiveForegroundPath = Folder + "ICON_App_AdaptiveForeground.png";

        [MenuItem("Tools/Alchemy Tile Match/Apply App Icon", priority = 49)]
        public static void Apply()
        {
            Texture2D icon = Import(IconPath);
            Texture2D adaptiveBackground = Import(AdaptiveBackgroundPath);
            Texture2D adaptiveForeground = Import(AdaptiveForegroundPath);
            if (icon == null)
            {
                Debug.LogError($"[AppIcon] Không tìm thấy {IconPath}.");
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            // Unity 6 đánh dấu Legacy/Round là cũ, nhưng minSdk 25 (Android 7.1) chưa có Adaptive Icon nên vẫn cần.
#pragma warning disable CS0618
            SetAndroid(AndroidPlatformIconKind.Legacy, icon);
            SetAndroid(AndroidPlatformIconKind.Round, icon);
#pragma warning restore CS0618
            if (adaptiveBackground != null)
                SetAndroid(AndroidPlatformIconKind.Adaptive, adaptiveBackground, adaptiveForeground);
            else
                Debug.LogError($"[AppIcon] Thiếu {AdaptiveBackgroundPath}, bỏ qua Adaptive Icon.");

            AssetDatabase.SaveAssets();
            Debug.Log("[AppIcon] Đã gán icon app (Default + Android Legacy/Round/Adaptive).");
        }

        /// <summary>Lối vào dòng lệnh (batchmode).</summary>
        public static void BatchApply() => Apply();

        private static void SetAndroid(PlatformIconKind kind, params Texture2D[] layers)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (PlatformIcon slot in icons)
                for (int i = 0; i < slot.maxLayerCount && i < layers.Length; i++)
                    slot.SetTexture(layers[i], i);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        /// <summary>Import ảnh icon: không mipmap, không nén (Unity tự thu nhỏ theo từng cỡ icon khi build).</summary>
        private static Texture2D Import(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                bool changed = importer.textureType != TextureImporterType.Default
                               || importer.mipmapEnabled
                               || importer.textureCompression != TextureImporterCompression.Uncompressed
                               || importer.npotScale != TextureImporterNPOTScale.None
                               || !importer.alphaIsTransparency;
                if (changed)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
