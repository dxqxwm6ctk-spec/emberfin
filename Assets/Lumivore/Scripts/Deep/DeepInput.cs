using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Lumivore
{
    /// <summary>Left thumb swims, right thumb looks. Mouse, keyboard and gamepad do the same jobs.</summary>
    public sealed class DeepInput
    {
        public Vector2 Stick { get; private set; } public Vector2 Look { get; private set; } public float Rise { get; private set; } public bool Dash { get; private set; } public bool Pulse { get; private set; } public bool StickActive { get; private set; } public Vector2 Origin, Knob; int stickId = -1, lookId = -1; bool dashB, pulseB; static readonly List<RaycastResult> hits = new();
        /// <summary>Playtests steer with a world direction instead of thumbs.</summary>
        public System.Func<(Vector3 dir, bool dash, bool pulse)> Auto; public Vector3 AutoDir;
        public DeepInput() { if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable(); }
        public void PressDash() => dashB = true; public void PressPulse() => pulseB = true;
        public void Clear() { stickId = lookId = -1; Stick = Look = Vector2.zero; Rise = 0; Dash = Pulse = dashB = pulseB = StickActive = false; }
        /// <summary>Only things that take presses block a thumb; labels and meters do not.</summary>
        static bool OnButton(Vector2 p) { if (!EventSystem.current) return false; hits.Clear(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = p }, hits); return hits.Count > 0; }
        public void Tick(float dt)
        {
            Dash = dashB; Pulse = pulseB; dashB = pulseB = false; Look = Vector2.zero; Rise = 0; StickActive = false; AutoDir = Vector3.zero; if (Auto != null) { var a = Auto(); AutoDir = a.dir; Stick = a.dir.sqrMagnitude > .01f ? Vector2.up * Mathf.Min(1, a.dir.magnitude) : Vector2.zero; Dash |= a.dash; Pulse |= a.pulse; return; }
            Stick = Controls.Swim; if (Controls.Dash) Dash = true; var k = Keyboard.current; var g = Gamepad.current; var m = Mouse.current;
            if (k != null) { if (k.eKey.isPressed) Rise += 1; if (k.qKey.isPressed || k.leftCtrlKey.isPressed) Rise -= 1; if (k.fKey.wasPressedThisFrame) Pulse = true; if (k.xKey.isPressed) { Stick *= .5f; Rise *= .5f; } }
            if (g != null) { var r = g.rightStick.ReadValue(); if (r.magnitude > .15f) Look += r * (r.magnitude * 170 * dt); if (g.buttonWest.wasPressedThisFrame || g.leftTrigger.wasPressedThisFrame) Pulse = true; if (g.rightShoulder.isPressed) Rise += 1; if (g.leftShoulder.isPressed) Rise -= 1; }
            float unit = Screen.height * .13f, turn = 190f / Screen.height; bool touched = false;
            foreach (var t in Touch.activeTouches)
            {
                touched = true; Controls.Touched(); if (t.began && !OnButton(t.screenPosition)) { if (t.screenPosition.x < Screen.width * .42f && stickId < 0) { stickId = t.touchId; Origin = t.screenPosition; } else if (lookId < 0) lookId = t.touchId; }
                if (t.touchId == stickId) { var d = t.screenPosition - Origin; if (d.magnitude > unit) Origin = t.screenPosition - d.normalized * unit; var s = Vector2.ClampMagnitude(d / unit, 1); Stick = s.magnitude < .12f ? Vector2.zero : s; Knob = t.screenPosition; StickActive = true; if (t.ended) { stickId = -1; StickActive = false; } }
                else if (t.touchId == lookId) { Look += t.delta * turn; if (t.ended) lookId = -1; }
            }
            if (touched) return; stickId = lookId = -1; if (m == null || Application.isMobilePlatform) return;
            if (Cursor.lockState == CursorLockMode.Locked) { Look += m.delta.ReadValue() * .085f; if (m.leftButton.wasPressedThisFrame) Dash = true; if (m.rightButton.wasPressedThisFrame) Pulse = true; }
        }
    }
}
