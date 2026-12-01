using UnityEditor;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>Tạo Assets/Resources/GameFeelConfig.asset (thông số animation, docs/ANIMATION_SPEC.md) nếu chưa có; không ghi đè số đã chỉnh.</summary>
    public static class GameFeelConfigAsset
    {
        public const string AssetPath = "Assets/Resources/" + GameFeelConfig.ResourcePath + ".asset";

        public static GameFeelConfig Ensure()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameFeelConfig>(AssetPath);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<GameFeelConfig>();
            AssetDatabase.CreateAsset(config, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GameFeel] Đã tạo {AssetPath} với thông số mặc định của ANIMATION_SPEC.");
            return config;
        }
    }
}
