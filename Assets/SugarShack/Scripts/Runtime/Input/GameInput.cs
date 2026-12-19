using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SugarShack
{
    /// <summary>
    /// One place that reads mouse, touch, keyboard and gamepad, so gameplay code
    /// never cares which device the player is holding. Works with either the
    /// Input System package or the legacy Input Manager.
    /// </summary>
    public static class GameInput
    {
        /// <summary>True when the last input came from a gamepad or keyboard (show focus highlights).</summary>
        public static bool UsingDirectionalInput { get; private set; }

        public static bool TryGetPointerPress(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                screenPos = touch.primaryTouch.position.ReadValue();
                UsingDirectionalInput = false;
                return true;
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                screenPos = mouse.position.ReadValue();
                UsingDirectionalInput = false;
                return true;
            }
#else
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                screenPos = Input.GetTouch(0).position;
                UsingDirectionalInput = false;
                return true;
            }
            if (Input.GetMouseButtonDown(0))
            {
                screenPos = Input.mousePosition;
                UsingDirectionalInput = false;
                return true;
            }
#endif
            screenPos = default;
            return false;
        }

        /// <summary>Interact with the focused object (gamepad A / Cross, Space, Enter).</summary>
        public static bool ConfirmPressed()
        {
#if ENABLE_INPUT_SYSTEM
            bool pad = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
            bool key = Keyboard.current != null &&
                       (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);
#else
            bool pad = Input.GetKeyDown(KeyCode.JoystickButton0);
            bool key = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
            if (pad || key) UsingDirectionalInput = true;
            return pad || key;
        }

        /// <summary>-1 / +1 to move focus between objects in the world (bumpers, d-pad, arrows, A/D).</summary>
        public static int CycleDelta()
        {
            int d = 0;
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftShoulder.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame) d--;
                if (pad.rightShoulder.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame) d++;
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) d--;
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) d++;
            }
#else
            if (Input.GetKeyDown(KeyCode.JoystickButton4) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) d--;
            if (Input.GetKeyDown(KeyCode.JoystickButton5) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) d++;
#endif
            if (d != 0) UsingDirectionalInput = true;
            return d;
        }

        /// <summary>-1 / +1 to walk to the previous / next screen (triggers, Q / E).</summary>
        public static int AreaDelta()
        {
            int d = 0;
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftTrigger.wasPressedThisFrame) d--;
                if (pad.rightTrigger.wasPressedThisFrame) d++;
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) d--;
                if (kb.eKey.wasPressedThisFrame) d++;
            }
#else
            if (Input.GetKeyDown(KeyCode.Q)) d--;
            if (Input.GetKeyDown(KeyCode.E)) d++;
#endif
            return d;
        }

        /// <summary>Debug: toggle the 16-color palette shader (F9).</summary>
        public static bool PaletteTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F9);
#endif
        }

        /// <summary>Open or close the shop (gamepad Y / Triangle, Tab, B).</summary>
        public static bool ShopTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            bool pad = Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame;
            bool key = Keyboard.current != null &&
                       (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.bKey.wasPressedThisFrame);
#else
            bool pad = Input.GetKeyDown(KeyCode.JoystickButton3);
            bool key = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.B);
#endif
            if (pad) UsingDirectionalInput = true;
            return pad || key;
        }

        /// <summary>Back out of a menu (gamepad B / Circle, Escape).</summary>
        public static bool CancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            bool pad = Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
            bool key = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool pad = Input.GetKeyDown(KeyCode.JoystickButton1);
            bool key = Input.GetKeyDown(KeyCode.Escape);
#endif
            return pad || key;
        }
    }
}
