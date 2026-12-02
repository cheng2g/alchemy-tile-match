using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>Một tab ngày (1–7) ở đáy màn Daily Tasks: cờ xanh, ngày đang xem là cờ vàng "NGÀY n"; dấu tích khi đã nhận hết, ổ khóa khi chưa tới.</summary>
    public sealed class DayTabView : MonoBehaviour
    {
        private static readonly Color NumberColor = Color.white;
        private static readonly Color SelectedColor = new Color(0.522f, 0.29f, 0.11f); // #854a1c

        [SerializeField] private Image pennant;
        [SerializeField] private Text number;
        [SerializeField] private GameObject checkMark;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private Button button;
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite selectedSprite;
        [SerializeField] private int normalFontSize;
        [SerializeField] private int selectedFontSize;

        public Button Button => button;

        public void Bind(int day, TaskDayState state, bool selected)
        {
            if (pennant != null) pennant.sprite = selected ? selectedSprite : normalSprite;
            if (number != null)
            {
                number.text = selected ? $"NGÀY\n{day}" : day.ToString();
                number.color = selected ? SelectedColor : NumberColor;
                number.fontSize = selected ? selectedFontSize : normalFontSize;
            }
            if (checkMark != null) checkMark.SetActive(state == TaskDayState.PastDone && !selected);
            if (lockIcon != null) lockIcon.SetActive(state == TaskDayState.Locked);
            if (button != null) button.interactable = state != TaskDayState.Locked;
        }
    }
}
