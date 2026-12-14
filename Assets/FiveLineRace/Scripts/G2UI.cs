using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FiveLineRace
{
    /// <summary>
    /// Весь интерфейс создаётся кодом: HUD, меню и экран аварии.
    /// </summary>
    public class UIManager2D : MonoBehaviour
    {
        Font font;
        Text scoreText;
        Text speedText;
        Text bestText;
        Text coinText;
        Text crashScoreText;
        Text crashBestText;
        Text crashWalletText;
        Text crashPlaceText;
        Text menuNotice;
        Text crashPrompt;
        Text speedPop;
        Text statusText;
        Text missionText;
        Text ghostText;
        Text districtText;
        CanvasGroup districtGroup;
        float districtHideAt;
        Text startText;
        float startPopAt;
        Text forkText;
        CanvasGroup forkGroup;
        float forkHideAt;
        bool dailyMode;
        Text menuCarText;
        Text recordsHint;
        Text recordsEmpty;
        Text carsHint;
        Text[] recordCells;
        Text[] carNames;
        Text[] carStatus;
        Image[] carFrames;
        CanvasGroup[] carPreviews;
        GameObject[] carLocks;
        GameObject menuPanel;
        GameObject crashPanel;
        GameObject recordsPanel;
        GameObject carsPanel;
        GameObject settingsPanel;
        GameObject livesRoot;
        CanvasGroup[] lifeIcons;
        Text crashTitle;
        Image flash;
        Coroutine flashRoutine;
        Coroutine speedPopRoutine;
        int highlightPlace;
        UiButton musicButton;
        UiButton soundButton;
        UiButton controlButton;
        UiButton crashRecordsButton;
        UiButton crashResumeButton;
        UiButton pauseButton;
        UiButton dailyModeButton;
        Text dailyModeHint;
        Text modeNotice;
        GameObject modePanel;
        Text[] modeHints;

        // Что показывает HUD: режим и пройденные метры (для спринта).
        RunMode hudMode = RunMode.Classic;
        int hudDistance;

        // --- Выбор усиления по ходу заезда ---
        GameObject upgradePanel;
        Text upgradeTimer;
        UiButton[] upgradeButtons;

        // --- Косметика в гараже ---
        GameObject paintPanel;
        Text paintWalletText;
        GameObject perkPanel;
        Text perkWalletText;
        Text[] perkEffects;
        Text[] perkStatus;
        Image[] perkFrames;
        Image[] perkPips;
        Image[] paintSwatches;
        Image[] paintAccentBars;
        Image[] paintFrames;
        Text[] paintLabels;
        Image[] rimSwatches;
        Image[] rimFrames;
        Text[] rimLabels;
        Transform paintPreview;
        Text controlHint;
        Text menuSubText;
        GameObject controlPad;
        bool padWanted;
        UiButton nickButton;
        Text nickHint;
        bool nickEditing;
        string nickDraft = string.Empty;
        TouchScreenKeyboard nickKeyboard;

        // --- Кнопка «СПЕЦ» ---
        RectTransform abilityRoot;
        Image abilityRing;
        Image abilityBarFill;
        GameObject abilityBar;
        CanvasGroup abilityIconGroup;
        Transform abilityIcon;
        Text abilityLabel;
        AbilityKind abilityKindShown = AbilityKind.None;
        Color abilityColor = Color.white;
        bool abilityWanted;
        static Sprite abilityDiscSprite;
        static Sprite abilityRingSprite;

        const int RecordRows = 8;
        const int RecordColumns = 5;

        class UiButton
        {
            public RectTransform rect;
            public System.Action action;
            public Text label;
            public bool swallow;
            public bool silent;
        }

        readonly List<UiButton> buttons = new List<UiButton>();

        static readonly Color SubText = new Color(0.78f, 0.84f, 0.96f, 0.8f);
        static readonly Color FaintText = new Color(0.78f, 0.84f, 0.96f, 0.45f);

        public static UIManager2D Create()
        {
            var go = new GameObject("UI");
            var ui = go.AddComponent<UIManager2D>();
            ui.Build();
            return ui;
        }

        void Build()
        {
            LoadFont();

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            var safe = MakeRect(transform, "SafeArea");
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter2D>();

            RectTransform root = safe;
            Vector2 center = new Vector2(0.5f, 0.5f);

            // ---------- HUD ----------
            scoreText = MakeText(root, "Score", "0 ОЧК.", 104, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(860f, 170f));
            AddShadow(scoreText, new Color(0f, 0.45f, 0.65f, 0.85f), new Vector2(0f, -7f));

            bestText = MakeText(root, "Best", "РЕКОРД 0 ОЧК.", 34, SubText,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(560f, 50f), TextAnchor.MiddleLeft);

            coinText = MakeText(root, "Coins", "◆ 0", 34, G2.Gold,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -92f), new Vector2(420f, 50f), TextAnchor.MiddleLeft);

            speedText = MakeText(root, "Speed", "0 КМ/Ч", 42, G2.Cyan,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -42f), new Vector2(460f, 60f), TextAnchor.MiddleRight);

            speedPop = MakeText(root, "SpeedPop", "", 38, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -102f), new Vector2(460f, 50f), TextAnchor.MiddleRight);
            speedPop.color = new Color(1f, 1f, 1f, 0f);

            // Комбо, слипстрим и активные усиления — одной строкой под счётом.
            statusText = MakeText(root, "Status", "", 30, G2.Gold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(1000f, 42f));
            statusText.gameObject.SetActive(false);

            // Текущая миссия заезда — одной строкой, чтобы не загромождать HUD.
            missionText = MakeText(root, "Mission", "", 26, new Color(0.55f, 0.82f, 1f, 0.82f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1000f, 38f));
            missionText.gameObject.SetActive(false);

            // Отставание от призрака лучшего заезда — тонкой строкой под миссией.
            ghostText = MakeText(root, "Ghost", "", 22, new Color(0.62f, 0.95f, 1f, 0.7f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -246f), new Vector2(1000f, 32f));
            ghostText.gameObject.SetActive(false);

            // Название квартала: появляется на пару секунд при въезде.
            districtText = MakeText(root, "District", "", 42, G2.Cyan,
                center, center, new Vector2(0f, 560f), new Vector2(1100f, 70f));
            AddShadow(districtText, new Color(0f, 0.45f, 0.65f, 0.8f), new Vector2(0f, -4f));
            districtGroup = districtText.gameObject.AddComponent<CanvasGroup>();
            districtGroup.alpha = 0f;
            districtGroup.blocksRaycasts = false;
            districtGroup.interactable = false;

            // Обратный отсчёт перед стартом заезда.
            startText = MakeText(root, "StartCount", "", 190, G2.Cyan,
                center, center, new Vector2(0f, 30f), new Vector2(1000f, 320f));
            AddShadow(startText, new Color(0f, 0.45f, 0.65f, 0.85f), new Vector2(0f, -7f));
            startText.gameObject.SetActive(false);

            // Подпись развилки: слева и справа разные награды.
            forkText = MakeText(root, "Fork", "", 34, G2.Cyan,
                center, center, new Vector2(0f, 468f), new Vector2(1150f, 56f));
            AddShadow(forkText, new Color(0f, 0.4f, 0.6f, 0.8f), new Vector2(0f, -4f));
            forkGroup = forkText.gameObject.AddComponent<CanvasGroup>();
            forkGroup.alpha = 0f;
            forkGroup.blocksRaycasts = false;
            forkGroup.interactable = false;

            // ---------- Жизни: покрышки на трассе ----------
            BuildLives(root);

            // ---------- Кнопка паузы в заезде ----------
            BuildPauseButton(root);

            // ---------- Экранные кнопки управления (режим «КНОПКИ») ----------
            BuildControlPad(root);

            // ---------- Кнопка спецприёма ----------
            BuildAbilityButton(root);

            // ---------- Меню ----------
            menuPanel = MakePanel(root, "Menu", new Color(0.012f, 0.02f, 0.06f, 0.62f)).gameObject;
            Transform menu = menuPanel.transform;

            var title = MakeText(menu, "Title", "FIVE LINE", 132, G2.Cyan, center, center,
                new Vector2(0f, 380f), new Vector2(1000f, 240f));
            AddShadow(title, new Color(0f, 0.6f, 0.8f, 0.65f), new Vector2(0f, -8f));

            var title2 = MakeText(menu, "Title2", "RACE", 158, G2.Magenta, center, center,
                new Vector2(0f, 195f), new Vector2(1000f, 240f));
            AddShadow(title2, new Color(0.5f, 0f, 0.3f, 0.65f), new Vector2(0f, -8f));

            MakeImage(menu, "Bar", new Color(0.13f, 0.94f, 1f, 0.9f), center, center,
                new Vector2(0f, 72f), new Vector2(460f, 4f));

            menuSubText = MakeText(menu, "Sub", G2Controls.MenuHint(G2Controls.Mode), 40, SubText, center, center,
                new Vector2(0f, 36f), new Vector2(1000f, 70f));

            menuCarText = MakeText(menu, "Car", "МАШИНА: " + G2Cars.All[G2Cars.Selected].Name +
                AbilitySuffix(G2Cars.Selected), 30, SubText, center, center,
                new Vector2(0f, -96f), new Vector2(1000f, 40f));

            // «ИГРАТЬ» — первая кнопка, такого же размера, как остальные.
            // Она открывает меню режимов, и только выбор режима запускает заезд.
            MakeButton(menu, "PlayButton", "ИГРАТЬ", new Vector2(0f, -180f),
                new Vector2(600f, 100f), OpenModes, 44);
            MakeButton(menu, "CarsButton", "МАШИНЫ", new Vector2(0f, -300f), new Vector2(600f, 100f), OpenCars, 44);
            MakeButton(menu, "RecordsButton", "РЕКОРДЫ", new Vector2(0f, -420f), new Vector2(600f, 100f), OpenRecords, 44);
            MakeButton(menu, "SettingsButton", "НАСТРОЙКИ", new Vector2(0f, -540f), new Vector2(600f, 100f), OpenSettings, 44);
            MakeButton(menu, "ExitButton", "ВЫХОД", new Vector2(0f, -660f), new Vector2(600f, 100f), QuitGame, 44);

            menuNotice = MakeText(menu, "Notice", "", 30, G2.Gold, center, center,
                new Vector2(0f, -770f), new Vector2(1100f, 40f));

            MakeText(menu, "Version", "ПРОТОТИП · 5 ПОЛОС · " + G2Version.Display, 24, new Color(0.7f, 0.76f, 0.9f, 0.3f), center, center,
                new Vector2(0f, -900f), new Vector2(700f, 40f));

            // ---------- Экран аварии ----------
            crashPanel = MakePanel(root, "Crash", new Color(0.05f, 0.01f, 0.05f, 0.72f)).gameObject;
            Transform crash = crashPanel.transform;

            crashTitle = MakeText(crash, "Title", "АВАРИЯ", 158, G2.Magenta, center, center,
                new Vector2(0f, 380f), new Vector2(1000f, 220f));
            AddShadow(crashTitle, new Color(0.45f, 0f, 0.25f, 0.8f), new Vector2(0f, -8f));

            MakeText(crash, "ScoreLabel", "ОЧКИ", 38, SubText, center, center,
                new Vector2(0f, 205f), new Vector2(800f, 60f));

            crashScoreText = MakeText(crash, "Score", "0 ОЧК.", 140, Color.white, center, center,
                new Vector2(0f, 90f), new Vector2(900f, 180f));

            crashBestText = MakeText(crash, "Best", "РЕКОРД 0 ОЧК.", 44, G2.Cyan, center, center,
                new Vector2(0f, -60f), new Vector2(900f, 70f));

            crashWalletText = MakeText(crash, "Wallet", "◆ 0 В КОПИЛКЕ", 30, G2.Gold, center, center,
                new Vector2(0f, -108f), new Vector2(900f, 44f));

            crashPlaceText = MakeText(crash, "Place", "", 34, G2.Cyan, center, center,
                new Vector2(0f, -150f), new Vector2(900f, 50f));

            nickButton = MakeButton(crash, "Nick", NickLabel(false), new Vector2(0f, -240f),
                new Vector2(640f, 80f), ToggleNick, 30);

            nickHint = MakeText(crash, "NickHint", "", 24, FaintText, center, center,
                new Vector2(0f, -298f), new Vector2(1000f, 40f));

            crashRecordsButton = MakeButton(crash, "RecordsButton", "ТАБЛИЦА РЕКОРДОВ", new Vector2(0f, -375f), new Vector2(700f, 100f), OpenRecords);

            crashResumeButton = MakeButton(crash, "ResumeButton", "ПРОДОЛЖИТЬ", new Vector2(0f, -375f), new Vector2(700f, 100f), ResumeFromPause);

            MakeButton(crash, "FinishButton", "ЗАВЕРШИТЬ", new Vector2(0f, -490f), new Vector2(700f, 100f), ExitToMenu);

            crashPrompt = MakeText(crash, "Prompt", "НАЖМИТЕ, ЧТОБЫ ПОВТОРИТЬ", 44, Color.white, center, center,
                new Vector2(0f, -590f), new Vector2(1150f, 90f));

            crashResumeButton.rect.gameObject.SetActive(false);
            crashPanel.SetActive(false);

            // ---------- Таблица рекордов и выбор машины ----------
            BuildRecords(root);
            BuildCars(root);
            BuildSettings(root);
            BuildModes(root);
            BuildPaint(root);
            BuildPerks(root);
            BuildUpgrade(root);

            // ---------- Вспышка при аварии ----------
            flash = MakePanel(root, "Flash", new Color(1f, 0.12f, 0.2f, 0f));

            StartCoroutine(Blink(crashPrompt));
        }

        // ---------- Меню режимов ----------

        void BuildModes(RectTransform root)
        {
            modePanel = MakePanel(root, "Modes", new Color(0.012f, 0.018f, 0.05f, 1f)).gameObject;
            BlockPanel(modePanel);
            Transform panel = modePanel.transform;
            Vector2 center = new Vector2(0.5f, 0.5f);

            var title = MakeText(panel, "Title", "РЕЖИМ", 110, G2.Cyan, center, center,
                new Vector2(0f, 780f), new Vector2(1000f, 170f));
            AddShadow(title, new Color(0f, 0.5f, 0.7f, 0.7f), new Vector2(0f, -6f));

            MakeText(panel, "Sub", "ВЫБЕРИТЕ РЕЖИМ — ЗАЕЗД НАЧНЁТСЯ СРАЗУ", 26, SubText, center, center,
                new Vector2(0f, 672f), new Vector2(1100f, 44f));

            modeHints = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                float y = 470f - i * 190f;
                MakeButton(panel, "Mode" + i, G2Modes.Name((RunMode)i), new Vector2(0f, y),
                    new Vector2(760f, 120f), delegate { StartMode(index); }, 48);

                modeHints[i] = MakeText(panel, "ModeHint" + i, string.Empty, 24, FaintText, center, center,
                    new Vector2(0f, y - 78f), new Vector2(1000f, 36f));
            }

            // Ежедневный заезд — отдельный пункт в этом же меню.
            dailyModeButton = MakeButton(panel, "DailyMode", G2Daily.ButtonLabel(),
                new Vector2(0f, -100f), new Vector2(760f, 120f), StartDaily, 40);
            dailyModeHint = MakeText(panel, "DailyHint", G2Daily.MenuHint(), 24, FaintText, center, center,
                new Vector2(0f, -178f), new Vector2(1000f, 36f));

            modeNotice = MakeText(panel, "Notice", string.Empty, 28, G2.Gold, center, center,
                new Vector2(0f, -300f), new Vector2(1000f, 40f));

            MakeButton(panel, "BackButton", "НАЗАД", new Vector2(0f, -700f), new Vector2(600f, 100f), CloseModes, 44);
            modePanel.SetActive(false);
        }

        void OpenModes()
        {
            if (modePanel == null) return;

            if (modeNotice != null) modeNotice.text = string.Empty;
            RefreshModeHints();
            modePanel.SetActive(true);
        }

        void CloseModes()
        {
            if (modePanel != null) modePanel.SetActive(false);
        }

        void RefreshModeHints()
        {
            if (modeHints != null)
            {
                for (int i = 0; i < modeHints.Length; i++)
                {
                    if (modeHints[i] != null) modeHints[i].text = G2Modes.Hint((RunMode)i);
                }
            }

            RefreshDailyLabel();
        }

        /// <summary>Выбор режима в меню режимов сразу запускает заезд.</summary>
        void StartMode(int index)
        {
            G2Modes.Select((RunMode)index);
            if (modeNotice != null) modeNotice.text = string.Empty;
            CloseModes();
            if (Game2Manager.Instance != null) Game2Manager.Instance.StartRun();
        }

        // ---------- Таблица рекордов ----------

        void BuildRecords(RectTransform root)
        {
            recordsPanel = MakePanel(root, "Records", new Color(0.012f, 0.018f, 0.05f, 1f)).gameObject;
            BlockPanel(recordsPanel);
            Transform panel = recordsPanel.transform;
            Vector2 center = new Vector2(0.5f, 0.5f);

            var title = MakeText(panel, "Title", "РЕКОРДЫ", 96, G2.Cyan, center, center,
                new Vector2(0f, 790f), new Vector2(1000f, 160f));
            AddShadow(title, new Color(0f, 0.5f, 0.7f, 0.7f), new Vector2(0f, -6f));

            MakeText(panel, "Sub", "ЛУЧШИЕ ЗАЕЗДЫ", 30, SubText, center, center,
                new Vector2(0f, 692f), new Vector2(900f, 50f));

            string[] headers = { "№", "ИМЯ", "СЧЁТ", "ДИСТ.", "МОНЕТЫ" };
            float[] xs = { -351f, -193f, 0f, 148f, 306f };
            float[] widths = { 60f, 240f, 130f, 150f, 150f };
            int[] cellSizes = { 34, 30, 34, 32, 32 };

            for (int c = 0; c < RecordColumns; c++)
            {
                MakeText(panel, "Head" + c, headers[c], 24, FaintText, center, center,
                    new Vector2(xs[c], 610f), new Vector2(widths[c], 40f));
            }

            recordCells = new Text[RecordRows * RecordColumns];
            for (int r = 0; r < RecordRows; r++)
            {
                float y = 530f - r * 96f;
                for (int c = 0; c < RecordColumns; c++)
                {
                    recordCells[r * RecordColumns + c] = MakeText(panel, "Cell" + r + "_" + c, "",
                        cellSizes[c], Color.white, center, center,
                        new Vector2(xs[c], y), new Vector2(widths[c], 70f));
                }
            }

            recordsEmpty = MakeText(panel, "Empty", "ПОКА НЕТ ЗАЕЗДОВ", 44, FaintText, center, center,
                new Vector2(0f, 250f), new Vector2(900f, 90f));

            recordsHint = MakeText(panel, "Hint", "", 26, FaintText, center, center,
                new Vector2(0f, -280f), new Vector2(1000f, 50f));

            MakeButton(panel, "Back", "НАЗАД", new Vector2(0f, -540f), new Vector2(420f, 110f), CloseOverlays);

            recordsPanel.SetActive(false);
        }

        // ---------- Выбор машины ----------

        void BuildCars(RectTransform root)
        {
            carsPanel = MakePanel(root, "Cars", new Color(0.012f, 0.018f, 0.05f, 1f)).gameObject;
            BlockPanel(carsPanel);
            Transform panel = carsPanel.transform;
            Vector2 center = new Vector2(0.5f, 0.5f);

            var title = MakeText(panel, "Title", "ВЫБОР МАШИНЫ", 84, G2.Cyan, center, center,
                new Vector2(0f, 790f), new Vector2(1040f, 150f));
            AddShadow(title, new Color(0f, 0.5f, 0.7f, 0.7f), new Vector2(0f, -6f));

            MakeText(panel, "Sub", "МАШИНЫ ОТКРЫВАЮТСЯ ОЧКАМИ", 28, SubText, center, center,
                new Vector2(0f, 700f), new Vector2(1000f, 50f));

            int count = G2Cars.All.Length;
            carNames = new Text[count];
            carStatus = new Text[count];
            carFrames = new Image[count];
            carPreviews = new CanvasGroup[count];
            carLocks = new GameObject[count];

            for (int i = 0; i < count; i++)
            {
                int index = i;
                CarSkin skin = G2Cars.All[i];
                // Две колонки: даже на вытянутых экранах (20:9) карточки
                // целиком помещаются по ширине.
                float x = (i % 2 == 0) ? -215f : 215f;
                float y = 520f - (i / 2) * 310f;

                var card = MakeRect(panel, "Card" + i);
                card.anchorMin = center;
                card.anchorMax = center;
                card.pivot = center;
                card.anchoredPosition = new Vector2(x, y);
                card.sizeDelta = new Vector2(400f, 290f);

                carFrames[i] = MakeImage(card, "Frame", new Color(0.22f, 0.28f, 0.4f, 0.55f), center, center,
                    Vector2.zero, new Vector2(400f, 290f));
                MakeImage(card, "Bg", new Color(0.04f, 0.06f, 0.11f, 0.98f), center, center,
                    Vector2.zero, new Vector2(394f, 284f));

                var preview = MakeRect(card, "Preview");
                preview.anchorMin = center;
                preview.anchorMax = center;
                preview.pivot = center;
                preview.anchoredPosition = Vector2.zero;
                preview.sizeDelta = Vector2.zero;
                carPreviews[i] = preview.gameObject.AddComponent<CanvasGroup>();

                BuildCarPreview(preview, skin, PreviewScale(skin.Kind), new Vector2(0f, 34f),
                    i == G2Cars.Selected, 192f);

                carLocks[i] = BuildLockIcon(card);

                carNames[i] = MakeText(card, "Name", skin.Name, 28, Color.white, center, center,
                    new Vector2(0f, -92f), new Vector2(380f, 40f));
                carStatus[i] = MakeText(card, "Status", "", 22, FaintText, center, center,
                    new Vector2(0f, -124f), new Vector2(380f, 34f));

                // Вся карточка — одна большая кнопка.
                AddHitArea(card, () => TrySelectCar(index));
            }

            carsHint = MakeText(panel, "Hint", "", 28, FaintText, center, center,
                new Vector2(0f, -596f), new Vector2(1000f, 40f));

            MakeButton(panel, "Paint", "РАСКРАСКА", new Vector2(-235f, -660f), new Vector2(440f, 78f), OpenPaint, 30);
            MakeButton(panel, "Perks", "УЛУЧШЕНИЯ", new Vector2(235f, -660f), new Vector2(440f, 78f), OpenPerks, 30);

            // Две одинаковые кнопки внизу: слева «НАЗАД», справа «НАЧАТЬ».
            MakeButton(panel, "Back", "НАЗАД", new Vector2(-212f, -770f), new Vector2(400f, 100f), CloseOverlays, 34);

            MakeButton(panel, "Start", "НАЧАТЬ", new Vector2(212f, -770f), new Vector2(400f, 100f), StartFromGarage, 34);

            carsPanel.SetActive(false);
            RefreshCars();
        }

        /// <summary>
        /// Полупрозрачный замок поверх превью закрытой машины. Собран из
        /// прямоугольников, поэтому не зависит от шрифтов и эмодзи.
        /// </summary>
        GameObject BuildLockIcon(Transform parent)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);

            var root = MakeRect(parent, "Lock");
            root.anchorMin = center;
            root.anchorMax = center;
            root.pivot = center;
            root.anchoredPosition = new Vector2(0f, 40f);
            root.sizeDelta = new Vector2(150f, 150f);
            // Крупный, но не на всю карточку замок; подписи остаются открытыми.
            root.localScale = new Vector3(1.7f, 1.7f, 1f);

            Color metal = new Color(1f, 1f, 1f, 0.55f);
            Color body = new Color(1f, 1f, 1f, 0.38f);
            Color outline = new Color(0.02f, 0.03f, 0.06f, 0.45f);

            // Дужка: верхняя перекладина и две ножки.
            MakeLockPart(root, "ShackleTop", metal, outline,
                new Vector2(0f, 40f), new Vector2(74f, 14f));
            MakeLockPart(root, "ShackleLeft", metal, outline,
                new Vector2(-37f, 13f), new Vector2(14f, 50f));
            MakeLockPart(root, "ShackleRight", metal, outline,
                new Vector2(37f, 13f), new Vector2(14f, 50f));

            // Корпус и замочная скважина.
            MakeLockPart(root, "Body", body, outline,
                new Vector2(0f, -28f), new Vector2(104f, 80f));
            MakeImage(root, "Keyhole", new Color(0.02f, 0.03f, 0.06f, 0.6f), center, center,
                new Vector2(0f, -28f), new Vector2(13f, 34f));

            return root.gameObject;
        }

        /// <summary>Деталь замка с тёмным контуром, чтобы он читался на светлых кузовах.</summary>
        void MakeLockPart(Transform parent, string name, Color color, Color outline,
            Vector2 pos, Vector2 size)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            MakeImage(parent, name + "Outline", outline, center, center,
                pos, size + new Vector2(6f, 6f));
            MakeImage(parent, name, color, center, center, pos, size);
        }

        // ---------- Настройки ----------

        void BuildSettings(RectTransform root)
        {
            settingsPanel = MakePanel(root, "Settings", new Color(0.012f, 0.018f, 0.05f, 1f)).gameObject;
            BlockPanel(settingsPanel);
            Transform panel = settingsPanel.transform;
            Vector2 center = new Vector2(0.5f, 0.5f);

            var title = MakeText(panel, "Title", "НАСТРОЙКИ", 96, G2.Cyan, center, center,
                new Vector2(0f, 790f), new Vector2(1000f, 160f));
            AddShadow(title, new Color(0f, 0.5f, 0.7f, 0.7f), new Vector2(0f, -6f));

            MakeText(panel, "Sub", "УПРАВЛЕНИЕ", 30, SubText, center, center,
                new Vector2(0f, 640f), new Vector2(900f, 50f));

            controlButton = MakeButton(panel, "ControlButton", ControlLabel(),
                new Vector2(0f, 510f), new Vector2(620f, 116f), ToggleControl, 36);

            controlHint = MakeText(panel, "ControlHint", ControlHintText(), 26, FaintText, center, center,
                new Vector2(0f, 405f), new Vector2(1000f, 44f));

            MakeText(panel, "Sub2", "МУЗЫКА И ЗВУКИ", 30, SubText, center, center,
                new Vector2(0f, 320f), new Vector2(900f, 50f));

            musicButton = MakeButton(panel, "MusicButton", MusicLabel(G2Audio.MusicEnabled),
                new Vector2(0f, 225f), new Vector2(620f, 104f), ToggleMusic, 38);

            MakeText(panel, "MusicHint", "ФОНОВАЯ МУЗЫКА В МЕНЮ И ЗАЕЗДЕ", 26, FaintText, center, center,
                new Vector2(0f, 148f), new Vector2(1000f, 44f));

            soundButton = MakeButton(panel, "SoundButton", SoundLabel(G2Audio.Enabled),
                new Vector2(0f, 40f), new Vector2(620f, 104f), ToggleSound, 38);

            MakeText(panel, "SoundHint", "ЭФФЕКТЫ И ГУЛ МОТОРА", 26, FaintText, center, center,
                new Vector2(0f, -24f), new Vector2(1000f, 44f));

            MakeText(panel, "Hint", "НАСТРОЙКИ СОХРАНЯЮТСЯ АВТОМАТИЧЕСКИ", 26, FaintText, center, center,
                new Vector2(0f, -420f), new Vector2(1000f, 50f));

            MakeButton(panel, "Back", "НАЗАД", new Vector2(0f, -540f), new Vector2(420f, 110f), CloseOverlays);

            settingsPanel.SetActive(false);
        }

        // ---------- Раскраска ----------

        void BuildPaint(RectTransform root)
        {
            paintPanel = MakePanel(root, "Paint", new Color(0.012f, 0.018f, 0.05f, 1f)).gameObject;
            BlockPanel(paintPanel);
            Transform panel = paintPanel.transform;
            Vector2 center = new Vector2(0.5f, 0.5f);

            var title = MakeText(panel, "Title", "РАСКРАСКА", 88, G2.Cyan, center, center,
                new Vector2(0f, 810f), new Vector2(1000f, 140f));
            AddShadow(title, new Color(0f, 0.5f, 0.7f, 0.7f), new Vector2(0f, -6f));

            paintWalletText = MakeText(panel, "Wallet", "", 34, G2.Gold, center, center,
                new Vector2(0f, 712f), new Vector2(900f, 50f));

            var preview = MakeRect(panel, "Preview");
            preview.anchorMin = center;
            preview.anchorMax = center;
            preview.pivot = center;
            preview.anchoredPosition = new Vector2(0f, 570f);
            preview.sizeDelta = Vector2.zero;
            paintPreview = preview;

            MakeText(panel, "PaintLabel", "КУЗОВ", 30, SubText, center, center,
                new Vector2(0f, 438f), new Vector2(800f, 44f));

            paintSwatches = new Image[G2Cosmetics.PaintCount];
            paintAccentBars = new Image[G2Cosmetics.PaintCount];
            paintFrames = new Image[G2Cosmetics.PaintCount];
            paintLabels = new Text[G2Cosmetics.PaintCount];

            for (int i = 0; i < G2Cosmetics.PaintCount; i++)
            {
                int index = i;
                float x = -340f + (i % 5) * 170f;
                float y = 340f - (i / 5) * 145f;

                var cell = MakeRect(panel, "Paint" + i);
                cell.anchorMin = center;
                cell.anchorMax = center;
                cell.pivot = center;
                cell.anchoredPosition = new Vector2(x, y);
                cell.sizeDelta = new Vector2(155f, 132f);

                paintFrames[i] = MakeImage(cell, "Frame", new Color(0.22f, 0.28f, 0.4f, 0.55f),
                    center, center, Vector2.zero, new Vector2(155f, 132f));
                MakeImage(cell, "Bg", new Color(0.04f, 0.06f, 0.11f, 0.98f),
                    center, center, Vector2.zero, new Vector2(149f, 126f));
                paintSwatches[i] = MakeImage(cell, "Color", Color.white,
                    center, center, new Vector2(0f, 18f), new Vector2(134f, 70f));
                paintAccentBars[i] = MakeImage(cell, "Accent", Color.white,
                    center, center, new Vector2(0f, -18f), new Vector2(134f, 12f));
                paintLabels[i] = MakeText(cell, "Label", "", 18, Color.white,
                    center, center, new Vector2(0f, -46f), new Vector2(150f, 30f));

                AddHitArea(cell, () => ChoosePaint(index));
            }

            MakeText(panel, "RimLabel", "ДИСКИ", 30, SubText, center, center,
                new Vector2(0f, 100f), new Vector2(800f, 44f));

            rimSwatches = new Image[G2Cosmetics.RimCount];
            rimFrames = new Image[G2Cosmetics.RimCount];
            rimLabels = new Text[G2Cosmetics.RimCount];

            for (int i = 0; i < G2Cosmetics.RimCount; i++)
            {
                int index = i;
                float x = -375f + i * 150f;

                var cell = MakeRect(panel, "Rim" + i);
                cell.anchorMin = center;
                cell.anchorMax = center;
                cell.pivot = center;
                cell.anchoredPosition = new Vector2(x, 8f);
                cell.sizeDelta = new Vector2(140f, 112f);

                rimFrames[i] = MakeImage(cell, "Frame", new Color(0.22f, 0.28f, 0.4f, 0.55f),
                    center, center, Vector2.zero, new Vector2(140f, 112f));
                MakeImage(cell, "Bg", new Color(0.04f, 0.06f, 0.11f, 0.98f),
                    center, center, Vector2.zero, new Vector2(134f, 106f));
                rimSwatches[i] = MakeImage(cell, "Color", Color.white,
                    center, center, new Vector2(0f, 12f), new Vector2(120f, 58f));
                rimLabels[i] = MakeText(cell, "Label", "", 17, Color.white,
                    center, center, new Vector2(0f, -36f), new Vector2(136f, 26f));

                AddHitArea(cell, () => ChooseRim(index));
            }

            MakeText(panel, "Hint", "МОНЕТЫ КОПЯТСЯ ПОСЛЕ КАЖДОГО ЗАЕЗДА", 24, FaintText,
                center, center, new Vector2(0f, -198f), new Vector2(1000f, 44f));

            MakeButton(panel, "Back", "НАЗАД", new Vector2(0f, -380f), new Vector2(420f, 110f), ClosePaint, 36);

            paintPanel.SetActive(false);
        }

        void OpenPaint()
        {
            RefreshPaint();
            paintPanel.SetActive(true);
        }

        void ChoosePaint(int index)
        {
            if (!G2Cosmetics.PaintOwned(index) && !G2Cosmetics.BuyPaint(index))
            {
                paintWalletText.text = "НЕ ХВАТАЕТ МОНЕТ: НУЖНО " + G2Cosmetics.PaintPrices[index] + " ◆";
                paintWalletText.color = G2.Magenta;
                return;
            }

            G2Cosmetics.SelectedPaint = index;
            ApplyAppearance();
            RefreshPaint();
        }

        void ChooseRim(int index)
        {
            if (!G2Cosmetics.RimOwned(index) && !G2Cosmetics.BuyRim(index))
            {
                paintWalletText.text = "НЕ ХВАТАЕТ МОНЕТ: НУЖНО " + G2Cosmetics.RimPrices[index] + " ◆";
                paintWalletText.color = G2.Magenta;
                return;
            }

            G2Cosmetics.SelectedRim = index;
            ApplyAppearance();
            RefreshPaint();
        }

        void ApplyAppearance()
        {
            if (Game2Manager.Instance != null) Game2Manager.Instance.RefreshAppearance();
            RebuildCarPreviews();
        }

        void RefreshPaint()
        {
            if (paintPanel == null) return;

            paintWalletText.text = "МОНЕТЫ: " + G2Wallet.Coins + " ◆";
            paintWalletText.color = G2.Gold;

            int selectedPaint = G2Cosmetics.SelectedPaint;
            for (int i = 0; i < G2Cosmetics.PaintCount; i++)
            {
                bool owned = G2Cosmetics.PaintOwned(i);
                bool active = i == selectedPaint;

                Color color = i == 0 ? G2Cars.All[G2Cars.Selected].Body : G2Cosmetics.PaintColors[i];
                paintSwatches[i].color = color;
                if (paintAccentBars[i] != null)
                {
                    paintAccentBars[i].color = G2Cosmetics.AccentForPaint(i, G2Cars.All[G2Cars.Selected]);
                }
                paintFrames[i].color = active ? G2.Cyan : new Color(0.22f, 0.28f, 0.4f, 0.55f);
                paintLabels[i].text = active ? "ВЫБРАНО" : (owned ? "ВЫБРАТЬ" : LabelWithPrice(G2Cosmetics.PaintPrices[i]));
                paintLabels[i].color = active ? G2.Cyan : (owned ? SubText : G2.Gold);
            }

            int selectedRim = G2Cosmetics.SelectedRim;
            for (int i = 0; i < G2Cosmetics.RimCount; i++)
            {
                bool owned = G2Cosmetics.RimOwned(i);
                bool active = i == selectedRim;

                rimSwatches[i].color = G2Cosmetics.RimColors[i];
                rimFrames[i].color = active ? G2.Cyan : new Color(0.22f, 0.28f, 0.4f, 0.55f);
                rimLabels[i].text = active ? "ВЫБРАНО" : (owned ? "ВЫБРАТЬ" : LabelWithPrice(G2Cosmetics.RimPrices[i]));
                rimLabels[i].color = active ? G2.Cyan : (owned ? SubText : G2.Gold);
            }

            RebuildPaintPreview();
        }

        static string LabelWithPrice(int price)
        {
            return price <= 0 ? "БЕСПЛАТНО" : price + " ◆";
        }

        void RebuildPaintPreview()
        {
            if (paintPreview == null) return;

            for (int i = paintPreview.childCount - 1; i >= 0; i--)
            {
                GameObject child = paintPreview.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            CarSkin skin = G2Cars.All[G2Cars.Selected];
            BuildCarPreview(paintPreview, skin, 90f, Vector2.zero, true, 230f);
        }

        void RebuildCarPreviews()
        {
            if (carPreviews == null) return;

            Vector2 center = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < carPreviews.Length; i++)
            {
                if (carPreviews[i] == null) continue;
                Transform preview = carPreviews[i].transform;

                for (int c = preview.childCount - 1; c >= 0; c--)
                {
                    GameObject child = preview.GetChild(c).gameObject;
                    child.SetActive(false);
                    Destroy(child);
                }

                CarSkin skin = G2Cars.All[i];
                BuildCarPreview(preview, skin, PreviewScale(skin.Kind), new Vector2(0f, 34f),
                    i == G2Cars.Selected, 192f);
            }
        }

        // ---------- Постоянные улучшения ----------

        void BuildPerks(RectTransform root)
        {
            perkPanel = MakePanel(root, "Perks", new Color(0.012f, 0.018f, 0.05f, 1f)).gameObject;
            BlockPanel(perkPanel);
            Transform panel = perkPanel.transform;
            Vector2 center = new Vector2(0.5f, 0.5f);

            var title = MakeText(panel, "Title", "УЛУЧШЕНИЯ", 88, G2.Cyan, center, center,
                new Vector2(0f, 810f), new Vector2(1000f, 140f));
            AddShadow(title, new Color(0f, 0.5f, 0.7f, 0.7f), new Vector2(0f, -6f));

            perkWalletText = MakeText(panel, "Wallet", "", 34, G2.Gold, center, center,
                new Vector2(0f, 712f), new Vector2(900f, 50f));

            int count = G2Perks.Names.Length;
            perkFrames = new Image[count];
            perkEffects = new Text[count];
            perkStatus = new Text[count];
            perkPips = new Image[count * G2Perks.MaxLevel];

            for (int i = 0; i < count; i++)
            {
                int index = i;
                float y = 500f - i * 230f;

                var card = MakeRect(panel, "Perk" + i);
                card.anchorMin = center;
                card.anchorMax = center;
                card.pivot = center;
                card.anchoredPosition = new Vector2(0f, y);
                card.sizeDelta = new Vector2(940f, 200f);

                perkFrames[i] = MakeImage(card, "Frame", new Color(0.22f, 0.28f, 0.4f, 0.55f),
                    center, center, Vector2.zero, new Vector2(940f, 200f));
                MakeImage(card, "Bg", new Color(0.04f, 0.06f, 0.11f, 0.98f),
                    center, center, Vector2.zero, new Vector2(930f, 190f));

                MakeText(card, "Name", G2Perks.Names[i], 36, Color.white, center, center,
                    new Vector2(-240f, 46f), new Vector2(440f, 50f));
                perkEffects[i] = MakeText(card, "Effect", "", 25, SubText, center, center,
                    new Vector2(-240f, -12f), new Vector2(440f, 40f));

                for (int level = 0; level < G2Perks.MaxLevel; level++)
                {
                    perkPips[i * G2Perks.MaxLevel + level] = MakeImage(card,
                        "Pip" + i + "_" + level, Color.white, center, center,
                        new Vector2(244f + level * 58f, 46f), new Vector2(42f, 42f));
                }

                perkStatus[i] = MakeText(card, "Status", "", 30, G2.Gold, center, center,
                    new Vector2(320f, -22f), new Vector2(280f, 46f));

                AddHitArea(card, () => ChoosePerk(index));
            }

            MakeText(panel, "Hint", "ПОКУПКИ ПОСТОЯННЫЕ · ДЕЙСТВУЮТ ВО ВСЕХ РЕЖИМАХ",
                24, FaintText, center, center, new Vector2(0f, -170f), new Vector2(1000f, 44f));

            MakeButton(panel, "Back", "НАЗАД", new Vector2(0f, -380f), new Vector2(420f, 110f), ClosePerks, 36);

            perkPanel.SetActive(false);
        }

        void OpenPerks()
        {
            RefreshPerks();
            perkPanel.SetActive(true);
        }

        void ChoosePerk(int index)
        {
            PerkKind kind = (PerkKind)index;

            if (!G2Perks.Maxed(kind) && !G2Perks.Buy(kind))
            {
                perkWalletText.text = "НЕ ХВАТАЕТ МОНЕТ: НУЖНО " + G2Perks.Price(kind) + " ◆";
                perkWalletText.color = G2.Magenta;
                return;
            }

            RefreshPerks();
        }

        void RefreshPerks()
        {
            if (perkPanel == null) return;

            perkWalletText.text = "МОНЕТЫ: " + G2Wallet.Coins + " ◆";
            perkWalletText.color = G2.Gold;

            for (int i = 0; i < G2Perks.Names.Length; i++)
            {
                PerkKind kind = (PerkKind)i;
                int level = G2Perks.Level(kind);
                bool maxed = G2Perks.Maxed(kind);

                perkEffects[i].text = G2Perks.EffectText(kind);
                perkFrames[i].color = maxed ? G2.Cyan : new Color(0.22f, 0.28f, 0.4f, 0.55f);
                perkStatus[i].text = maxed ? "МАКС" : G2Perks.Price(kind) + " ◆";
                perkStatus[i].color = maxed ? G2.Cyan : G2.Gold;

                for (int pip = 0; pip < G2Perks.MaxLevel; pip++)
                {
                    perkPips[i * G2Perks.MaxLevel + pip].color =
                        pip < level ? G2.Cyan : new Color(1f, 1f, 1f, 0.16f);
                }
            }
        }

        // ---------- Карточки усилений ----------

        void BuildUpgrade(RectTransform root)
        {
            upgradePanel = MakePanel(root, "Upgrade", new Color(0.008f, 0.014f, 0.04f, 0.94f)).gameObject;
            BlockPanel(upgradePanel);
            Transform panel = upgradePanel.transform;
            Vector2 center = new Vector2(0.5f, 0.5f);

            var title = MakeText(panel, "Title", "УСИЛЕНИЕ", 96, G2.Cyan, center, center,
                new Vector2(0f, 690f), new Vector2(1000f, 150f));
            AddShadow(title, new Color(0f, 0.5f, 0.7f, 0.7f), new Vector2(0f, -6f));

            MakeText(panel, "Sub", "ВЫБЕРИТЕ ОДНУ КАРТУ", 30, SubText, center, center,
                new Vector2(0f, 590f), new Vector2(900f, 44f));

            upgradeButtons = new UiButton[3];
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                upgradeButtons[i] = MakeButton(panel, "Card" + i, "",
                    new Vector2(0f, 380f - i * 215f), new Vector2(880f, 178f),
                    () => ChooseUpgrade(index), 30);
            }

            upgradeTimer = MakeText(panel, "Timer", "", 30, FaintText, center, center,
                new Vector2(0f, -300f), new Vector2(900f, 50f));

            MakeText(panel, "Hint", "БОНУС ДЕЙСТВУЕТ СРАЗУ ПОСЛЕ ВЫБОРА", 24, FaintText,
                center, center, new Vector2(0f, -360f), new Vector2(1000f, 44f));

            upgradePanel.SetActive(false);
        }

        void ChooseUpgrade(int index)
        {
            if (Game2Manager.Instance != null) Game2Manager.Instance.PickUpgrade(index);
        }

        public void ShowUpgrade(bool show, UpgradeKind[] offer)
        {
            if (upgradePanel == null) return;

            if (show && offer != null)
            {
                for (int i = 0; i < upgradeButtons.Length; i++)
                {
                    if (upgradeButtons[i] == null) continue;

                    if (i >= offer.Length)
                    {
                        upgradeButtons[i].rect.gameObject.SetActive(false);
                        continue;
                    }

                    UpgradeKind kind = offer[i];
                    upgradeButtons[i].rect.gameObject.SetActive(true);
                    upgradeButtons[i].label.text = G2Upgrade.Name(kind) + "\n" + G2Upgrade.Hint(kind);
                    upgradeButtons[i].label.color = G2Upgrade.Color(kind);
                }
            }

            upgradePanel.SetActive(show);
        }

        public void SetUpgradeTimer(float seconds)
        {
            if (upgradeTimer == null) return;

            upgradeTimer.text = seconds > 0.05f
                ? "АВТОВЫБОР ЧЕРЕЗ " + Mathf.CeilToInt(seconds) + " С"
                : "ВЫБОР СЛУЧАЙНОЙ КАРТЫ";
        }

        static float PreviewScale(VehicleKind kind)
        {
            switch (kind)
            {
                case VehicleKind.TruckLong: return 46f;
                case VehicleKind.TruckMedium: return 52f;
                case VehicleKind.Motorcycle: return 78f;
                case VehicleKind.Quad: return 70f;
                case VehicleKind.Formula: return 58f;
                default: return 58f;
            }
        }

        /// <summary>
        /// Превью машины из тех же прямоугольников, что и в игре.
        /// Если задан <paramref name="fitHeight"/>, масштаб уменьшается так,
        /// чтобы даже длинная фура поместилась в отведённое место.
        /// </summary>
        void BuildCarPreview(Transform parent, CarSkin skin, float scale, Vector2 offset,
            bool cosmetic = false, float fitHeight = 0f)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            List<VehiclePart> parts = cosmetic
                ? G2VehicleArt.Build(skin, G2Cosmetics.BodyFor(skin), G2Cosmetics.RimColor,
                    G2Cosmetics.AccentFor(skin))
                : G2VehicleArt.Build(skin, skin.Body, G2VehicleArt.DefaultRim,
                    G2Cosmetics.FactoryAccent(skin));

            if (fitHeight > 0f && parts.Count > 0)
            {
                float minY = float.MaxValue;
                float maxY = float.MinValue;

                for (int i = 0; i < parts.Count; i++)
                {
                    minY = Mathf.Min(minY, parts[i].Y - parts[i].H * 0.5f);
                    maxY = Mathf.Max(maxY, parts[i].Y + parts[i].H * 0.5f);
                }

                float length = Mathf.Max(0.01f, maxY - minY);
                scale = Mathf.Min(scale, fitHeight / length);
                offset -= new Vector2(0f, (maxY + minY) * 0.5f * scale);
            }

            for (int i = 0; i < parts.Count; i++)
            {
                VehiclePart part = parts[i];
                Image image = MakeImage(parent, "Part" + i, part.Color, center, center,
                    offset + new Vector2(part.X * scale, part.Y * scale),
                    new Vector2(part.W * scale, part.H * scale));

                if (part.Soft)
                {
                    image.sprite = G2Soft.RadialSprite;
                    image.type = Image.Type.Simple;
                }
            }
        }

        // ---------- Обновление экранов ----------

        public void OpenRecords()
        {
            CommitNick();
            RefreshRecords();
            recordsPanel.SetActive(true);
        }

        public void OpenCars()
        {
            RebuildCarPreviews();
            RefreshCars();
            carsPanel.SetActive(true);
        }

        public void OpenSettings()
        {
            RefreshSoundLabel();
            settingsPanel.SetActive(true);
        }

        /// <summary>Кнопка «ВЫХОД» в главном меню: закрыть игру.</summary>
        void QuitGame()
        {
            if (Game2Manager.Instance != null) Game2Manager.Instance.QuitGame();
            else Application.Quit();
        }

        /// <summary>Кнопка «ЗАВЕРШИТЬ» на экране аварии: выйти в главное меню.</summary>
        void ExitToMenu()
        {
            CommitNick();
            if (Game2Manager.Instance != null) Game2Manager.Instance.ExitRun();
        }

        /// <summary>Кнопка «НАЧАТЬ» в гараже: сразу запустить заезд.</summary>
        void StartFromGarage()
        {
            if (Game2Manager.Instance != null) Game2Manager.Instance.StartRun();
        }

        /// <summary>Кнопка «ЕЖЕДНЕВНЫЙ ЗАЕЗД» в меню режимов.</summary>
        void StartDaily()
        {
            if (G2Daily.PlayedToday)
            {
                if (modeNotice != null) modeNotice.text = "ЗАЕЗД ДНЯ УЖЕ ПРОЙДЕН";
                return;
            }

            CloseModes();
            if (Game2Manager.Instance != null) Game2Manager.Instance.StartDailyRun();
        }

        void RefreshDailyLabel()
        {
            if (dailyModeButton == null) return;

            if (dailyModeButton.label != null)
            {
                dailyModeButton.label.text = G2Daily.ButtonLabel();
                dailyModeButton.label.color = G2Daily.PlayedToday ? FaintText : Color.white;
            }

            if (dailyModeHint != null) dailyModeHint.text = G2Daily.MenuHint();
        }

        /// <summary>Показывает в HUD, что идёт ежедневный заезд.</summary>
        public void ShowDailyMode(bool daily)
        {
            dailyMode = daily;
            RefreshDailyLabel();
        }

        public void CloseOverlays()
        {
            CancelNickEdit();
            if (recordsPanel != null) recordsPanel.SetActive(false);
            if (carsPanel != null) carsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (paintPanel != null) paintPanel.SetActive(false);
            if (perkPanel != null) perkPanel.SetActive(false);
            if (modePanel != null) modePanel.SetActive(false);
            RefreshMenuCarLabel();
            RefreshDailyLabel();
        }

        /// <summary>«Назад» с раскраски возвращает в гараж, а не в главное меню.</summary>
        void ClosePaint()
        {
            if (paintPanel != null) paintPanel.SetActive(false);
            RefreshCars();
        }

        /// <summary>«Назад» с улучшений тоже возвращает в гараж.</summary>
        void ClosePerks()
        {
            if (perkPanel != null) perkPanel.SetActive(false);
            RefreshCars();
        }

        /// <summary>Системный «назад»: с раскраски и улучшений — в гараж, с остальных панелей — в меню.</summary>
        public void BackFromOverlay()
        {
            if (paintPanel != null && paintPanel.activeSelf)
            {
                ClosePaint();
                return;
            }

            if (modePanel != null && modePanel.activeSelf)
            {
                CloseModes();
                return;
            }

            if (perkPanel != null && perkPanel.activeSelf)
            {
                ClosePerks();
                return;
            }

            CloseOverlays();
        }

        // ---------- Ник игрока ----------

        string NickLabel(bool editing)
        {
            if (!editing) return "НИК: " + G2Nick.Value;

            string caret = (Time.unscaledTime % 1f) < 0.55f ? "|" : " ";
            return "ГОТОВО: " + nickDraft + caret;
        }

        void ToggleNick()
        {
            if (nickEditing) CommitNick();
            else StartNickEdit();
        }

        void StartNickEdit()
        {
            nickEditing = true;
            nickDraft = G2Nick.Value;

            // На телефоне показываем системную клавиатуру, на ПК читаем ввод
            // через Input System.
            if (Application.isMobilePlatform)
            {
                nickKeyboard = TouchScreenKeyboard.Open(nickDraft, TouchScreenKeyboardType.Default,
                    false, false, false, false, "ИМЯ", G2Nick.MaxLength);
            }

            RefreshNickLabel();
        }

        void CommitNick()
        {
            if (!nickEditing) return;

            nickEditing = false;
            CloseNickKeyboard();
            G2Nick.Save(nickDraft);
            if (Game2Manager.Instance != null) Game2Manager.Instance.RenameCrashRecord(G2Nick.Value);
            RefreshNickLabel();
        }

        /// <summary>Идёт ввод имени на экране аварии (заезд не перезапускается).</summary>
        public bool NickEditing
        {
            get { return nickEditing; }
        }

        /// <summary>Отменяет ввод ника (системный «назад»): сохранённое имя не меняется.</summary>
        public bool CancelNickEdit()
        {
            if (!nickEditing) return false;

            nickEditing = false;
            CloseNickKeyboard();
            nickDraft = G2Nick.Value;
            RefreshNickLabel();
            return true;
        }

        void CloseNickKeyboard()
        {
            if (nickKeyboard != null)
            {
                if (nickKeyboard.active) nickKeyboard.active = false;
                nickKeyboard = null;
            }
        }

        void RefreshNickLabel()
        {
            if (nickButton != null && nickButton.label != null)
            {
                nickButton.label.text = NickLabel(nickEditing);
            }

            if (nickHint != null)
            {
                if (nickEditing) nickHint.text = "ВВЕДИТЕ ИМЯ · ENTER — СОХРАНИТЬ";
                else if (highlightPlace > 0) nickHint.text = "ИМЯ ДЛЯ НОВОГО РЕКОРДА";
                else nickHint.text = "ИМЯ ДЛЯ СЛЕДУЮЩЕГО РЕКОРДА";
            }
        }

        void Update()
        {
            TickDistrict();
            TickFork();
            TickStartCount();

            if (!nickEditing) return;

            Input2D.EnsureTick();

            if (crashPanel == null || !crashPanel.activeSelf)
            {
                CancelNickEdit();
                return;
            }

            if (recordsPanel != null && recordsPanel.activeSelf)
            {
                CommitNick();
                return;
            }

            if (nickKeyboard != null)
            {
                if (nickKeyboard.status == TouchScreenKeyboard.Status.Done)
                {
                    nickDraft = G2Nick.Filter(nickKeyboard.text);
                    CommitNick();
                    return;
                }

                if (nickKeyboard.status == TouchScreenKeyboard.Status.Canceled)
                {
                    CancelNickEdit();
                    return;
                }

                if (nickKeyboard.text != null) nickDraft = G2Nick.Filter(nickKeyboard.text);
            }
            else
            {
                if (!string.IsNullOrEmpty(Input2D.TextInput))
                {
                    nickDraft = G2Nick.Filter(nickDraft + Input2D.TextInput);
                }

                if (Input2D.BackspacePressed && nickDraft.Length > 0)
                {
                    nickDraft = nickDraft.Substring(0, nickDraft.Length - 1);
                }

                if (Input2D.EnterPressed)
                {
                    CommitNick();
                    return;
                }
            }

            if (nickDraft.Length > G2Nick.MaxLength)
            {
                nickDraft = nickDraft.Substring(0, G2Nick.MaxLength);
            }

            RefreshNickLabel();
        }

        void ToggleSound()
        {
            G2Audio.Toggle();
            RefreshSoundLabel();
        }

        void ToggleMusic()
        {
            G2Audio.ToggleMusic();
            RefreshSoundLabel();
        }

        /// <summary>Кнопка «ПРОДОЛЖИТЬ» на экране паузы.</summary>
        void ResumeFromPause()
        {
            if (Game2Manager.Instance != null) Game2Manager.Instance.ResumeRun();
        }

        void ToggleControl()
        {
            int next = (int)G2Controls.Mode + 1;
            if (next > 2) next = 0;

            G2Controls.Mode = (G2Controls.ControlMode)next;
            RefreshControlMode();
        }

        void RefreshControlMode()
        {
            if (controlButton != null && controlButton.label != null)
            {
                controlButton.label.text = ControlLabel();
            }

            if (controlHint != null) controlHint.text = ControlHintText();
            if (menuSubText != null) menuSubText.text = G2Controls.MenuHint(G2Controls.Mode);

            ApplyControlPad();
        }

        static string ControlLabel()
        {
            return "УПРАВЛЕНИЕ: " + G2Controls.Name(G2Controls.Mode);
        }

        static string ControlHintText()
        {
            switch (G2Controls.Mode)
            {
                case G2Controls.ControlMode.Tilt: return "ДЕРЖИТЕ НАКЛОН — МАШИНА ЕДЕТ К КРАЮ";
                case G2Controls.ControlMode.Buttons: return "ДВЕ КРУГЛЫЕ КНОПКИ «←» И «→» ВНИЗУ";
                default: return "СВАЙП ВЛЕВО / ВПРАВО";
            }
        }

        /// <summary>Показать экранные кнопки на время заезда (только режим «КНОПКИ»).</summary>
        public void ShowControlPad(bool show)
        {
            padWanted = show;
            ApplyControlPad();
        }

        void ApplyControlPad()
        {
            if (controlPad == null) return;

            controlPad.SetActive(padWanted &&
                G2Controls.Mode == G2Controls.ControlMode.Buttons);
        }

        void RefreshSoundLabel()
        {
            if (musicButton != null && musicButton.label != null)
            {
                musicButton.label.text = MusicLabel(G2Audio.MusicEnabled);
            }

            if (soundButton != null && soundButton.label != null)
            {
                soundButton.label.text = SoundLabel(G2Audio.Enabled);
            }
        }

        static string MusicLabel(bool enabled)
        {
            return enabled ? "МУЗЫКА: ВКЛ" : "МУЗЫКА: ВЫКЛ";
        }

        static string SoundLabel(bool enabled)
        {
            return enabled ? "ЗВУКИ: ВКЛ" : "ЗВУКИ: ВЫКЛ";
        }

        public bool OverlayOpen
        {
            get
            {
                return (recordsPanel != null && recordsPanel.activeSelf)
                    || (carsPanel != null && carsPanel.activeSelf)
                    || (settingsPanel != null && settingsPanel.activeSelf)
                    || (paintPanel != null && paintPanel.activeSelf)
                    || (modePanel != null && modePanel.activeSelf);
            }
        }

        /// <summary>
        /// Ручная проверка нажатия по кнопкам: EventSystem не нужен,
        /// потому что весь ввод уже идёт через Input2D.
        /// Идём с конца списка: последние созданные кнопки лежат сверху,
        /// поэтому «НАЗАД» на открытой панели важнее кнопок меню под ней.
        /// Возвращает true, если нажатие попало в кнопку.
        /// </summary>
        public bool HandlePointer()
        {
            if (!Input2D.Pressed) return false;

            Vector2 point = Input2D.Position;
            for (int i = buttons.Count - 1; i >= 0; i--)
            {
                UiButton button = buttons[i];
                if (button.rect == null || !button.rect.gameObject.activeInHierarchy) continue;

                if (RectTransformUtility.RectangleContainsScreenPoint(button.rect, point, null))
                {
                    if (button.swallow) return true;
                    if (button.action != null) button.action();
                    if (!button.silent) G2Audio.Play(Sfx.Click);
                    return true;
                }
            }

            return false;
        }

        void RefreshRecords()
        {
            List<G2Record> list = G2Records.Load();
            recordsEmpty.gameObject.SetActive(list.Count == 0);

            int best = Game2Manager.Instance != null ? Game2Manager.Instance.Best : 0;
            recordsHint.text = "ЛУЧШИЙ РЕЗУЛЬТАТ: " + best + " ОЧК.   ·   СЧЁТ = МЕТРЫ + 25 ◆";

            for (int r = 0; r < RecordRows; r++)
            {
                for (int c = 0; c < RecordColumns; c++)
                {
                    recordCells[r * RecordColumns + c].text = string.Empty;
                }

                if (r >= list.Count) continue;

                G2Record record = list[r];
                bool hot = r + 1 == highlightPlace;
                Color row = hot ? G2.Cyan : new Color(0.85f, 0.9f, 1f, 1f);

                Text place = recordCells[r * RecordColumns];
                place.text = "#" + (r + 1);
                place.color = r == 0 ? G2.Gold : row;

                Text name = recordCells[r * RecordColumns + 1];
                name.text = string.IsNullOrEmpty(record.name) ? "—" : record.name;
                name.color = hot ? G2.Cyan : new Color(0.78f, 0.84f, 0.96f, 0.95f);

                recordCells[r * RecordColumns + 2].text = record.score.ToString();
                recordCells[r * RecordColumns + 2].color = row;

                recordCells[r * RecordColumns + 3].text = record.distance + " М";
                recordCells[r * RecordColumns + 3].color = row;

                recordCells[r * RecordColumns + 4].text = "◆ " + record.coins;
                recordCells[r * RecordColumns + 4].color = hot ? G2.Gold : new Color(1f, 0.85f, 0.4f, 0.85f);
            }
        }

        void RefreshCars()
        {
            int best = Game2Manager.Instance != null ? Game2Manager.Instance.Best : 0;
            int selected = G2Cars.Selected;

            for (int i = 0; i < G2Cars.All.Length; i++)
            {
                bool unlocked = G2Cars.IsUnlocked(i, best);
                bool active = i == selected;

                carPreviews[i].alpha = unlocked ? 1f : 0.45f;
                if (carLocks[i] != null) carLocks[i].SetActive(!unlocked);
                carNames[i].color = unlocked ? Color.white : FaintText;
                carFrames[i].color = active
                    ? G2.Cyan
                    : new Color(0.22f, 0.28f, 0.4f, 0.55f);

                if (active)
                {
                    carStatus[i].text = "ВЫБРАНО";
                    carStatus[i].color = G2.Cyan;
                }
                else if (unlocked)
                {
                    carStatus[i].text = "ВЫБРАТЬ";
                    carStatus[i].color = SubText;
                }
                else
                {
                    carStatus[i].text = "НУЖНО " + G2Cars.All[i].RequiredBest + " ОЧК.";
                    carStatus[i].color = FaintText;
                }
            }

            if (carsHint != null)
            {
                carsHint.text = "ВАШ РЕКОРД: " + best + " ОЧК." + AbilitySuffix(selected);
                carsHint.color = FaintText;
            }

            RefreshMenuCarLabel();
        }

        void TrySelectCar(int index)
        {
            int best = Game2Manager.Instance != null ? Game2Manager.Instance.Best : 0;

            if (!G2Cars.Select(index, best))
            {
                carsHint.text = "НУЖНО " + G2Cars.All[index].RequiredBest + " ОЧК.";
                carsHint.color = G2.Gold;
                return;
            }

            if (Game2Manager.Instance != null) Game2Manager.Instance.ApplySelectedCar();
            RebuildCarPreviews();
            RefreshCars();
        }

        void RefreshMenuCarLabel()
        {
            if (menuCarText != null)
            {
                int id = G2Cars.Selected;
                menuCarText.text = "МАШИНА: " + G2Cars.All[id].Name + AbilitySuffix(id);
            }
        }

        static string AbilitySuffix(int carIndex)
        {
            AbilityKind kind = G2Ability.Of(G2Cars.All[carIndex].Kind);
            if (kind == AbilityKind.None) return string.Empty;
            return "  ·  СПЕЦ: " + G2Ability.Name(kind);
        }

        /// <summary>Покрышки-жизни вертикальной колонкой в правом верхнем углу, под спидометром.</summary>
        void BuildLives(RectTransform root)
        {
            var holder = MakeRect(root, "Lives");
            holder.anchorMin = Vector2.one;
            holder.anchorMax = Vector2.one;
            holder.pivot = Vector2.one;
            holder.anchoredPosition = Vector2.zero;
            holder.sizeDelta = Vector2.zero;
            livesRoot = holder.gameObject;

            lifeIcons = new CanvasGroup[G2.MaxLives];
            Sprite wheelSprite = CreateWheelSprite();
            Vector2 center = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < G2.MaxLives; i++)
            {
                var cell = MakeRect(holder, "Wheel" + i);
                cell.anchorMin = Vector2.one;
                cell.anchorMax = Vector2.one;
                cell.pivot = new Vector2(0.5f, 0.5f);
                cell.anchoredPosition = new Vector2(-62f, -196f - i * 72f);
                cell.sizeDelta = new Vector2(68f, 68f);

                lifeIcons[i] = cell.gameObject.AddComponent<CanvasGroup>();

                var icon = MakeImage(cell, "Wheel", Color.white, center, center, Vector2.zero, new Vector2(68f, 68f));
                icon.sprite = wheelSprite;
                icon.preserveAspect = true;
            }

            SetLives(G2.StartLives);
            ShowLives(false);
        }

        // ---------- Кнопка паузы ----------

        /// <summary>Прозрачный значок паузы в верхнем левом углу: виден только в заезде.</summary>
        void BuildPauseButton(RectTransform root)
        {
            RectTransform rt = MakeRect(root, "PauseButton");
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(36f, -148f);
            rt.sizeDelta = new Vector2(96f, 96f);

            var icon = MakeImage(rt, "Icon", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(84f, 84f));
            icon.sprite = CreatePauseSprite();
            icon.preserveAspect = true;

            pauseButton = new UiButton { rect = rt, action = PauseRun };
            buttons.Add(pauseButton);

            rt.gameObject.SetActive(false);
        }

        /// <summary>
        /// Прозрачный значок паузы: две скруглённые вертикальные полосы
        /// с мягким тёмным контуром. Фона и рамки нет — только сам символ.
        /// </summary>
        static Sprite CreatePauseSprite()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color top = new Color(0.92f, 0.99f, 1f);
            Color bottom = new Color(0.45f, 0.88f, 1f);
            Color outline = new Color(0.01f, 0.03f, 0.07f);
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f;
                    float v = y + 0.5f;

                    float d = Mathf.Min(
                        RoundedBarDistance(u, v, 44f),
                        RoundedBarDistance(u, v, 84f));

                    float inA = Mathf.Clamp01(0.5f - d);
                    float outA = Mathf.Clamp01(0.5f - (d - 2.4f));

                    Color c;
                    if (inA > 0f)
                    {
                        float t = Mathf.InverseLerp(18f, 110f, v);
                        c = Color.Lerp(bottom, top, t);
                        c.a = inA;
                    }
                    else if (outA > 0f)
                    {
                        c = outline;
                        c.a = outA * 0.55f;
                    }
                    else
                    {
                        c = new Color(0f, 0f, 0f, 0f);
                    }

                    px[y * size + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Расстояние до скруглённой полосы паузы (отрицательное внутри).</summary>
        static float RoundedBarDistance(float x, float y, float centerX)
        {
            const float halfWidth = 12f;
            const float halfHeight = 38f;
            const float radius = 11f;
            const float centerY = 64f;

            float dx = Mathf.Abs(x - centerX) - (halfWidth - radius);
            float dy = Mathf.Abs(y - centerY) - (halfHeight - radius);
            float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) +
                                       Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            return outside + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
        }

        void PauseRun()
        {
            if (Game2Manager.Instance != null) Game2Manager.Instance.PauseRun();
        }

        public void ShowPauseButton(bool show)
        {
            if (pauseButton != null) pauseButton.rect.gameObject.SetActive(show);
        }

        // ---------- Экранные кнопки управления ----------

        /// <summary>
        /// Две круглые кнопки руля внизу для режима «КНОПКИ»: тап по стрелке
        /// переводит машину на соседнюю полосу. Кнопки нарисованы кодом —
        /// тёмный диск, неоновое кольцо и мягкое свечение.
        /// </summary>
        void BuildControlPad(RectTransform root)
        {
            var pad = MakeRect(root, "ControlPad");
            Stretch(pad);
            controlPad = pad.gameObject;

            Sprite buttonSprite = CreatePadSprite();
            Sprite arrowSprite = CreateArrowSprite();

            MakePadButton(pad, "Left", false, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(36f, 84f), buttonSprite, arrowSprite, () => Input2D.PressLaneButton(-1));
            MakePadButton(pad, "Right", true, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-36f, 84f), buttonSprite, arrowSprite, () => Input2D.PressLaneButton(1));

            controlPad.SetActive(false);
        }

        void MakePadButton(Transform parent, string name, bool right, Vector2 anchor,
            Vector2 pivot, Vector2 pos, Sprite sprite, Sprite arrowSprite, System.Action action)
        {
            RectTransform rt = MakeRect(parent, name);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(250f, 250f);

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = sprite;
            bg.type = Image.Type.Simple;
            bg.preserveAspect = true;
            bg.color = Color.white;
            bg.raycastTarget = false;

            // Стрелка нарисована кодом: полупрозрачный объёмный силуэт
            // со светлой верхней гранью и тёмным нижним ребром.
            var arrow = MakeImage(rt, "Arrow", Color.white, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190f, 190f));
            arrow.sprite = arrowSprite;
            arrow.type = Image.Type.Simple;
            arrow.preserveAspect = true;
            if (!right) arrow.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            var pulse = rt.gameObject.AddComponent<PadButtonPulse>();
            pulse.Bind(rt);

            AddHitArea(rt, () =>
            {
                action();
                pulse.Pulse();
            });
        }

        // ---------- Кнопка «СПЕЦ» ----------

        /// <summary>
        /// Круглая кнопка спецприёма внизу по центру: иконка способности,
        /// кольцо перезарядки и полоска оставшегося времени действия.
        /// </summary>
        void BuildAbilityButton(RectTransform root)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);

            RectTransform rt = MakeRect(root, "Ability");
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 28f);
            rt.sizeDelta = new Vector2(160f, 160f);
            abilityRoot = rt;

            var disc = MakeImage(rt, "Disc", Color.white, center, center,
                Vector2.zero, new Vector2(160f, 160f));
            disc.sprite = CreatePadSprite();
            disc.preserveAspect = true;

            var ring = MakeImage(rt, "Cooldown", Color.white, center, center,
                Vector2.zero, new Vector2(170f, 170f));
            ring.sprite = CreateAbilityRingSprite();
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 1f;
            ring.preserveAspect = true;
            abilityRing = ring;

            var icon = MakeRect(rt, "Icon");
            icon.anchorMin = center;
            icon.anchorMax = center;
            icon.pivot = center;
            icon.anchoredPosition = new Vector2(0f, 18f);
            icon.sizeDelta = new Vector2(84f, 84f);
            abilityIcon = icon;
            abilityIconGroup = icon.gameObject.AddComponent<CanvasGroup>();

            abilityLabel = MakeText(rt, "Label", "СПЕЦ", 22, Color.white, center, center,
                new Vector2(0f, -48f), new Vector2(150f, 30f));

            var pulse = rt.gameObject.AddComponent<PadButtonPulse>();
            pulse.Bind(rt);

            AddHitArea(rt, () =>
            {
                ActivateAbilityFromUi();
                pulse.Pulse();
            }, false, true);

            // Полоска времени действия над кнопкой.
            var bar = MakeRect(root, "AbilityBar");
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 208f);
            bar.sizeDelta = new Vector2(150f, 10f);
            abilityBar = bar.gameObject;

            MakeImage(bar, "Bg", new Color(0.02f, 0.04f, 0.08f, 0.85f), center, center,
                Vector2.zero, new Vector2(150f, 10f));

            var fill = MakeImage(bar, "Fill", Color.white, center, center,
                Vector2.zero, new Vector2(146f, 6f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            abilityBarFill = fill;

            abilityBar.SetActive(false);
            rt.gameObject.SetActive(false);
        }

        /// <summary>Иконка способности: несколько простых фигур из прямоугольников и кругов.</summary>
        void BuildAbilityIcon(AbilityKind kind)
        {
            if (abilityIcon == null) return;

            for (int i = abilityIcon.childCount - 1; i >= 0; i--)
            {
                Transform child = abilityIcon.GetChild(i);
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            Color c = G2Ability.Color(kind);

            switch (kind)
            {
                case AbilityKind.Siren:
                    IconDisc("Red", new Color(1f, 0.16f, 0.22f), -18f, 8f, 28f);
                    IconDisc("Blue", new Color(0.16f, 0.45f, 1f), 18f, 8f, 28f);
                    IconPart("Base", new Color(0.58f, 0.66f, 0.8f), 0f, -20f, 58f, 9f);
                    break;

                case AbilityKind.Nitro:
                {
                    Color outer = new Color(1f, 0.52f, 0.12f);
                    Color inner = new Color(1f, 0.93f, 0.5f);
                    IconPart("F1", outer, 0f, -26f, 58f, 12f);
                    IconPart("F2", outer, 0f, -14f, 44f, 12f);
                    IconPart("F3", outer, 0f, -2f, 28f, 12f);
                    IconPart("F4", outer, 0f, 10f, 14f, 12f);
                    IconPart("Core", inner, 0f, -8f, 10f, 34f);
                    break;
                }

                case AbilityKind.Jump:
                    IconPart("Stem", c, 0f, 0f, 12f, 44f);
                    IconPart("ArmL", c, -12f, 20f, 10f, 30f, -45f);
                    IconPart("ArmR", c, 12f, 20f, 10f, 30f, 45f);
                    IconPart("Ground", new Color(0.5f, 0.8f, 0.55f), 0f, -30f, 56f, 7f);
                    break;

                case AbilityKind.Split:
                {
                    Color lane = new Color(0.72f, 0.8f, 0.92f);
                    IconPart("LaneL", lane, -22f, 0f, 8f, 76f);
                    IconPart("LaneR", lane, 22f, 0f, 8f, 76f);
                    IconPart("Body", c, 0f, 0f, 12f, 40f);
                    IconDisc("WheelTop", c, 0f, 24f, 14f);
                    IconDisc("WheelBottom", c, 0f, -24f, 14f);
                    break;
                }

                case AbilityKind.SlowMo:
                    IconDisc("Dial", c, 0f, 2f, 78f);
                    IconDisc("Hole", new Color(0.04f, 0.09f, 0.16f), 0f, 2f, 64f);
                    IconPart("HandV", c, 0f, 12f, 6f, 24f);
                    IconPart("HandH", c, 9f, 2f, 18f, 6f);
                    break;

                case AbilityKind.Shield:
                {
                    Color dark = new Color(0.16f, 0.32f, 0.55f);
                    IconDisc("Body", dark, 0f, 2f, 50f);
                    IconPart("Top", c, 0f, 26f, 58f, 10f);
                    IconPart("Left", c, -24f, 8f, 10f, 38f, 8f);
                    IconPart("Right", c, 24f, 8f, 10f, 38f, -8f);
                    IconPart("BottomL", c, -11f, -23f, 10f, 34f, 35f);
                    IconPart("BottomR", c, 11f, -23f, 10f, 34f, -35f);
                    break;
                }

                case AbilityKind.Ram:
                    IconPart("Stem", c, 0f, 0f, 14f, 48f);
                    IconPart("ArmL", c, -13f, 22f, 11f, 32f, -45f);
                    IconPart("ArmR", c, 13f, 22f, 11f, 32f, 45f);
                    IconPart("Bumper", new Color(1f, 0.76f, 0.35f), 0f, -28f, 64f, 8f);
                    break;

                default:
                    IconPart("Dash", new Color(0.55f, 0.62f, 0.75f), 0f, 0f, 48f, 8f);
                    break;
            }
        }

        void IconPart(string name, Color color, float x, float y, float w, float h, float angle = 0f)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            var image = MakeImage(abilityIcon, name, color, center, center,
                new Vector2(x, y), new Vector2(w, h));
            if (angle != 0f) image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        void IconDisc(string name, Color color, float x, float y, float size)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            var image = MakeImage(abilityIcon, name, color, center, center,
                new Vector2(x, y), new Vector2(size, size));
            image.sprite = CreateAbilityDiscSprite();
            image.preserveAspect = true;
        }

        public void SetAbilityKind(AbilityKind kind)
        {
            abilityKindShown = kind;
            abilityColor = G2Ability.Color(kind);
            if (abilityRing != null) abilityRing.color = abilityColor;
            if (abilityBarFill != null) abilityBarFill.color = abilityColor;
            BuildAbilityIcon(kind);
            RefreshAbilityVisibility();
        }

        /// <summary>Показывает кнопку только в заезде; у «НЕОНА» способности нет.</summary>
        public void ShowAbility(bool show)
        {
            abilityWanted = show;
            RefreshAbilityVisibility();
        }

        void RefreshAbilityVisibility()
        {
            if (abilityRoot == null) return;

            bool visible = abilityWanted && abilityKindShown != AbilityKind.None;
            abilityRoot.gameObject.SetActive(visible);
            if (!visible && abilityBar != null) abilityBar.SetActive(false);
        }

        void ActivateAbilityFromUi()
        {
            if (Game2Manager.Instance != null) Game2Manager.Instance.ActivateAbility();
        }

        /// <summary>Обновляет кольцо перезарядки, иконку и полоску времени.</summary>
        public void SetAbility(AbilityKind kind, bool active, float left, float total,
            float cooldownLeft, float cooldownTotal)
        {
            if (abilityRoot == null) return;
            if (kind != abilityKindShown) SetAbilityKind(kind);

            bool ready = kind != AbilityKind.None && !active && cooldownLeft <= 0.0001f;

            if (abilityIconGroup != null)
            {
                abilityIconGroup.alpha = ready || active ? 1f : 0.4f;
            }

            if (abilityLabel != null)
            {
                abilityLabel.color = ready || active
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.5f);
            }

            if (abilityRing != null)
            {
                abilityRing.fillAmount = active || ready
                    ? 1f
                    : Mathf.Clamp01(cooldownTotal > 0.0001f
                        ? 1f - cooldownLeft / cooldownTotal
                        : 1f);

                float alpha = active || ready ? 1f : 0.55f;
                abilityRing.color = new Color(abilityColor.r, abilityColor.g,
                    abilityColor.b, alpha);
            }

            if (abilityBar != null)
            {
                abilityBar.SetActive(active);
                if (active && abilityBarFill != null)
                {
                    abilityBarFill.fillAmount = total > 0.0001f
                        ? Mathf.Clamp01(left / total)
                        : 0f;
                }
            }
        }

        /// <summary>Белый круг с мягким краем для иконок способностей.</summary>
        static Sprite CreateAbilityDiscSprite()
        {
            if (abilityDiscSprite != null) return abilityDiscSprite;

            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);

                    float a = Mathf.Clamp01((1f - r) * size * 0.5f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(px);
            tex.Apply();

            abilityDiscSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            return abilityDiscSprite;
        }

        /// <summary>Тонкое кольцо перезарядки, заливается по кругу.</summary>
        static Sprite CreateAbilityRingSprite()
        {
            if (abilityRingSprite != null) return abilityRingSprite;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);

                    float inner = Mathf.Clamp01((r - 0.86f) * size * 0.5f);
                    float outer = Mathf.Clamp01((1f - r) * size * 0.5f);
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Min(inner, outer));
                }
            }

            tex.SetPixels(px);
            tex.Apply();

            abilityRingSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            return abilityRingSprite;
        }

        /// <summary>Круглая кнопка руля: тёмный диск, кольцо и свечение.</summary>
        static Sprite CreatePadSprite()
        {
            const int size = 192;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color cyan = new Color(0.20f, 0.82f, 1f);
            Color fillCenter = new Color(0.10f, 0.21f, 0.38f);
            Color fillEdge = new Color(0.03f, 0.06f, 0.14f);
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);

                    Color c = new Color(0f, 0f, 0f, 0f);

                    // Мягкое внешнее свечение.
                    if (r > 0.86f && r < 1.04f)
                    {
                        float glow = 1f - Mathf.InverseLerp(0.90f, 1.04f, r);
                        c = cyan;
                        c.a = glow * 0.28f;
                    }

                    // Основной диск с лёгким градиентом.
                    if (r < 0.94f)
                    {
                        float edge = Mathf.Clamp01((0.94f - r) / 0.05f);
                        Color fill = Color.Lerp(fillCenter, fillEdge, Mathf.Clamp01(r / 0.94f));
                        fill.a = 0.66f * edge;

                        if (fill.a >= c.a) c = fill;
                    }

                    // Неоновое кольцо.
                    if (r > 0.82f && r < 0.92f)
                    {
                        float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.87f) / 0.045f);
                        Color rc = Color.Lerp(c, cyan, ring);
                        rc.a = Mathf.Max(c.a, ring * 0.9f);
                        c = rc;
                    }

                    // Тонкое внутреннее кольцо.
                    if (r > 0.56f && r < 0.60f)
                    {
                        float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.58f) / 0.02f);
                        Color rc = Color.Lerp(c, Color.white, ring * 0.22f);
                        rc.a = Mathf.Max(c.a, ring * 0.12f);
                        c = rc;
                    }

                    // Верхний блик.
                    if (r > 0.66f && r < 0.78f && v > 0.15f)
                    {
                        float arc = Mathf.Clamp01(1f - Mathf.Abs(r - 0.72f) / 0.04f);
                        arc *= Mathf.Clamp01((v - 0.15f) / 0.35f);
                        Color rc = Color.Lerp(c, Color.white, arc * 0.18f);
                        rc.a = Mathf.Max(c.a, arc * 0.14f);
                        c = rc;
                    }

                    px[y * size + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Объёмная полупрозрачная стрелка для кнопок руля: заливка с
        /// градиентом, светлая верхняя грань, тёмное нижнее ребро и
        /// смещённая тень позади, которая даёт толщину.
        /// </summary>
        static Sprite CreateArrowSprite()
        {
            const int size = 128;
            const int samples = 3;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Накопление с учётом альфы даёт гладкие края.
                    float sr = 0f, sg = 0f, sb = 0f, sa = 0f;

                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float u = (x + (sx + 0.5f) / samples) / size * 2f - 1f;
                            float v = (y + (sy + 0.5f) / samples) / size * 2f - 1f;
                            Color s = SampleArrow(u, v);
                            sr += s.r * s.a;
                            sg += s.g * s.a;
                            sb += s.b * s.a;
                            sa += s.a;
                        }
                    }

                    if (sa <= 0.0001f)
                    {
                        px[y * size + x] = new Color(0f, 0f, 0f, 0f);
                    }
                    else
                    {
                        float a = sa / (samples * samples);
                        px[y * size + x] = new Color(sr / sa, sg / sa, sb / sa, a);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Пиксель стрелки: заливка, грани и тень позади.</summary>
        static Color SampleArrow(float u, float v)
        {
            if (!ArrowContains(u, v))
            {
                // Смещённая тень читается как толщина силуэта.
                if (!ArrowContains(u - 0.04f, v + 0.04f)) return new Color(0f, 0f, 0f, 0f);
                return new Color(0.01f, 0.04f, 0.07f, 0.5f);
            }

            float t = Mathf.InverseLerp(-0.46f, 0.46f, v);
            Color low = new Color(0.05f, 0.30f, 0.47f);
            Color mid = new Color(0.38f, 0.80f, 0.96f);
            Color high = new Color(0.90f, 0.99f, 1f);
            Color c = t < 0.5f
                ? Color.Lerp(low, mid, t * 2f)
                : Color.Lerp(mid, high, (t - 0.5f) * 2f);

            if (!ArrowContains(u, v + 0.045f)) c = Color.Lerp(c, Color.white, 0.8f);
            if (!ArrowContains(u, v - 0.045f)) c = Color.Lerp(c, new Color(0.02f, 0.12f, 0.20f), 0.7f);

            c.a = 0.82f;
            return c;
        }

        /// <summary>Силуэт стрелки вправо: древко и треугольный наконечник.</summary>
        static bool ArrowContains(float u, float v)
        {
            if (u >= -0.62f && u <= 0.12f && Mathf.Abs(v) <= 0.21f) return true;

            if (u > 0.12f && u <= 0.64f)
            {
                float t = (u - 0.12f) / 0.52f;
                return Mathf.Abs(v) <= Mathf.Lerp(0.47f, 0f, t);
            }

            return false;
        }

        /// <summary>
        /// Покрышка-жизнь: тёмная резина с протектором, светлый пятиспицевый
        /// диск и яркий внешний обод. Светлый обод держит колесо на тёмной
        /// дороге и не даёт ему сливаться с фоном.
        /// </summary>
        static Sprite CreateWheelSprite()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color tireDark = new Color(0.075f, 0.085f, 0.11f);
            Color tireSide = new Color(0.23f, 0.26f, 0.32f);
            Color edge = new Color(0.78f, 0.87f, 0.98f);
            Color rimLight = new Color(0.93f, 0.96f, 1f);
            Color rimDark = new Color(0.40f, 0.45f, 0.55f);
            Color gap = new Color(0.07f, 0.09f, 0.13f);
            Color hubLight = new Color(0.72f, 0.80f, 0.92f);
            Color hubDark = new Color(0.18f, 0.21f, 0.27f);
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    Color sum = Color.black;

                    // 3×3 подпикселя дают гладкий край без рваных ступенек.
                    for (int sy = 0; sy < 3; sy++)
                    {
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float u = (x + (sx + 0.5f) / 3f) / size * 2f - 1f;
                            float v = (y + (sy + 0.5f) / 3f) / size * 2f - 1f;
                            float r = Mathf.Sqrt(u * u + v * v);

                            if (r > 0.995f) continue;

                            hits++;

                            float ang = Mathf.Atan2(v, u);
                            Color c;

                            if (r > 0.70f)
                            {
                                // Резина: тёмный протектор и светлый внешний обод.
                                float k = Mathf.InverseLerp(0.70f, 0.98f, r);
                                c = Color.Lerp(tireSide, tireDark, k * 0.85f);

                                float tread = Mathf.Cos(ang * 14f);
                                if (tread > 0.35f) c = Color.Lerp(c, tireDark, 0.45f);

                                if (r > 0.90f)
                                {
                                    c = Color.Lerp(c, edge,
                                        Mathf.InverseLerp(0.90f, 0.985f, r) * 0.85f);
                                }

                                // Мягкий блик сверху слева.
                                float gloss = Mathf.Clamp01(1f -
                                    ((u + 0.30f) * (u + 0.30f) + (v - 0.42f) * (v - 0.42f)) / 0.10f);
                                c = Color.Lerp(c, Color.white, gloss * 0.16f);
                            }
                            else if (r > 0.52f)
                            {
                                // Светлый обод диска.
                                float k = Mathf.InverseLerp(0.52f, 0.70f, r);
                                c = Color.Lerp(rimLight, rimDark, k * 0.75f);
                                if (r < 0.545f) c = Color.Lerp(c, gap, 0.5f);
                            }
                            else if (r > 0.17f)
                            {
                                // Пять спиц, между ними тёмные просветы.
                                float spoke = Mathf.Cos(ang * 5f);
                                float k = Mathf.InverseLerp(0.17f, 0.52f, r);
                                c = spoke > 0.22f
                                    ? Color.Lerp(rimDark, rimLight, 0.35f + 0.65f * k)
                                    : gap;
                                if (r > 0.49f) c = Color.Lerp(c, rimDark, 0.4f);
                            }
                            else
                            {
                                // Ступица.
                                c = Color.Lerp(hubLight, hubDark, r / 0.17f);
                            }

                            sum += c;
                        }
                    }

                    int i = y * size + x;

                    if (hits == 0)
                    {
                        px[i] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }

                    Color color = sum / hits;
                    color.a = hits / 9f;
                    px[i] = color;
                }
            }

            tex.SetPixels(px);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        void LoadFont()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (font == null)
            {
                try
                {
                    font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                catch
                {
                    font = null;
                }
            }

            if (font == null)
            {
                font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Roboto", "Arial", "Liberation Sans" }, 64);
            }
        }

        public void SetHud(int score, int best, int coins, float speed, bool daily = false,
            RunMode mode = RunMode.Classic, int distance = 0)
        {
            if (dailyMode) daily = true;

            hudMode = mode;
            hudDistance = distance;

            scoreText.text = score + " ОЧК.";

            if (daily)
            {
                bestText.text = "ЗАЕЗД ДНЯ";
                bestText.color = G2.Gold;
            }
            else if (mode == RunMode.Sprint)
            {
                bestText.text = "СПРИНТ · " + Mathf.Min(distance, G2Modes.SprintGoal) +
                    " / " + G2Modes.SprintGoal + " М";
                bestText.color = G2.Cyan;
            }
            else if (mode == RunMode.Rush)
            {
                bestText.text = "НАТИСК · РЕКОРД " + G2Modes.RushBest + " ОЧК.";
                bestText.color = new Color(1f, 0.64f, 0.3f, 0.95f);
            }
            else
            {
                bestText.text = "РЕКОРД " + best + " ОЧК.";
                bestText.color = SubText;
            }

            coinText.text = "◆ " + coins;
            speedText.text = Mathf.RoundToInt(speed * 3.6f) + " КМ/Ч";
        }

        /// <summary>Комбо, слипстрим и усиления одной строкой. Пустая строка скрывает её.</summary>
        public void SetStatus(string text)
        {
            if (statusText == null) return;

            if (statusText.text != text) statusText.text = text;
            statusText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>Строка миссии под комбо: обычный прогресс или золотое «выполнено».</summary>
        public void SetMission(string text, bool done)
        {
            if (missionText == null) return;

            if (missionText.text != text) missionText.text = text;
            missionText.color = done
                ? G2.GoldLight
                : new Color(0.55f, 0.82f, 1f, 0.82f);
            missionText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>
        /// Отставание или преимущество над призраком лучшего заезда.
        /// Плюс — призрак впереди, минус — игрок уже обогнал его темп.
        /// </summary>
        public void SetGhostPace(float gap)
        {
            if (ghostText == null) return;

            int meters = Mathf.RoundToInt(Mathf.Abs(gap));

            if (meters <= 1)
            {
                ghostText.text = "ПРИЗРАК РЯДОМ";
                ghostText.color = new Color(0.85f, 0.9f, 1f, 0.72f);
            }
            else if (gap > 0f)
            {
                ghostText.text = "ПРИЗРАК ВПЕРЕДИ · " + meters + " М";
                ghostText.color = new Color(0.62f, 0.95f, 1f, 0.7f);
            }
            else
            {
                ghostText.text = "ПРИЗРАК ПОЗАДИ · " + meters + " М";
                ghostText.color = new Color(1f, 0.86f, 0.45f, 0.75f);
            }

            if (!ghostText.gameObject.activeSelf) ghostText.gameObject.SetActive(true);
        }

        public void HideGhostPace()
        {
            if (ghostText == null) return;

            ghostText.text = string.Empty;
            ghostText.gameObject.SetActive(false);
        }

        /// <summary>Показывает название нового квартала и плавно убирает его.</summary>
        public void ShowDistrict(string name, Color accent)
        {
            if (districtText == null || districtGroup == null) return;

            districtText.text = "КВАРТАЛ · " + name;
            districtText.color = accent;
            districtGroup.alpha = 1f;
            districtHideAt = Time.unscaledTime + 2.1f;
        }

        public void HideDistrict()
        {
            if (districtGroup == null) return;
            districtGroup.alpha = 0f;
        }

        /// <summary>Короткая надпись по центру экрана для события, а не района.</summary>
        public void ShowBanner(string text, Color accent)
        {
            if (districtText == null || districtGroup == null) return;

            districtText.text = text;
            districtText.color = accent;
            districtGroup.alpha = 1f;
            districtHideAt = Time.unscaledTime + 2.4f;
        }

        /// <summary>Крупная цифра обратного отсчёта или надпись «ГАЗ!».</summary>
        public void ShowStartCount(string text, Color accent)
        {
            if (startText == null) return;

            if (startText.text != text) startPopAt = Time.unscaledTime;
            startText.text = text;
            startText.color = accent;
            startText.gameObject.SetActive(true);
        }

        public void HideStartCount()
        {
            if (startText == null) return;

            startText.gameObject.SetActive(false);
        }

        /// <summary>Лёгкий «пружинный» масштаб при смене цифры отсчёта.</summary>
        void TickStartCount()
        {
            if (startText == null || !startText.gameObject.activeSelf) return;

            float k = Mathf.Clamp01((Time.unscaledTime - startPopAt) / 0.22f);
            float scale = 1.18f - 0.18f * k;
            startText.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        void TickDistrict()
        {
            if (districtGroup == null || districtGroup.alpha <= 0f) return;

            float left = districtHideAt - Time.unscaledTime;
            districtGroup.alpha = left <= 0f ? 0f : Mathf.Clamp01(left / 0.7f);
        }

        /// <summary>Подпись развилки: какие награды ждут слева и справа.</summary>
        public void ShowFork(string left, string right)
        {
            if (forkText == null || forkGroup == null) return;

            forkText.text = "РАЗВИЛКА · СЛЕВА: " + left + " · СПРАВА: " + right;
            forkGroup.alpha = 1f;
            forkHideAt = Time.unscaledTime + 2.6f;
        }

        public void HideFork()
        {
            if (forkGroup == null) return;
            forkGroup.alpha = 0f;
        }

        void TickFork()
        {
            if (forkGroup == null || forkGroup.alpha <= 0f) return;

            float left = forkHideAt - Time.unscaledTime;
            forkGroup.alpha = left <= 0f ? 0f : Mathf.Clamp01(left / 0.7f);
        }

        public void ShowMenu(bool show)
        {
            menuPanel.SetActive(show);
            if (show)
            {
                CloseModes();
                if (menuNotice != null) menuNotice.text = string.Empty;
                RefreshDailyLabel();
            }
        }

        public void ShowCrash(bool show, int score, int best, int place = 0,
            bool repeat = true, bool daily = false, int runCoins = 0)
        {
            if (show)
            {
                SetCrashMode(true);
                crashTitle.text = "АВАРИЯ";
                crashTitle.color = G2.Magenta;
                SetTitleShadow(new Color(0.45f, 0f, 0.25f, 0.8f));
                crashScoreText.text = score + " ОЧК.";
                crashBestText.color = daily ? G2.Gold : G2.Cyan;

                if (daily)
                {
                    crashBestText.text = "ЗАЕЗД ДНЯ: " + score + " ОЧК.";
                }
                else if (hudMode == RunMode.Sprint)
                {
                    crashBestText.text = "СПРИНТ · " + Mathf.Min(hudDistance, G2Modes.SprintGoal) +
                        " / " + G2Modes.SprintGoal + " М";
                }
                else if (hudMode == RunMode.Rush)
                {
                    crashBestText.text = "НАТИСК · РЕКОРД " + G2Modes.RushBest + " ОЧК.";
                    crashBestText.color = new Color(1f, 0.64f, 0.3f, 0.95f);
                }
                else
                {
                    crashBestText.text = "РЕКОРД " + best + " ОЧК.";
                }
                crashWalletText.text = runCoins > 0
                    ? "◆ +" + runCoins + " · В КОПИЛКЕ " + G2Wallet.Coins
                    : "◆ " + G2Wallet.Coins + " В КОПИЛКЕ";
                highlightPlace = place;

                if (place > 0)
                {
                    crashPlaceText.text = "МЕСТО В ТАБЛИЦЕ: #" + place;
                    crashPlaceText.color = place == 1 ? G2.Gold : G2.Cyan;
                }
                else
                {
                    crashPlaceText.text = daily ? "ПОПЫТКА ДНЯ ЗАЧТЕНА" : string.Empty;
                }

                crashPrompt.text = daily
                    ? "ПОПРОБУЙТЕ СНОВА ЗАВТРА"
                    : "НАЖМИТЕ, ЧТОБЫ ПОВТОРИТЬ";
                crashPrompt.gameObject.SetActive(repeat);

                RefreshNickLabel();
            }
            else
            {
                CancelNickEdit();
                highlightPlace = 0;
            }
            crashPanel.SetActive(show);
        }

        /// <summary>
        /// Экран паузы: тот же экран, что после аварии, но с заголовком
        /// «ПАУЗА» и кнопками «ПРОДОЛЖИТЬ» / «ЗАВЕРШИТЬ».
        /// </summary>
        public void ShowPause(bool show, int score, int best, bool daily = false)
        {
            if (show)
            {
                SetCrashMode(false);
                crashTitle.text = "ПАУЗА";
                crashTitle.color = G2.Cyan;
                SetTitleShadow(new Color(0f, 0.5f, 0.7f, 0.7f));
                crashScoreText.text = score + " ОЧК.";
                crashBestText.color = daily ? G2.Gold : G2.Cyan;

                if (daily)
                {
                    crashBestText.text = "ЗАЕЗД ДНЯ";
                }
                else if (hudMode == RunMode.Sprint)
                {
                    crashBestText.text = "СПРИНТ · " + Mathf.Min(hudDistance, G2Modes.SprintGoal) +
                        " / " + G2Modes.SprintGoal + " М";
                }
                else if (hudMode == RunMode.Rush)
                {
                    crashBestText.text = "НАТИСК · РЕКОРД " + G2Modes.RushBest + " ОЧК.";
                    crashBestText.color = new Color(1f, 0.64f, 0.3f, 0.95f);
                }
                else
                {
                    crashBestText.text = "РЕКОРД " + best + " ОЧК.";
                }
                crashWalletText.text = "◆ " + G2Wallet.Coins + " В КОПИЛКЕ";
                crashPlaceText.text = string.Empty;
                highlightPlace = 0;
                CancelNickEdit();
            }
            crashPanel.SetActive(show);
        }

        /// <summary>
        /// Экран финиша спринта: время заезда, личный рекорд и счёт.
        /// Кнопки стола рекордов и ника скрыты — спринт в общий зачёт не идёт.
        /// </summary>
        public void ShowFinish(float time, float best, bool record, int score, int coins)
        {
            SetCrashMode(true);

            crashTitle.text = "ФИНИШ";
            crashTitle.color = G2.Gold;
            SetTitleShadow(new Color(0.5f, 0.3f, 0f, 0.85f));

            crashScoreText.text = score + " ОЧК.";

            crashBestText.color = record ? G2.Gold : G2.Cyan;
            crashBestText.text = record
                ? "НОВЫЙ РЕКОРД · " + G2Modes.FormatTime(time)
                : "ВРЕМЯ " + G2Modes.FormatTime(time) + " · ЛУЧШЕЕ " + G2Modes.FormatTime(best);

            crashWalletText.text = coins > 0
                ? "◆ +" + coins + " · В КОПИЛКЕ " + G2Wallet.Coins
                : "◆ " + G2Wallet.Coins + " В КОПИЛКЕ";

            crashPlaceText.text = "ДИСТАНЦИЯ " + G2Modes.SprintGoal + " М";
            crashPlaceText.color = SubText;
            highlightPlace = 0;

            nickButton.rect.gameObject.SetActive(false);
            nickHint.gameObject.SetActive(false);
            crashRecordsButton.rect.gameObject.SetActive(false);
            crashResumeButton.rect.gameObject.SetActive(false);

            crashPrompt.text = "НАЖМИТЕ, ЧТОБЫ ЕЩЁ РАЗ";
            crashPrompt.gameObject.SetActive(true);

            CancelNickEdit();
            crashPanel.SetActive(true);
        }

        void SetCrashMode(bool crash)
        {
            crashRecordsButton.rect.gameObject.SetActive(crash);
            crashResumeButton.rect.gameObject.SetActive(!crash);
            nickButton.rect.gameObject.SetActive(crash);
            nickHint.gameObject.SetActive(crash);
            crashPrompt.gameObject.SetActive(crash);
            crashPlaceText.gameObject.SetActive(crash);
        }

        void SetTitleShadow(Color color)
        {
            var shadow = crashTitle.GetComponent<Shadow>();
            if (shadow != null) shadow.effectColor = color;
        }

        public void ResetHud()
        {
            scoreText.text = "0 ОЧК.";
            coinText.text = "◆ 0";
            speedText.text = "0 КМ/Ч";
            speedPop.color = new Color(1f, 1f, 1f, 0f);
            SetStatus(string.Empty);
            SetMission(string.Empty, false);
            HideGhostPace();
            HideDistrict();
            HideFork();
        }

        public void SetLives(int lives)
        {
            if (lifeIcons == null) return;

            for (int i = 0; i < lifeIcons.Length; i++)
            {
                lifeIcons[i].alpha = i < lives ? 1f : 0.18f;
            }
        }

        public void ShowLives(bool show)
        {
            if (livesRoot != null) livesRoot.SetActive(show);
        }

        /// <summary>Показывает или прячет верхний HUD (счёт, рекорд, монеты, скорость).</summary>
        public void ShowHud(bool show)
        {
            if (scoreText != null) scoreText.gameObject.SetActive(show);
            if (bestText != null) bestText.gameObject.SetActive(show);
            if (coinText != null) coinText.gameObject.SetActive(show);
            if (speedText != null) speedText.gameObject.SetActive(show);
            if (speedPop != null) speedPop.gameObject.SetActive(show);
            if (ghostText != null)
                ghostText.gameObject.SetActive(show && !string.IsNullOrEmpty(ghostText.text));
            if (!show) HideFork();
            if (!show) HideStartCount();
        }

        /// <summary>Короткая подпись у спидометра: +5% или -5%.</summary>
        public void PulseSpeed(bool faster)
        {
            if (speedPop == null) return;

            speedPop.text = faster ? "+5%" : "-5%";
            Color c = faster ? G2.ManholeFast : G2.ManholeSlow;
            speedPop.color = c;

            if (speedPopRoutine != null) StopCoroutine(speedPopRoutine);
            speedPopRoutine = StartCoroutine(SpeedPopRoutine(c));
        }

        IEnumerator SpeedPopRoutine(Color color)
        {
            const float duration = 0.9f;
            float t = 0f;

            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                speedPop.color = new Color(color.r, color.g, color.b, 1f - k);
                yield return null;
            }

            speedPop.color = new Color(color.r, color.g, color.b, 0f);
        }

        public void Flash()
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
        }

        IEnumerator FlashRoutine()
        {
            float duration = 0.4f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(0.55f, 0f, t / duration);
                flash.color = new Color(1f, 0.12f, 0.2f, a);
                yield return null;
            }
            flash.color = new Color(1f, 0.12f, 0.2f, 0f);
        }

        IEnumerator Blink(Text text)
        {
            while (true)
            {
                Color c = text.color;
                float a = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.4f));
                text.color = new Color(c.r, c.g, c.b, a);
                yield return null;
            }
        }

        // ---------- Хелперы ----------

        /// <summary>Кнопка: тёмная плашка, тонкая неоновая рамка и подпись.</summary>
        UiButton MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size,
            System.Action action, int fontSize = 40)
        {
            RectTransform rt = MakeRect(parent, name);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.07f, 0.13f, 0.95f);
            bg.raycastTarget = false;

            Color border = new Color(0.17f, 0.75f, 1f, 0.55f);
            MakeImage(rt, "EdgeTop", border, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -2f), new Vector2(size.x, 3f));
            MakeImage(rt, "EdgeBottom", border, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 2f), new Vector2(size.x, 3f));
            MakeImage(rt, "EdgeLeft", border, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(2f, 0f), new Vector2(3f, size.y));
            MakeImage(rt, "EdgeRight", border, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-2f, 0f), new Vector2(3f, size.y));

            var text = MakeText(rt, "Label", label, fontSize, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            AddShadow(text, new Color(0f, 0.35f, 0.5f, 0.6f), new Vector2(0f, -3f));

            var button = new UiButton { rect = rt, action = action, label = text };
            buttons.Add(button);
            return button;
        }

        void AddHitArea(RectTransform rect, System.Action action)
        {
            AddHitArea(rect, action, false, false);
        }

        /// <summary>
        /// Прозрачная область, которая перехватывает нажатие. Нужна панелям,
        /// чтобы тап по пустому месту не попадал в кнопки под ними.
        /// </summary>
        void AddHitArea(RectTransform rect, System.Action action, bool swallow)
        {
            AddHitArea(rect, action, swallow, false);
        }

        void AddHitArea(RectTransform rect, System.Action action, bool swallow, bool silent)
        {
            buttons.Add(new UiButton { rect = rect, action = action, swallow = swallow, silent = silent });
        }

        /// <summary>Панель перехватывает нажатия по пустым местам, чтобы они не доходили до меню.</summary>
        void BlockPanel(GameObject panel)
        {
            if (panel == null) return;
            var rect = panel.GetComponent<RectTransform>();
            if (rect != null) AddHitArea(rect, null, true);
        }

        Text MakeText(Transform parent, string name, string content, int size, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 sizeDelta,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            RectTransform rt = MakeRect(parent, name);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.text = content;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        Image MakeImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = MakeRect(parent, name);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        Image MakePanel(Transform parent, string name, Color color)
        {
            RectTransform rt = MakeRect(parent, name);
            Stretch(rt);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform MakeRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void AddShadow(Graphic target, Color color, Vector2 distance)
        {
            var shadow = target.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
            shadow.useGraphicAlpha = true;
        }
    }

    /// <summary>
    /// Подгоняет UI под «безопасную зону» экрана (вырезы, скругления, статус-бар).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter2D : MonoBehaviour
    {
        RectTransform rt;
        Rect lastSafeArea;
        Vector2Int lastResolution;

        void Awake()
        {
            rt = GetComponent<RectTransform>();
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != lastSafeArea ||
                Screen.width != lastResolution.x ||
                Screen.height != lastResolution.y)
            {
                Apply();
            }
        }

        void Apply()
        {
            if (rt == null) rt = GetComponent<RectTransform>();

            Rect safe = Screen.safeArea;
            lastSafeArea = safe;
            lastResolution = new Vector2Int(Screen.width, Screen.height);

            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;

            min.x /= Mathf.Max(1, Screen.width);
            min.y /= Mathf.Max(1, Screen.height);
            max.x /= Mathf.Max(1, Screen.width);
            max.y /= Mathf.Max(1, Screen.height);

            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Лёгкое нажатие кнопки руля: сжатие и плавный возврат.</summary>
    public class PadButtonPulse : MonoBehaviour
    {
        RectTransform rect;
        Coroutine routine;

        public void Bind(RectTransform target)
        {
            rect = target;
        }

        public void Pulse()
        {
            if (rect == null) return;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Play());
        }

        IEnumerator Play()
        {
            const float duration = 0.14f;
            float t = 0f;

            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                rect.localScale = Vector3.one * Mathf.Lerp(0.90f, 1f, k);
                yield return null;
            }

            rect.localScale = Vector3.one;
            routine = null;
        }
    }
}
