using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WheelOfVertigo.UI.Common;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>Asks the player to confirm before leaving the run, so a stray tap on Exit doesn't end it.</summary>
    public sealed class ExitConfirmPopupView : PopupView, IExitConfirmPopupView
    {
        #region Constants

        private const string LEAVE_BUTTON_NAME = "ui_button_popup_exit_leave";
        private const string STAY_BUTTON_NAME = "ui_button_popup_exit_stay";
        private const string MESSAGE_NAME = "ui_text_popup_exit_message_value";

        #endregion

        #region Fields

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private Button _leaveButton;
        [SerializeField] private Button _stayButton;
        [SerializeField] private TMP_Text _message;

        #endregion

        #region Properties

        protected override string PopupId { get { return "exit"; } }

        #endregion

        #region Unity Methods

        private void OnEnable()
        {
            _leaveButton.onClick.AddListener(HandleLeaveClicked);
            _stayButton.onClick.AddListener(HandleStayClicked);
        }

        private void OnDisable()
        {
            _leaveButton.onClick.RemoveListener(HandleLeaveClicked);
            _stayButton.onClick.RemoveListener(HandleStayClicked);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            transform.AssignIfFound(ref _leaveButton, LEAVE_BUTTON_NAME);
            transform.AssignIfFound(ref _stayButton, STAY_BUTTON_NAME);
            transform.AssignIfFound(ref _message, MESSAGE_NAME);
        }

        #endregion

        #region Public Methods

        public void Show(int rewardCount)
        {
            _message.text = rewardCount switch
            {
                0 => "You haven't collected any rewards yet.\nLeave anyway?",
                1 => "Leave now and keep the reward you've collected?",
                _ => $"Leave now and keep the {rewardCount} rewards you've collected?",
            };
            Show();
        }

        #endregion

        #region Private Methods

        private void HandleLeaveClicked()
        {
            Bus.Publish(new LeaveConfirmedEvent());
        }

        private void HandleStayClicked()
        {
            Bus.Publish(new StayRequestedEvent());
        }

        #endregion
    }
}
