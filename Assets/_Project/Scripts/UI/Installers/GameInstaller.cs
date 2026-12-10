using UnityEngine;
using WheelOfVertigo.Core.Data;
using WheelOfVertigo.Core.Domain;
using WheelOfVertigo.Core.Saving;
using WheelOfVertigo.Core.Utils;
using WheelOfVertigo.UI.Presenters;
using WheelOfVertigo.UI.Views;

namespace WheelOfVertigo.UI.Installers
{
    /// <summary>
    /// Composition root: the one place that knows every concrete class. It builds the event bus, the session and the
    /// presenter from the config, gives the views what they need, and hands the views to the presenter as interfaces.
    /// It holds no game logic.
    /// </summary>
    public sealed partial class GameInstaller : MonoBehaviour
    {
        #region Fields

        [SerializeField] private GameConfig _config;

        [Tooltip("Mobile runs at 30 fps unless told otherwise, which makes the spin and the fly-in icons judder.")]
        [SerializeField, Range(30, 120)] private int _targetFrameRate = 60;

        [Header("Views")]
        [SerializeField] private WheelView _wheelView;
        [SerializeField] private ZoneBarView _zoneBarView;
        [SerializeField] private ZoneInfoView _zoneInfoView;
        [SerializeField] private RewardPanelView _rewardPanelView;
        [SerializeField] private WalletView _walletView;
        [SerializeField] private RewardFlyAnimator _rewardFlyAnimator;
        [SerializeField] private BombPopupView _bombPopupView;
        [SerializeField] private ExitConfirmPopupView _exitConfirmPopupView;
        [SerializeField] private UnlockPopupView _unlockPopupView;
        [SerializeField] private CashOutPopupView _cashOutPopupView;

        private GamePresenter _presenter;

        #endregion

        #region Unity Methods

        private void Awake()
        {
            Application.targetFrameRate = _targetFrameRate;

            var bus = new EventBus();
            ZoneRules rules = _config.CreateRules();
            Wallet wallet = _config.CreateWallet(new PlayerPrefsWalletStorage());
            ISlicePicker picker = new RandomSlicePicker(_config.Seed);
            WrapPickerForCheats(ref picker);
            var session = new GameSession(rules, new WheelFactory(rules), picker, wallet, _config.CreateContinueRules());

            // Views with buttons only publish on the bus; the others are given the data they display.
            _wheelView.Initialize(bus);
            _rewardPanelView.Initialize(bus);
            _bombPopupView.Initialize(bus);
            _exitConfirmPopupView.Initialize(bus);
            _unlockPopupView.Initialize(bus);
            _cashOutPopupView.Initialize(bus);
            _zoneBarView.Initialize(rules);
            _zoneInfoView.Initialize(rules);
            _walletView.Initialize(wallet);

            _presenter = new GamePresenter(
                session,
                bus,
                _wheelView,
                _zoneBarView,
                _zoneInfoView,
                _rewardPanelView,
                _walletView,
                _rewardFlyAnimator,
                _bombPopupView,
                _exitConfirmPopupView,
                _unlockPopupView,
                _cashOutPopupView);

            AddCheatMenu();
        }

        // Start runs after every view's Awake, so the views are laid out before the first run is shown.
        private void Start()
        {
            _presenter.Start();
        }

        private void OnDestroy()
        {
            // When Awake throws on bad config data, there is no presenter to dispose.
            _presenter?.Dispose();
        }

        #endregion

        #region Private Methods

        // Implemented in GameInstaller.Cheats.cs, which only compiles in the Editor and development builds.
        // In a release build these methods have no body, so the compiler removes the calls.
        partial void WrapPickerForCheats(ref ISlicePicker picker);

        partial void AddCheatMenu();

        #endregion
    }
}
