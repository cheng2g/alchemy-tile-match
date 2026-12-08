using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>
    /// Bảng của mọi popup phải neo giữa màn hình: neo mép trên làm popup bị cao trên điện thoại dài hơn 9:16 (08/12/2026).
    /// </summary>
    public sealed class PopupLayoutTests
    {
        [Test]
        public void EveryPopupPanel_IsAnchoredToScreenCenter()
        {
            var center = new Vector2(0.5f, 0.5f);
            var wrong = new List<string>();
            int checkedCount = 0;
            foreach (string name in new[] { "Boot", "MainMenu", "Gameplay", "Workshop", "Store", "Ranking" })
            {
                EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity", OpenSceneMode.Single);
                foreach (PopupAnimator animator in Object.FindObjectsByType<PopupAnimator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var panel = (RectTransform)new SerializedObject(animator).FindProperty("panel").objectReferenceValue;
                    checkedCount++;
                    if (panel.anchorMin != center || panel.anchorMax != center)
                        wrong.Add($"{name}: {animator.transform.parent.name}/{panel.name}");
                }
            }
            Assert.Greater(checkedCount, 10, "phải tìm thấy popup trong các scene");
            Assert.IsEmpty(wrong, "Popup chưa neo giữa:\n" + string.Join("\n", wrong));
        }
    }
}
