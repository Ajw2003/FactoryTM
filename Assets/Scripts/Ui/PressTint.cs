namespace Ui
{
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.UI;

    /// <summary>Shows the theme's press colour while a touch button is held (ledger K4); the button's own input handler still runs.</summary>
    [RequireComponent(typeof(Image))]
    public class PressTint : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private Image _image;
        private Color _rest;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _rest = _image.color;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _rest = _image.color;
            _image.color = UiTheme.Instance.pressColor;
        }

        public void OnPointerUp(PointerEventData eventData) => _image.color = _rest;
    }
}
