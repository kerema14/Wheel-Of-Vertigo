using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.UI.Common;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>
    /// One zone info card: the next zone of its zone type and, when that zone has one, the reward waiting there.
    /// Each zone type's card is a variant of the card prefab that names its <see cref="ZoneDefinition"/>.
    /// </summary>
    public sealed class ZoneInfoCardView : MonoBehaviour
    {
        #region Constants

        private const string CONTENT_NAME = "ui_rect_zone_info_card_content";
        private const string ZONE_TEXT_NAME = "ui_text_zone_info_card_zone_value";
        private const string REWARD_NAME = "ui_rect_zone_info_card_reward";
        private const string REWARD_ICON_NAME = "ui_image_zone_info_card_reward_value";

        private const int LOOP_FOREVER = -1;   // DOTween's loop count for a loop that never ends

        #endregion

        #region Fields

        [Tooltip("The zone type this card is about.")]
        [SerializeField] private ZoneDefinition _zone;
        [SerializeField, Min(1f)] private float _pulseScale = 1.08f;
        [SerializeField, Min(0.05f)] private float _pulseDuration = 0.5f;
        [SerializeField] private Ease _pulseEase = Ease.InOutSine;

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private RectTransform _content;
        [SerializeField] private TMP_Text _zoneText;
        [SerializeField] private RectTransform _reward;
        [SerializeField] private Image _rewardIcon;

        #endregion

        #region Properties

        public ZoneDefinition Zone { get { return _zone; } }

        #endregion

        #region Unity Methods

        private void OnDisable()
        {
            _content.DOKill();
        }

        private void OnValidate()
        {
            transform.AssignIfFound(ref _content, CONTENT_NAME);
            transform.AssignIfFound(ref _zoneText, ZONE_TEXT_NAME);
            transform.AssignIfFound(ref _reward, REWARD_NAME);
            transform.AssignIfFound(ref _rewardIcon, REWARD_ICON_NAME);
        }

        #endregion

        #region Public Methods

        public void Show(int zone, Sprite reward = null)
        {
            _zoneText.text = zone.ToString();
            _rewardIcon.sprite = reward;
            bool hasReward = reward;
            _reward.gameObject.SetActive(hasReward);   // without a reward, the number takes its place
        }

        /// <summary>Pulses the card while the player stands in a zone of its type. The content pulses, not the root.</summary>
        public void SetHighlighted(bool highlighted)
        {
            _content.DOKill();
            _content.localScale = Vector3.one;

            if (highlighted)
            {
                _content.DOScale(Vector3.one * _pulseScale, _pulseDuration).SetEase(_pulseEase).SetLoops(LOOP_FOREVER, LoopType.Yoyo);
            }
        }

        #endregion
    }
}
