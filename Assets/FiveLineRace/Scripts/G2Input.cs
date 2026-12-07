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

        /// <summary>Вертикальный свайп за кадр: -1 вниз, 1 вверх, 0 — нет.</summary>
        public static int SwipeY { get; private set; }

        /// <summary>Шаг полосы, накопленный наклоном или экранной кнопкой.</summary>
        static int pendingStep;

        /// <summary>Направление удержания наклона и время следующего шага.</summary>
        static int tiltDirection;
        static float tiltNextStepAt;

        static float tiltFiltered;
        static bool tiltFilterReady;

        /// <summary>Экранная кнопка «влево / вправо»: один тап — одна полоса.</summary>
        public static void PressLaneButton(int direction)
        {
            pendingStep = direction > 0 ? 1 : -1;
        }

        /// <summary>Сбросить наклон при смене типа управления.</summary>
        public static void ResetTilt()
        {
            pendingStep = 0;
            tiltDirection = 0;
            tiltNextStepAt = 0f;
            tiltFilterReady = false;
            tiltFiltered = 0f;
        }

        /// <summary>
        /// Один шаг смены полосы с учётом выбранного типа управления.
        /// Стрелки и A/D работают всегда — удобно на Windows.
        /// </summary>
        public static int ConsumeLaneStep()
        {
            if (KeyDown(KeyCode.LeftArrow) || KeyDown(KeyCode.A))
            {
                pendingStep = 0;
                return -1;
            }

            if (KeyDown(KeyCode.RightArrow) || KeyDown(KeyCode.D))
            {
                pendingStep = 0;
                return 1;
            }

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

        /// <summary>Клавиша спецприёма на Windows (E) — для тестов и игры с клавиатуры.</summary>
        public static bool AbilityPressed
        {
            get { return KeyDown(KeyCode.E); }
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
                case KeyCode.E: return kb.eKey.wasPressedThisFrame;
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
            SwipeY = 0;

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
                else if (Mathf.Abs(d.y) > minDistance && Mathf.Abs(d.y) > Mathf.Abs(d.x) * 1.2f)
                {
                    SwipeY = d.y > 0f ? 1 : -1;
                }

                tracking = false;
            }

            if (KeyDown(KeyCode.LeftArrow) || KeyDown(KeyCode.A)) SwipeX = -1;
            if (KeyDown(KeyCode.RightArrow) || KeyDown(KeyCode.D)) SwipeX = 1;

            if (G2Controls.Mode == G2Controls.ControlMode.Tilt) ReadTilt();

            lastPos = pos;
        }

        /// <summary>
        /// Наклон телефона: пока он удерживается, машина шаг за шагом едет
        /// к краю дороги; после возврата в нейтраль движение прекращается.
        /// </summary>
        static void ReadTilt()
        {
            EnsureTiltSensor();

            const float threshold = 0.13f;
            const float release = 0.055f;

            Vector3 raw = Vector3.zero;
            bool available = false;

#if ENABLE_INPUT_SYSTEM
            // Гравитация стабильнее акселерометра: на ходу он ловит тряску
            // машины и руки. Если датчика гравитации нет — берём акселерометр.
            var gravity = GravitySensor.current;
            var accelerometer = Accelerometer.current;

            if (gravity != null && gravity.enabled)
            {
                raw = gravity.gravity.ReadValue();
                available = raw.sqrMagnitude > 0.01f;
            }

            if (!available && accelerometer != null && accelerometer.enabled)
            {
                raw = accelerometer.acceleration.ReadValue();
                available = true;
            }
#else
            raw = Input.acceleration;
            available = true;
#endif

            // В портрете руль — ось X, в горизонтальной ориентации — Y.
            float x = Screen.width > Screen.height ? raw.y : raw.x;

#if UNITY_STANDALONE || UNITY_EDITOR
            // На ПК датчика может не быть или он может быть от геймпада.
            // Если показания нулевые, руль эмулируется положением мыши:
            // левая или правая четверть экрана.
            if (!available || Mathf.Abs(x) < 0.001f)
            {
                float mx = (Position.x / Mathf.Max(1f, Screen.width)) * 2f - 1f;
                float emu = Mathf.Abs(mx) > 0.5f ? (mx > 0f ? 0.2f : -0.2f) : 0f;
                if (!available || Mathf.Abs(emu) > Mathf.Abs(x)) x = emu;
                available = true;
            }
#endif

            if (!available) return;

            // Сглаживание убирает дрожание руки и шум датчика.
            if (!tiltFilterReady)
            {
                tiltFiltered = x;
                tiltFilterReady = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime);
                tiltFiltered = Mathf.Lerp(tiltFiltered, x, k);
            }

            // Пока телефон наклонён, машина сама едет к краю: шаг повторяется,
            // пока наклон не вернут в нейтраль. У края шаги просто игнорируются.
            const float repeat = 0.22f;
            int dir = 0;
            if (Mathf.Abs(tiltFiltered) > threshold) dir = tiltFiltered > 0f ? 1 : -1;

            if (dir != 0)
            {
                if (dir != tiltDirection)
                {
                    tiltDirection = dir;
                    tiltNextStepAt = Time.unscaledTime;
                }

                if (Time.unscaledTime >= tiltNextStepAt)
                {
                    pendingStep = dir;
                    tiltNextStepAt = Time.unscaledTime + repeat;
                }
            }
            else if (Mathf.Abs(tiltFiltered) < release)
            {
                tiltDirection = 0;
            }
        }

        /// <summary>
        /// В Input System датчики по умолчанию выключены. Без явного
        /// EnableDevice они читаются как нули — из-за этого наклон не работал.
        /// </summary>
        static void EnsureTiltSensor()
        {
#if ENABLE_INPUT_SYSTEM
            var gravity = GravitySensor.current;
            if (gravity != null && !gravity.enabled)
            {
                InputSystem.EnableDevice(gravity);
            }

            var accelerometer = Accelerometer.current;
            if (accelerometer != null && !accelerometer.enabled)
            {
                InputSystem.EnableDevice(accelerometer);
            }
#endif
        }
    }
}
