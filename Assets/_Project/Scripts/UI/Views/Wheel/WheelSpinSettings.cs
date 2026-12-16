using DG.Tweening;
using UnityEngine;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>
    /// How the wheel moves: every number its animations use. Kept apart from the game data so animators can tune feel
    /// without touching rules.
    /// </summary>
    [CreateAssetMenu(menuName = "Wheel Of Vertigo/Wheel Spin Settings", fileName = "wheel_spin_settings")]
    public class WheelSpinSettings : ScriptableObject
    {
        #region Fields

        [Header("Spin")]
        [SerializeField, Min(0.5f)] private float _spinDuration = 4f;
        [SerializeField, Min(1)] private int _fullTurns = 4;
        [SerializeField] private Ease _spinEase = Ease.OutQuart;
        [Tooltip("How far from the slice centre the wheel may stop, as a fraction of half a slice.")]
        [SerializeField, Range(0f, 0.9f)] private float _landingJitter = 0.6f;

        [Header("Indicator")]
        [SerializeField] private float _indicatorTickAngle = 18f;
        [SerializeField, Min(0.01f)] private float _indicatorTickDuration = 0.12f;
        [SerializeField] private Ease _indicatorTickEase = Ease.OutQuad;

        [Header("Slice punch")]
        [Tooltip("How many times a punched slice wobbles, for the win and refresh punches alike.")]
        [SerializeField, Min(1)] private int _slicePunchVibrato = 6;
        [Tooltip("How far each wobble swings back past the slice's size: 0 not at all, 1 as far as the punch.")]
        [SerializeField, Range(0f, 1f)] private float _slicePunchElasticity = 0.6f;
        [SerializeField, Min(0f)] private float _winPunchScale = 0.35f;
        [SerializeField, Min(0.05f)] private float _winPunchDuration = 0.45f;
        [Tooltip("The lighter punch that runs across every slice when the wheel's amounts grow.")]
        [SerializeField, Min(0f)] private float _refreshPunchScale = 0.14f;
        [SerializeField, Min(0.05f)] private float _refreshPunchDuration = 0.27f;
        [Tooltip("Delay between one slice's refresh punch and the next, so the pulse travels round the wheel.")]
        [SerializeField, Min(0f)] private float _refreshPunchStagger = 0.03f;

        [Header("Bomb")]
        [SerializeField, Min(0.05f)] private float _bombShakeDuration = 0.6f;
        [SerializeField, Min(0f)] private float _bombShakeStrength = 25f;
        [SerializeField, Min(1)] private int _bombShakeVibrato = 30;

        [Header("Tier change")]
        [SerializeField, Min(0.05f)] private float _tierChangeShrinkDuration = 0.25f;
        [SerializeField] private Ease _tierChangeShrinkEase = Ease.InBack;
        [SerializeField, Min(0.05f)] private float _tierChangeGrowDuration = 0.35f;
        [SerializeField] private Ease _tierChangeGrowEase = Ease.OutBack;

        #endregion

        #region Properties

        public float SpinDuration { get { return _spinDuration; } }
        public int FullTurns { get { return _fullTurns; } }
        public Ease SpinEase { get { return _spinEase; } }
        public float LandingJitter { get { return _landingJitter; } }
        public float IndicatorTickAngle { get { return _indicatorTickAngle; } }
        public float IndicatorTickDuration { get { return _indicatorTickDuration; } }
        public Ease IndicatorTickEase { get { return _indicatorTickEase; } }
        public int SlicePunchVibrato { get { return _slicePunchVibrato; } }
        public float SlicePunchElasticity { get { return _slicePunchElasticity; } }
        public float WinPunchScale { get { return _winPunchScale; } }
        public float WinPunchDuration { get { return _winPunchDuration; } }
        public float RefreshPunchScale { get { return _refreshPunchScale; } }
        public float RefreshPunchDuration { get { return _refreshPunchDuration; } }
        public float RefreshPunchStagger { get { return _refreshPunchStagger; } }
        public float BombShakeDuration { get { return _bombShakeDuration; } }
        public float BombShakeStrength { get { return _bombShakeStrength; } }
        public int BombShakeVibrato { get { return _bombShakeVibrato; } }
        public float TierChangeShrinkDuration { get { return _tierChangeShrinkDuration; } }
        public Ease TierChangeShrinkEase { get { return _tierChangeShrinkEase; } }
        public float TierChangeGrowDuration { get { return _tierChangeGrowDuration; } }
        public Ease TierChangeGrowEase { get { return _tierChangeGrowEase; } }

        #endregion
    }
}
