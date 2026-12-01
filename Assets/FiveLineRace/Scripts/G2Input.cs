using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FiveLineRace
{
    /// <summary>
    /// Единая точка ввода: Input System или legacy Input.
    /// Android — свайпы, Windows — мышь-драг, стрелки, A/D.
    /// </summary>
    public static class Input2D
    {
        public static Vector2 Position { get; private set; }
        public static bool Pressed { get; private set; }
        public static bool Released { get; private set; }
        public static bool Held { get; private set; }

        /// <summary>Символы, набранные за кадр (для ввода ника).</summary>
        public static string TextInput { get; private set; } = string.Empty;

        public static bool BackspacePressed { get; private set; }
        public static bool EnterPressed { get; private set; }

        /// <summary>Горизонтальный свайп за кадр: -1 влево, 1 вправо, 0 — нет.</summary>
        public static int SwipeX { get; private set; }

        /// <summary>Шаг полосы, накопленный наклоном или экранной кнопкой.</summary>
        static int pendingStep;

        /// <summary>Наклон уже сработал и ждёт возврата телефона в нейтраль.</summary>
        static bool tiltArmed = true;

        /// <summary>Экранная кнопка «влево / вправо»: один тап — одна полоса.</summary>
        public static void PressLaneButton(int direction)
        {
            pendingStep = direction > 0 ? 1 : -1;
        }

        /// <summary>Сбросить наклон при смене типа управления.</summary>
        public static void ResetTilt()
        {
            pendingStep = 0;
            tiltArmed = true;
        }

        /// <summary>
        /// Один шаг смены полосы с учётом выбранного типа управления.
        /// Стрелки и A/D работают всегда — удобно на Windows.
        /// </summary>
        public static int ConsumeLaneStep()
        {
            if (KeyDown(KeyCode.LeftArrow) || KeyDown(KeyCode.A)) return -1;
            if (KeyDown(KeyCode.RightArrow) || KeyDown(KeyCode.D)) return 1;

            if (G2Controls.Mode == G2Controls.ControlMode.Buttons ||
                G2Controls.Mode == G2Controls.ControlMode.Tilt)
            {
                int step = pendingStep;
                pendingStep = 0;
                return step;
            }

            return SwipeX;
        }

        /// <summary>Подтверждение действия (тап/пробел/Enter/R).</summary>
        public static bool Confirm
        {
            get
            {
                return (Pressed && armed)
                    || KeyDown(KeyCode.Space) || KeyDown(KeyCode.Return) || KeyDown(KeyCode.R);
            }
        }

        public static bool EscPressed
        {
            get { return KeyDown(KeyCode.Escape); }
        }

        static Vector2 pressPos;
        static Vector2 lastPos;
        static bool tracking;
        static bool armed;
        static int lastTickFrame = -1;

#if ENABLE_INPUT_SYSTEM
        static Keyboard textKeyboard;
        static string typedBuffer = string.Empty;

        static void HookTextInput()
        {
            var kb = Keyboard.current;
            if (kb == textKeyboard) return;

            if (textKeyboard != null) textKeyboard.onTextInput -= OnTextInput;
            textKeyboard = kb;
            if (textKeyboard != null) textKeyboard.onTextInput += OnTextInput;
        }

        static void OnTextInput(char c)
        {
            // Управляющие символы приходят отдельными клавишами.
            if (c >= ' ') typedBuffer += c;
        }
#endif

        static bool KeyDown(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (key)
            {
                case KeyCode.Space: return kb.spaceKey.wasPressedThisFrame;
                case KeyCode.Return: return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                case KeyCode.R: return kb.rKey.wasPressedThisFrame;
                case KeyCode.Escape: return kb.escapeKey.wasPressedThisFrame;
                case KeyCode.LeftArrow: return kb.leftArrowKey.wasPressedThisFrame;
                case KeyCode.RightArrow: return kb.rightArrowKey.wasPressedThisFrame;
                case KeyCode.A: return kb.aKey.wasPressedThisFrame;
                case KeyCode.D: return kb.dKey.wasPressedThisFrame;
            }
            return false;
#else
            return Input.GetKeyDown(key);
#endif
        }

        public static void EnsureTick()
        {
            if (lastTickFrame == Time.frameCount) return;
            lastTickFrame = Time.frameCount;
            Tick();
        }

        static void Tick()
        {
            SwipeX = 0;

#if ENABLE_INPUT_SYSTEM
            HookTextInput();
            TextInput = typedBuffer;
            typedBuffer = string.Empty;

            var keys = Keyboard.current;
            BackspacePressed = keys != null && keys.backspaceKey.wasPressedThisFrame;
            EnterPressed = keys != null &&
                (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame);
#else
            TextInput = Input.inputString;
            BackspacePressed = Input.GetKeyDown(KeyCode.Backspace);
            EnterPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif

            Vector2 pos = lastPos;
            bool down = false;
            bool up = false;
            bool held = false;

#if ENABLE_INPUT_SYSTEM
            var touch = Touchscreen.current;
            var mouse = Mouse.current;

            bool touchActive = touch != null &&
                               (touch.primaryTouch.press.isPressed ||
                                touch.primaryTouch.press.wasPressedThisFrame ||
                                touch.primaryTouch.press.wasReleasedThisFrame);

            if (touchActive)
            {
                pos = touch.primaryTouch.position.ReadValue();
                down = touch.primaryTouch.press.wasPressedThisFrame;
                up = touch.primaryTouch.press.wasReleasedThisFrame;
                held = touch.primaryTouch.press.isPressed;
            }
            else if (mouse != null)
            {
                pos = mouse.position.ReadValue();
                down = mouse.leftButton.wasPressedThisFrame;
                up = mouse.leftButton.wasReleasedThisFrame;
                held = mouse.leftButton.isPressed;
            }
#else
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                pos = t.position;
                down = t.phase == TouchPhase.Began;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                held = t.phase == TouchPhase.Began || t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary;
            }
            else
            {
                pos = Input.mousePosition;
                down = Input.GetMouseButtonDown(0);
                up = Input.GetMouseButtonUp(0);
                held = Input.GetMouseButton(0);
            }
#endif

            // На некоторых устройствах позиция в кадре отпускания приходит нулевой.
            if (up && pos == Vector2.zero) pos = lastPos;

            Position = pos;
            Pressed = down;
            Released = up;
            Held = held;

            // Первый тап засчитываем только после кадра без нажатия:
            // иначе нажатие, «застрявшее» на старте приложения, сразу запускает заезд.
            if (!held) armed = true;
            if (down && !armed) Pressed = false;

            if (down)
            {
                pressPos = pos;
                tracking = true;
            }

            if (up && tracking)
            {
                Vector2 d = pos - pressPos;
                float minDistance = Mathf.Max(26f, Screen.height * 0.014f);

                if (Mathf.Abs(d.x) > minDistance && Mathf.Abs(d.x) > Mathf.Abs(d.y) * 0.8f)
                {
                    SwipeX = d.x > 0f ? 1 : -1;
                }

                tracking = false;
            }

            if (KeyDown(KeyCode.LeftArrow) || KeyDown(KeyCode.A)) SwipeX = -1;
            if (KeyDown(KeyCode.RightArrow) || KeyDown(KeyCode.D)) SwipeX = 1;

            if (G2Controls.Mode == G2Controls.ControlMode.Tilt) ReadTilt();

            lastPos = pos;
        }

        /// <summary>
        /// Наклон телефона: одно срабатывание на наклон, следующее — только
        /// после возврата в нейтраль. Иначе машина улетала бы через все полосы.
        /// </summary>
        static void ReadTilt()
        {
            const float threshold = 0.18f;
            const float release = 0.08f;

            float x;
            bool available = false;

#if ENABLE_INPUT_SYSTEM
            var accelerometer = Accelerometer.current;
            if (accelerometer != null)
            {
                x = accelerometer.acceleration.ReadValue().x;
                available = true;
            }
            else
            {
                x = 0f;
            }
#else
            x = Input.acceleration.x;
            available = true;
#endif

            if (!available) return;

            if (tiltArmed && Mathf.Abs(x) > threshold)
            {
                pendingStep = x > 0f ? 1 : -1;
                tiltArmed = false;
            }
            else if (!tiltArmed && Mathf.Abs(x) < release)
            {
                tiltArmed = true;
            }
        }
    }
}
