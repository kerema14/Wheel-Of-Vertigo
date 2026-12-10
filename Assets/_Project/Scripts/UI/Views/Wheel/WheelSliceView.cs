using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WheelOfVertigo.UI.Common;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>
    /// One hole of the wheel: an icon and a label under it, usually the reward's amount. The two are placed with anchors
    /// rather than a layout group. A slice without a label, like the bomb, lets its icon take the label's space too.
    /// </summary>
    public sealed class WheelSliceView : MonoBehaviour
    {
        private const string ContentName = "ui_rect_wheel_slice_content";
        private const string IconName = "ui_image_wheel_slice_icon_value";
        private const string AmountName = "ui_text_wheel_slice_amount_value";

        [Tooltip("Distance from the slot's bottom edge to the icon's, with an amount under the icon and with the icon alone.")]
        [SerializeField] private float _iconBottomWithAmount = 37f;
        [SerializeField] private float _iconBottomAlone = 16f;

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private RectTransform _content;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _amount;

        public RectTransform IconRect => _icon.rectTransform;

        public void Show(Sprite icon, string label)
        {
            bool hasLabel = !string.IsNullOrEmpty(label);
            _icon.sprite = icon;
            _amount.text = label;
            _amount.enabled = hasLabel;

            RectTransform iconRect = _icon.rectTransform;
            iconRect.offsetMin = new Vector2(iconRect.offsetMin.x, hasLabel ? _iconBottomWithAmount : _iconBottomAlone);
        }

        /// <param name="vibrato">How many times the slice wobbles.</param>
        /// <param name="elasticity">How far each wobble swings back past the slice's size, from 0 to 1.</param>
        public Tween Punch(float strength, float duration, int vibrato, float elasticity)
        {
            _content.DOKill(true);
            return _content.DOPunchScale(Vector3.one * strength, duration, vibrato, elasticity);
        }

        private void OnDisable() => _content.DOKill(true);

        private void OnValidate()
        {
            transform.AssignIfFound(ref _content, ContentName);
            transform.AssignIfFound(ref _icon, IconName);
            transform.AssignIfFound(ref _amount, AmountName);
        }
    }
}
