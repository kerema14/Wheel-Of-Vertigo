using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WheelOfVertigo.Core.Data;

namespace WheelOfVertigo.Tests
{
    /// <summary>
    /// Builds throwaway zone definitions, wheels, slice kinds and rewards for tests. Fields are set through SerializedObject,
    /// as the inspector does, so the definitions need no setters just for testing. Call <see cref="DestroyAll"/> in TearDown.
    /// </summary>
    public sealed class TestZones
    {
        #region Fields

        private readonly List<Object> _created = new List<Object>();

        #endregion

        #region Properties

        /// <summary>One reward kind and one bomb kind (without an icon) for every wheel, like the game's two kind assets.</summary>
        public RewardSliceKind RewardKind { get; }
        public BombSliceKind BombKind { get; }

        #endregion

        #region Constructors

        public TestZones()
        {
            RewardKind = CreateKind<RewardSliceKind>();
            BombKind = CreateBombKind(null);
        }

        #endregion

        #region Public Methods

        public SliceData RewardSlice(RewardDefinition reward, int baseAmount)
        {
            return new SliceData(RewardKind, reward, baseAmount);
        }

        public SliceData BombSlice()
        {
            return new SliceData(BombKind, null, 1);
        }

        public ZoneDefinition Create(string name, int interval, params RewardDefinition[] unlocks)
        {
            return Create(name, interval, null, unlocks);
        }

        public ZoneDefinition Create(string name, int interval, WheelConfig wheel, params RewardDefinition[] unlocks)
        {
            var zone = ScriptableObject.CreateInstance<ZoneDefinition>();
            zone.name = name;

            var so = new SerializedObject(zone);
            so.FindProperty("_interval").intValue = interval;
            so.FindProperty("_wheel").objectReferenceValue = wheel;
            SerializedProperty list = so.FindProperty("_unlocks");
            list.arraySize = unlocks.Length;
            for (int i = 0; i < unlocks.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = unlocks[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            _created.Add(zone);
            return zone;
        }

        public WheelConfig CreateWheel(string name, params SliceData[] slices)
        {
            var wheel = ScriptableObject.CreateInstance<WheelConfig>();
            wheel.name = name;

            var so = new SerializedObject(wheel);
            SerializedProperty list = so.FindProperty("_slices");
            list.arraySize = slices.Length;
            for (int i = 0; i < slices.Length; i++)
            {
                SerializedProperty slice = list.GetArrayElementAtIndex(i);
                slice.FindPropertyRelative("_kind").objectReferenceValue = slices[i].Kind;
                slice.FindPropertyRelative("_reward").objectReferenceValue = slices[i].Reward;
                slice.FindPropertyRelative("_baseAmount").intValue = slices[i].BaseAmount;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            _created.Add(wheel);
            return wheel;
        }

        public RewardDefinition CreateReward(string name, Sprite icon = null)
        {
            var reward = ScriptableObject.CreateInstance<RewardDefinition>();
            reward.name = name;

            var so = new SerializedObject(reward);
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.ApplyModifiedPropertiesWithoutUndo();

            _created.Add(reward);
            return reward;
        }

        public T CreateKind<T>() where T : SliceKind
        {
            var kind = ScriptableObject.CreateInstance<T>();
            _created.Add(kind);
            return kind;
        }

        public BombSliceKind CreateBombKind(Sprite icon)
        {
            var kind = CreateKind<BombSliceKind>();

            var so = new SerializedObject(kind);
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.ApplyModifiedPropertiesWithoutUndo();

            return kind;
        }

        public Sprite CreateSprite(string name)
        {
            var texture = new Texture2D(1, 1);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), Vector2.zero);
            sprite.name = name;

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }

        public void DestroyAll()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        #endregion
    }
}
