using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace NeonRhythm
{
    public class InputController : MonoBehaviour
    {
        [SerializeField] private float trackHalfWidth = 3.2f;
        [SerializeField] private float keyboardSpeed = 10.5f;

        private float _targetX;
        private bool _hasStartedDrag;
        private bool _isDraggingMouse;
        private int _activeTouchId = -1;
        private float _lastPointerScreenX;
        private bool _inputLocked;

        public float TargetX
        {
            get { return _targetX; }
        }

        public bool HasStartedDrag
        {
            get { return _hasStartedDrag; }
        }

        public void SetTrackHalfWidth(float halfWidth)
        {
            trackHalfWidth = Mathf.Max(1.0f, halfWidth);
            _targetX = Mathf.Clamp(_targetX, -trackHalfWidth, trackHalfWidth);
        }

        public void SetInputLocked(bool locked)
        {
            _inputLocked = locked;
            if (locked)
            {
                _activeTouchId = -1;
                _isDraggingMouse = false;
            }
        }

        public void ResetInput()
        {
            _targetX = 0f;
            _hasStartedDrag = false;
            _activeTouchId = -1;
            _isDraggingMouse = false;
            _inputLocked = false;
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            if (_inputLocked)
            {
                return;
            }

            bool handledTouch = HandleEnhancedTouch();
            if (!handledTouch)
            {
                HandleMouseFallback();
            }

            HandleKeyboardFallback();
            _targetX = Mathf.Clamp(_targetX, -trackHalfWidth, trackHalfWidth);
        }

        private bool HandleEnhancedTouch()
        {
            var touches = Touch.activeTouches;
            if (touches.Count == 0)
            {
                _activeTouchId = -1;
                return false;
            }

            for (int i = 0; i < touches.Count; i++)
            {
                Touch touch = touches[i];
                if (_activeTouchId == -1 && touch.phase == TouchPhase.Began)
                {
                    if (!IsPointerOverUI(touch.touchId))
                    {
                        _activeTouchId = touch.touchId;
                        _lastPointerScreenX = touch.screenPosition.x;
                        _hasStartedDrag = true;
                    }
                }

                if (touch.touchId == _activeTouchId)
                {
                    if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                    {
                        float screenX = touch.screenPosition.x;
                        float deltaX = screenX - _lastPointerScreenX;
                        _lastPointerScreenX = screenX;
                        ApplyScreenDelta(deltaX);
                    }
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        _activeTouchId = -1;
                    }

                    return true;
                }
            }

            return true;
        }

        private void HandleMouseFallback()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (!IsPointerOverUI(-1))
                {
                    _isDraggingMouse = true;
                    _lastPointerScreenX = mouse.position.ReadValue().x;
                    _hasStartedDrag = true;
                }
            }

            if (_isDraggingMouse && mouse.leftButton.isPressed)
            {
                float screenX = mouse.position.ReadValue().x;
                float deltaX = screenX - _lastPointerScreenX;
                _lastPointerScreenX = screenX;
                ApplyScreenDelta(deltaX);
            }

            if (mouse.leftButton.wasReleasedThisFrame)
            {
                _isDraggingMouse = false;
            }
        }

        private void HandleKeyboardFallback()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            float dir = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)
            {
                dir -= 1f;
            }

            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed)
            {
                dir += 1f;
            }

            if (Mathf.Abs(dir) > 0.01f)
            {
                _hasStartedDrag = true;
                _targetX += dir * keyboardSpeed * Time.deltaTime;
            }
        }

        private void ApplyScreenDelta(float deltaScreenX)
        {
            float screenWidth = Mathf.Max(320f, Screen.width);
            float trackWidth = trackHalfWidth * 2f;
            float sensitivity = GameSettingsSave.DragSensitivity;
            _targetX += (deltaScreenX / screenWidth) * trackWidth * 1.45f * sensitivity;
        }

        private static bool IsPointerOverUI(int pointerId)
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            if (pointerId >= 0)
            {
                return EventSystem.current.IsPointerOverGameObject(pointerId);
            }

            return EventSystem.current.IsPointerOverGameObject();
        }
    }
}
