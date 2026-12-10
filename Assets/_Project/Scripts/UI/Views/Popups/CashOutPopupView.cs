using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.UI.Common;
using WheelOfVertigo.UI.Presenters;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>Shown when the player leaves the run: a summary of what they walked away with.</summary>
    public sealed class CashOutPopupView : PopupView, ICashOutPopupView
    {
        #region Constants

        private const string COLLECT_BUTTON_NAME = "ui_button_popup_cash_out_collect";
        private const string LIST_NAME = "ui_rect_popup_cash_out_list";

        #endregion

        #region Fields

        [SerializeField] private RewardEntryView _entryPrefab;

        [Header("References (set from the hierarchy in OnValidate)")]
        [SerializeField] private Button _collectButton;
        [SerializeField] private RectTransform _list;

        private readonly List<RewardEntryView> _entries = new List<RewardEntryView>();

        #endregion

        #region Properties

        protected override string PopupId { get { return "cash_out"; } }

        #endregion

        #region Unity Methods

        private void OnEnable()
        {
            _collectButton.onClick.AddListener(HandleCollectClicked);
        }

        private void OnDisable()
        {
            _collectButton.onClick.RemoveListener(HandleCollectClicked);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            transform.AssignIfFound(ref _collectButton, COLLECT_BUTTON_NAME);
            transform.AssignIfFound(ref _list, LIST_NAME);
        }

        #endregion

        #region Public Methods

        public void Show(IReadOnlyList<RewardStack> rewards)
        {
            for (int i = 0; i < rewards.Count; i++)
            {
                if (i == _entries.Count)
                {
                    _entries.Add(Instantiate(_entryPrefab, _list));
                }

                _entries[i].gameObject.SetActive(true);
                _entries[i].Bind(rewards[i].Reward.Icon, rewards[i].Amount);
            }

            for (int i = rewards.Count; i < _entries.Count; i++)
            {
                _entries[i].gameObject.SetActive(false);
            }

            Show();
        }

        #endregion

        #region Protected Methods

        protected override void OnShow()
        {
            foreach (RewardEntryView entry in _entries)
            {
                if (entry.gameObject.activeSelf)
                {
                    entry.PlayAppear();
                }
            }
        }

        #endregion

        #region Private Methods

        private void HandleCollectClicked()
        {
            Bus.Publish(new CollectRequestedEvent());
        }

        #endregion
    }
}
