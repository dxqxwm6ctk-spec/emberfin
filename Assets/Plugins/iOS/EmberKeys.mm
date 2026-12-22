// Hardware keyboard state for iPad and for the iPad app running on a Mac, where Unity's own keyboard input is unreliable.
#import <GameController/GameController.h>

static bool Down(GCKeyboardInput* k, GCKeyCode c) { GCControllerButtonInput* b = [k buttonForKeyCode:c]; return b != nil && b.isPressed; }

// left 1, right 2, up 4, down 8, dash 16, accept 32, back 64
extern "C" int EmberKeys()
{
    GCKeyboardInput* k = GCKeyboard.coalescedKeyboard.keyboardInput; if (k == nil) return 0; int m = 0;
    if (Down(k, GCKeyCodeLeftArrow) || Down(k, GCKeyCodeKeyA)) m |= 1;
    if (Down(k, GCKeyCodeRightArrow) || Down(k, GCKeyCodeKeyD)) m |= 2;
    if (Down(k, GCKeyCodeUpArrow) || Down(k, GCKeyCodeKeyW)) m |= 4;
    if (Down(k, GCKeyCodeDownArrow) || Down(k, GCKeyCodeKeyS)) m |= 8;
    if (Down(k, GCKeyCodeSpacebar) || Down(k, GCKeyCodeLeftShift)) m |= 16;
    if (Down(k, GCKeyCodeReturnOrEnter) || Down(k, GCKeyCodeKeypadEnter)) m |= 32;
    if (Down(k, GCKeyCodeEscape)) m |= 64;
    return m;
}
