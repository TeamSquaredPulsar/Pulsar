// Author: Tuan
// Summary: Plays and reverses menu button hover animations as the pointer enters or leaves an interactable button.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pulsar.UI
{
    [RequireComponent(typeof(Button), typeof(Animator))]
    public class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private static readonly int s_DefaultState = Animator.StringToHash("Base Layer.ButtonAnimDefault");
        private static readonly int s_HoverInState = Animator.StringToHash("Base Layer.ButtonAnimIn");
        private static readonly int s_HoverOutState = Animator.StringToHash("Base Layer.ButtonAnimOut");

        private Button _button;
        private Animator _animator;
        private bool _pointerInside;
        private bool _isHovering;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _animator = GetComponent<Animator>();
        }

        private void OnDisable()
        {
            _pointerInside = false;
            _isHovering = false;

            if (_animator.isActiveAndEnabled)
            {
                _animator.Play(s_DefaultState, 0, 0f);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _pointerInside = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pointerInside = false;
        }

        private void LateUpdate()
        {
            bool hover = _pointerInside && _button.IsActive() && _button.IsInteractable();
            if (hover == _isHovering)
            {
                return;
            }

            AnimatorStateInfo current = _animator.GetCurrentAnimatorStateInfo(0);
            int previousState = hover ? s_HoverOutState : s_HoverInState;
            int nextState = hover ? s_HoverInState : s_HoverOutState;

            // The clips play opposite directions, so mirror the time to reverse from the current pose.
            float startTime = current.fullPathHash == previousState ? 1f - Mathf.Clamp01(current.normalizedTime) : 0f;
            _animator.Play(nextState, 0, startTime);
            _isHovering = hover;
        }
    }
}
