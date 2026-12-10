using System;
using System.Collections.Generic;
using UnityEngine;

namespace WheelOfVertigo.Core.Data
{
    /// <summary>One slice of a wheel, edited inside a WheelConfig asset.</summary>
    [Serializable]
    public struct SliceData
    {
        [Tooltip("What the slice is and does: a slice kind asset, such as slice_kind_reward or slice_kind_bomb.")]
        [SerializeField] private SliceKind _kind;
        [SerializeField] private RewardDefinition _reward;   // only used by kinds that give a reward
        [SerializeField, Min(1)] private int _baseAmount;    // amount at zone 1; grows per zone

        public SliceData(SliceKind kind, RewardDefinition reward, int baseAmount)
        {
            _kind = kind;
            _reward = reward;
            _baseAmount = baseAmount;
        }

        public SliceKind Kind => _kind;
        public RewardDefinition Reward => _reward;
        public int BaseAmount => _baseAmount;
    }

    /// <summary>
    /// Everything one wheel needs: its art, its title and its 8 slices. Read-only at runtime,
    /// so the asset never changes while the game is playing.
    /// </summary>
    [CreateAssetMenu(menuName = "Wheel Of Vertigo/Wheel Config", fileName = "wheel_")]
    public class WheelConfig : ScriptableObject
    {
        public const int SliceCount = 8;   // matches the 8 holes in the wheel art

        [Header("Visuals")]
        [SerializeField] private Sprite _baseSprite;
        [SerializeField] private Sprite _indicatorSprite;
        [SerializeField] private string _title = "SPIN";
        [SerializeField] private Color _titleColor = Color.white;
        [SerializeField] private string _subtitle = "Up To x10 Rewards";

        [Header("Content")]
        [SerializeField] private SliceData[] _slices = new SliceData[SliceCount];

        public Sprite BaseSprite => _baseSprite;
        public Sprite IndicatorSprite => _indicatorSprite;
        public string Title => _title;
        public Color TitleColor => _titleColor;
        public string Subtitle => _subtitle;
        public IReadOnlyList<SliceData> Slices => _slices;
    }
}
