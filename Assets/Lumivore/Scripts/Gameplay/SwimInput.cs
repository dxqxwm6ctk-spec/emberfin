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
        public Vector2 Stick { get; private set; } public bool Dash { get; private set; } public bool StickActive { get; private set; } public Vector2 Origin, Knob; int stickId = -1; public System.Func<Vector2> Override; public bool OverrideDash; bool buttonDash;
        public SwimInput() { if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable(); }
        public void PressDash() => buttonDash = true;
        public void Clear() { stickId = -1; Stick = Vector2.zero; Dash = buttonDash = StickActive = false; }
        public void Tick(Camera cam, Vector2 player)
        {
            Dash = buttonDash; buttonDash = false; Stick = Vector2.zero; StickActive = false; if (Override != null) { Stick = Override(); Dash = OverrideDash; OverrideDash = false; return; }
            float r = Screen.height * .13f; bool touched = false;
            foreach (var t in Touch.activeTouches)
            {
                touched = true; if (t.began && EventSystem.current && EventSystem.current.IsPointerOverGameObject(t.touchId)) continue;
                if (t.began) { if (t.screenPosition.x < Screen.width * .55f && stickId < 0) { stickId = t.touchId; Origin = t.screenPosition; } else if (t.screenPosition.x >= Screen.width * .55f) Dash = true; }
                if (t.touchId == stickId) { Vector2 d = t.screenPosition - Origin; if (d.magnitude > r) Origin = t.screenPosition - d.normalized * r; Stick = Vector2.ClampMagnitude(d / r, 1); if (Stick.magnitude < .12f) Stick = Vector2.zero; Knob = t.screenPosition; StickActive = true; if (t.ended) { stickId = -1; StickActive = false; } }
            }
            if (!touched) stickId = -1; if (StickActive) return;
            var k = Keyboard.current; if (k != null) { var v = Vector2.zero; if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x--; if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x++; if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y--; if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y++; if (v != Vector2.zero) Stick = v.normalized; if (k.spaceKey.wasPressedThisFrame || k.leftShiftKey.wasPressedThisFrame) Dash = true; }
            var g = Gamepad.current; if (g != null) { var v = g.leftStick.ReadValue(); if (v.magnitude > .15f) Stick = v; if (g.buttonSouth.wasPressedThisFrame) Dash = true; }
            var m = Mouse.current; if (m != null && !touched && !Application.isMobilePlatform) { if (m.leftButton.isPressed && !(EventSystem.current && EventSystem.current.IsPointerOverGameObject())) { var p = m.position.ReadValue(); Vector2 w = cam.ScreenToWorldPoint(new Vector3(p.x, p.y, -cam.transform.position.z)); Stick = Vector2.ClampMagnitude((w - player) * .55f, 1); } if (m.rightButton.wasPressedThisFrame) Dash = true; }
        }
    }
}
