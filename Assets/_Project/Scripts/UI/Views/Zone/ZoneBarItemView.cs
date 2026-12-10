using TMPro;
using UnityEngine;
using WheelOfVertigo.UI.Common;

namespace WheelOfVertigo.UI.Views
{
    /// <summary>One number cell of the zone bar. Cells are reused as the bar scrolls.</summary>
    public sealed class ZoneBarItemView : MonoBehaviour
    {
        #region Constants

        private const string NUMBER_NAME = "ui_text_zone_bar_item_number_value";

        #endregion

        #region Fields

        [SerializeField] private TMP_Text _number;

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            transform.AssignIfFound(ref _number, NUMBER_NAME);
        }

        #endregion

        #region Public Methods

        public void Show(int zone, Color color)
        {
            _number.enabled = zone > 0;
            _number.text = zone.ToString();
            _number.color = color;
        }

        #endregion
    }
}
