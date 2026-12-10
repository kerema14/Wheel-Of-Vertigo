using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Utils;
using WheelOfVertigo.UI.Common;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>
    /// Shown when the wheel lands on the bomb. The player either pays to continue with the run's rewards,
    /// or restarts and loses them.
    /// </summary>
    public sealed class BombPopupView : PopupView, IBombPopupView
    {
        #region Constants

        private const string RESTART_BUTTON_NAME = "ui_button_popup_bomb_restart";
        private const string CONTINUE_BUTTON_NAME = "ui_button_popup_bomb_continue";
        private const string CONTINUE_ICON_NAME = "ui_image_button_popup_bomb_continue_icon_value";
        private const string CONTINUE_PRICE_NAME = "ui_text_button_popup_bomb_continue_price_value";
        private const string MESSAGE_NAME = "ui_text_popup_bomb_message_value";
        private const string ICON_NAME = "ui_image_popup_bomb_icon";

        #endregion

        #region Fields

        [Header("Icon shake")]
        [Tooltip("Waits for the popup to grow in before the bomb icon shakes.")]
        [SerializeField, Min(0f)] private float _iconShakeDelay = 0.2f;
        [SerializeField, Min(0.05f)] private float _iconShakeDuration = 0.6f;
        [Tooltip("How far the icon tilts each way, in degrees.")]
        [SerializeField, Min(0f)] private float _iconShakeAngle = 25f;
        [SerializeField, Min(1)] private int _iconShakeVibrato = 12;

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Image _continueIcon;
        [SerializeField] private TMP_Text _continuePrice;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private RectTransform _icon;

        #endregion

        #region Properties

        protected override string PopupId { get { return "bomb"; } }

        #endregion

        #region Unity Methods

        private void OnEnable()
        {
            _restartButton.onClick.AddListener(HandleRestartClicked);
            _continueButton.onClick.AddListener(HandleContinueClicked);
        }

        private void OnDisable()
        {
            _restartButton.onClick.RemoveListener(HandleRestartClicked);
            _continueButton.onClick.RemoveListener(HandleContinueClicked);
            _icon.DOKill(true);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            transform.AssignIfFound(ref _restartButton, RESTART_BUTTON_NAME);
            transform.AssignIfFound(ref _continueButton, CONTINUE_BUTTON_NAME);
            transform.AssignIfFound(ref _continueIcon, CONTINUE_ICON_NAME);
            transform.AssignIfFound(ref _continuePrice, CONTINUE_PRICE_NAME);
            transform.AssignIfFound(ref _message, MESSAGE_NAME);
            transform.AssignIfFound(ref _icon, ICON_NAME);
        }

        #endregion

        #region Public Methods

        /// <param name="continuesLeft">How many more continues the run may buy, to explain a disabled Continue button.</param>
        public void Show(RewardDefinition currency, int price, int balance, int continuesLeft, bool canContinue)
        {
            _continueIcon.sprite = currency.Icon;
            _continuePrice.text = AmountFormatter.Format(price);
            _continueButton.interactable = canContinue;

            string have = $"{AmountFormatter.Format(balance)} {currency.DisplayName}";
            if (canContinue)
            {
                _message.text = $"Pay to keep your rewards and spin this zone again.\nYou have {have}.";
            }
            else if (continuesLeft == 0)
            {
                _message.text = "No continues left this run.\nRestarting loses the rewards you collected.";
            }
            else
            {
                _message.text = $"Not enough {currency.DisplayName} to continue: you have {have}.\nRestarting loses the rewards you collected.";
            }

            Show();
        }

        #endregion

        #region Protected Methods

        protected override void OnShow()
        {
            _icon.DOKill(true);
            _icon.DOShakeRotation(_iconShakeDuration, Vector3.forward * _iconShakeAngle, _iconShakeVibrato)
                .SetDelay(_iconShakeDelay);
        }

        #endregion

        #region Private Methods

        private void HandleRestartClicked()
        {
            Bus.Publish(new RestartRequestedEvent());
        }

        private void HandleContinueClicked()
        {
            Bus.Publish(new ContinueRequestedEvent());
        }

        #endregion
    }
}
