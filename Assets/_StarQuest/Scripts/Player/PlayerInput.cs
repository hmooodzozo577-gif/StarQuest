using UnityEngine;

namespace StarQuest.Player
{
    /// <summary>
    /// Abstraction over player input so gameplay can be driven by the keyboard
    /// or by scripted input in automated tests.
    /// </summary>
    public interface IPlayerInputSource
    {
        /// <summary>-1 (left) .. 1 (right).</summary>
        float Horizontal { get; }
        bool JumpHeld { get; }
        /// <summary>True once per jump press.</summary>
        bool ConsumeJumpPressed();
        /// <summary>True once per interact (E) press.</summary>
        bool ConsumeInteractPressed();
    }

    /// <summary>Keyboard controls: A/D or arrows to move, Space/W/Up to jump, E to interact.</summary>
    public class KeyboardPlayerInput : IPlayerInputSource
    {
        public float Horizontal
        {
            get
            {
                float x = 0f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
                return x;
            }
        }

        public bool JumpHeld =>
            Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);

        public bool ConsumeJumpPressed() =>
            Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);

        public bool ConsumeInteractPressed() => Input.GetKeyDown(KeyCode.E);
    }

    /// <summary>Input source controlled from code (automated tests, showcase capture).</summary>
    public class ScriptedPlayerInput : IPlayerInputSource
    {
        private bool _jumpPressed;
        private bool _interactPressed;

        public float Horizontal { get; set; }
        public bool JumpHeld { get; set; }

        public void PressJump(bool hold = true)
        {
            _jumpPressed = true;
            JumpHeld = hold;
        }

        public void ReleaseJump() => JumpHeld = false;

        public void PressInteract() => _interactPressed = true;

        public bool ConsumeJumpPressed()
        {
            bool value = _jumpPressed;
            _jumpPressed = false;
            return value;
        }

        public bool ConsumeInteractPressed()
        {
            bool value = _interactPressed;
            _interactPressed = false;
            return value;
        }
    }
}
