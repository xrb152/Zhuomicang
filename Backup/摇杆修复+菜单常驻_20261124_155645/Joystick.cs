using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Controls
{
    public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public event Action ON_FIRST_TOUCH;

        private const float _maxRadius = 60f;
        // 常驻底盘距屏幕左下角的距离（相对屏幕短边的比例）
        private const float _homeMarginRatio = 0.18f;

        [SerializeField] private GameObject _background, _handle;

        [HideInInspector] public bool IsTouched;
        [HideInInspector] public float Horizontal, Vertical;

        private Vector2 _touchPosition;
        private Touch _oneTouch;
        private bool _joystickVisibility;

        private RectTransform _backgroundRect;

        private void Awake()
        {
            if (_background != null)
                _backgroundRect = _background.GetComponent<RectTransform>();
        }

        private void Start()
        {
            RefreshVisibility();
        }

        public virtual void OnPointerDown(PointerEventData eventData)
        {
            ON_FIRST_TOUCH?.Invoke();

            _touchPosition = eventData.position;

            BeginTouch();
            Move();
        }

        public void OnDrag(PointerEventData eventData)
        {
#if UNITY_EDITOR
            if (eventData.IsPointerMoving())
            {
                _touchPosition = Input.mousePosition;

                BeginTouch();
                Move();
            }
#else
            if (eventData.IsPointerMoving() && eventData.pointerId == 0)
            {
                _oneTouch = Input.GetTouch(0);
                _touchPosition = _oneTouch.position;

                BeginTouch();
                Move();
            }
#endif
        }

        private void OnDisable()
        {
            OnPointerUp(null);
        }

        public virtual void OnPointerUp(PointerEventData eventData)
        {
            IsTouched = false;
            Horizontal = 0f;
            Vertical = 0f;

            RefreshVisibility();
        }

        /// <summary>首次按下：动态模式下把底盘摆到手指处；显示模式下底盘保持常驻位置。</summary>
        private void BeginTouch()
        {
            if (IsTouched)
                return;

            IsTouched = true;

            _background.SetActive(true);
            _handle.SetActive(true);

            if (_joystickVisibility == false)
                _background.transform.position = _touchPosition;

            _handle.transform.position = _touchPosition;
        }

        private void Move()
        {
            _handle.transform.position = _touchPosition;
            _handle.transform.localPosition = Vector2.ClampMagnitude(_handle.transform.localPosition, _maxRadius);

            Horizontal = _handle.transform.localPosition.x / _maxRadius;
            Vertical = _handle.transform.localPosition.y / _maxRadius;
        }

        /// <summary>
        /// 摇杆显示模式。
        /// true  = 常驻：底盘固定在屏幕底部居中常显，手柄跟手（设置里的「固定摇杆」）。
        /// false = 动态：按在哪里就在哪里出现，松手消失（默认，画面更干净）。
        /// </summary>
        public void JoystickVisibility(bool value)
        {
            _joystickVisibility = value;

            RefreshVisibility();
        }

        public void SetEnabled(bool value)
        {
            enabled = value;

            RefreshVisibility();
        }

        /// <summary>按当前模式刷新显隐：常驻模式底盘常显且手柄归中；动态模式全部隐藏。</summary>
        private void RefreshVisibility()
        {
            if (_joystickVisibility && enabled && !IsTouched)
            {
                _background.SetActive(true);

                if (_backgroundRect != null)
                    _backgroundRect.anchoredPosition = HomePosition();

                _handle.SetActive(true);
                _handle.transform.position = _background.transform.position;

                Horizontal = 0f;
                Vertical = 0f;

                return;
            }

            if (!_joystickVisibility)
            {
                _background.SetActive(false);
                _handle.SetActive(false);
            }
        }

        private Vector2 HomePosition()
        {
            var parent = _backgroundRect != null ? _backgroundRect.parent as RectTransform : null;

            var width = parent != null && parent.rect.width > 1f ? parent.rect.width : 1080f;
            var height = parent != null && parent.rect.height > 1f ? parent.rect.height : 1920f;

            var margin = Mathf.Max(Mathf.Min(width, height) * _homeMarginRatio, 120f);

            // 高度沿用左下角的距离，水平方向居中
            return new Vector2(width * 0.5f, margin);
        }
    }
}
