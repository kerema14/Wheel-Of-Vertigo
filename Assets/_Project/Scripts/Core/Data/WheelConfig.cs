using System;
using System.Collections.Generic;
using UnityEngine;

namespace WheelOfVertigo.Core.Data
{
    /// <summary>One slice of a wheel, edited inside a WheelConfig asset.</summary>
    [Serializable]
    public struct SliceData
    {
        #region Fields

        [Tooltip("What the slice is and does: a slice kind asset, such as slice_kind_reward or slice_kind_bomb.")]
        [SerializeField] private SliceKind _kind;
        [Tooltip("What the slice gives. Kinds that give nothing, like the bomb, ignore it.")]
        [SerializeField] private RewardDefinition _reward;
        [Tooltip("How much of the reward the slice gives at zone 1. It grows every zone.")]
        [SerializeField, Min(1)] private int _baseAmount;

        #endregion

        #region Properties

        public SliceKind Kind { get { return _kind; } }
        public RewardDefinition Reward { get { return _reward; } }
        public int BaseAmount { get { return _baseAmount; } }

        #endregion

        #region Constructors

        public SliceData(SliceKind kind, RewardDefinition reward, int baseAmount)
        {
            _kind = kind;
            _reward = reward;
            _baseAmount = baseAmount;
        }

        #endregion
    }

    /// <summary>
    /// Everything one wheel needs: its art, its title and its 8 slices. Read-only at runtime,
    /// so the asset never changes while the game is playing.
    /// </summary>
    [CreateAssetMenu(menuName = "Wheel Of Vertigo/Wheel Config", fileName = "wheel_")]
    public class WheelConfig : ScriptableObject
    {
        #region Constants

        public const int SLICE_COUNT = 8;   // the wheel art has 8 holes

        #endregion

        #region Fields

        [Header("Visuals")]
        [SerializeField] private Sprite _baseSprite;
        [SerializeField] private Sprite _indicatorSprite;
        [SerializeField] private string _title = "SPIN";
        [SerializeField] private Color _titleColor = Color.white;
        [SerializeField] private string _subtitle = "Up To x10 Rewards";

        [Header("Content")]
        [SerializeField] private SliceData[] _slices = new SliceData[SLICE_COUNT];

        #endregion

        #region Properties

        public Sprite BaseSprite { get { return _baseSprite; } }
        public Sprite IndicatorSprite { get { return _indicatorSprite; } }
        public string Title { get { return _title; } }
        public Color TitleColor { get { return _titleColor; } }
        public string Subtitle { get { return _subtitle; } }
        public IReadOnlyList<SliceData> Slices { get { return _slices; } }

        #endregion
    }
}
