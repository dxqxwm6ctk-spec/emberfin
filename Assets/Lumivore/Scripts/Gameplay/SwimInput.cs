using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Lumivore
{
    /// <summary>Floating stick under the first thumb, dash on the right side. Keyboard, mouse and gamepad work too.</summary>
    public sealed class SwimInput
    {
        public Vector2 Stick { get; private set; } public bool Dash { get; private set; } public bool StickActive { get; private set; } public Vector2 Origin, Knob; int stickId = -1; public System.Func<Vector2> Override; public bool OverrideDash; bool buttonDash; float clickAt;
        public SwimInput() { if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable(); }
        public void PressDash() => buttonDash = true;
        public void Clear() { stickId = -1; Stick = Vector2.zero; Dash = buttonDash = StickActive = false; }
        public void Tick(Camera cam, Vector2 player)
        {
            Dash = buttonDash; buttonDash = false; Stick = Vector2.zero; StickActive = false; if (Override != null) { Stick = Override(); Dash = OverrideDash; OverrideDash = false; return; }
            var keys = Controls.Swim; if (keys != Vector2.zero) Stick = keys; if (Controls.Dash) Dash = true; if (Controls.Computer) { Pointer(cam, player); return; }
            float r = Screen.height * .13f; bool touched = false;
            foreach (var t in Touch.activeTouches)
            {
                touched = true; Controls.Touched(); if (t.began && EventSystem.current && EventSystem.current.IsPointerOverGameObject(t.touchId)) continue;
                if (t.began) { if (t.screenPosition.x < Screen.width * .55f && stickId < 0) { stickId = t.touchId; Origin = t.screenPosition; } else if (t.screenPosition.x >= Screen.width * .55f) Dash = true; }
                if (t.touchId == stickId) { Vector2 d = t.screenPosition - Origin; if (d.magnitude > r) Origin = t.screenPosition - d.normalized * r; Stick = Vector2.ClampMagnitude(d / r, 1); if (Stick.magnitude < .12f) Stick = Vector2.zero; Knob = t.screenPosition; StickActive = true; if (t.ended) { stickId = -1; StickActive = false; } }
            }
            if (!touched) { stickId = -1; Click(cam, player); }
        }
        /// <summary>A real mouse: hold left to swim toward it, right to dash.</summary>
        void Click(Camera cam, Vector2 player) { var m = Mouse.current; if (m == null) return; if (m.leftButton.isPressed && !(EventSystem.current && EventSystem.current.IsPointerOverGameObject())) Toward(cam, player, m.position.ReadValue()); if (m.rightButton.wasPressedThisFrame) Dash = true; }
        /// <summary>A mouse that arrives as a finger: hold to swim toward it, click right, or twice, to dash.</summary>
        void Pointer(Camera cam, Vector2 player)
        {
            if (Touch.activeTouches.Count == 0) { stickId = -1; Click(cam, player); return; } var t = Touch.activeTouches[0]; if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) Dash = true; if (t.began) { if (EventSystem.current && EventSystem.current.IsPointerOverGameObject(t.touchId)) return; stickId = t.touchId; if (Time.unscaledTime - clickAt < .3f) Dash = true; clickAt = Time.unscaledTime; }
            if (t.touchId == stickId) Toward(cam, player, t.screenPosition);
        }
        void Toward(Camera cam, Vector2 player, Vector2 p) { Vector2 w = cam.ScreenToWorldPoint(new Vector3(p.x, p.y, -cam.transform.position.z)); Stick = Vector2.ClampMagnitude((w - player) * .55f, 1); }
    }
}
