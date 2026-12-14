using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Сердце двумерной игры: состояния, скорость, спавн, столкновения, счёт.
    /// Сцена может быть почти пустой — мир и UI создаются здесь.
    /// </summary>
    public class Game2Manager : MonoBehaviour
    {
        public static Game2Manager Instance { get; private set; }

        const string BestKey = "FiveLineRace.Best";
        const int CoinValue = 25;

        /// <summary>Сколько длится прыжок с трамплина.</summary>
        public const float RampJumpTime = 0.75f;

        public Game2State State { get; private set; } = Game2State.Menu;
        public float Speed { get; private set; }
        public float Distance { get; private set; }
        public int Coins { get; private set; }
        public int Best { get; private set; }
        public int Lives { get; private set; }
        public int Score
        {
            get { return Mathf.FloorToInt(Distance) + Coins * CoinValue + riskBonus; }
        }

        /// <summary>Идёт отрезок «золотой лихорадки»: монеты лежат гуще и дают вдвое больше.</summary>
        public bool GoldRushActive
        {
            get { return goldRushUntil > 0f && Distance < goldRushUntil; }
        }

        /// <summary>Машина в прыжке с трамплина.</summary>
        public bool RampJumping
        {
            get { return rampJumpLeft > 0f; }
        }

        /// <summary>Высота прыжка с трамплина от 0 до 1 — для масштаба машины.</summary>
        public float RampJumpAmount
        {
            get
            {
                if (rampJumpLeft <= 0f) return 0f;
                float k = 1f - rampJumpLeft / RampJumpTime;
                return Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
            }
        }

        /// <summary>Идёт обратный отсчёт или окно «ГАЗ!» — машина ещё стоит.</summary>
        public bool Starting
        {
            get { return startCountdown > 0f || startGoWindow > 0f; }
        }

        public float ScrollSpeed
        {
            get { return State == Game2State.Menu ? G2.MenuSpeed : Speed; }
        }

        PlayerCar2D car;
        GameObject carVisual;
        CameraShake2D shake;
        UIManager2D ui;
        Transform worldRoot;
        CityZone2D city;
        int district = -1;

        GhostRecorder ghostRecorder;
        GhostTrack ghostTrack;
        GameObject ghostVisual;
        float ghostTime;

        readonly List<Mover2D> obstacles = new List<Mover2D>();
        readonly List<GameObject> coins = new List<GameObject>();
        readonly List<Manhole2D> manholes = new List<Manhole2D>();
        readonly List<Pickup2D> pickups = new List<Pickup2D>();
        readonly List<Mover2D> ramps = new List<Mover2D>();

        float spawnTimer;
        float crashTime;
        float inputUnlockTime;
        float camX;

        // Скорость = разгон * множитель от люков; множитель плавно возвращается к 1.
        float baseSpeed;
        float speedMul = 1f;

        float invulnerableUntil;
        float nextLifeAt;
        float nextUpgradeAt;
        float nextPickupAt;
        float nextForkAt;
        float nextGoldRushAt;
        float goldRushUntil;
        float nextRampAt;
        float rampJumpLeft;

        // Стартовая последовательность: 3-2-1-ГАЗ и рывок за точный тап.
        const float StartCountTime = 1.8f;
        const float StartGoWindow = 0.5f;
        const float StartLaunchTime = 0.7f;
        const float StartBoostTime = 2f;
        const float StartBoostMul = 1.2f;
        float startCountdown;
        float startGoWindow;
        float startBoostLeft;
        float launchLeft;
        int startCountPhase;
        bool startBoostTaken;
        int carId;
        int crashPlace;
        int crashRecordId;
        bool pressConsumed;

        // Тап по бокам для «междурядья» засчитываем только после нового
        // нажатия уже в заезде: иначе отпускание кнопки «НАЧАТЬ» включало
        // спецприём мотоцикла сразу на старте.
        bool splitTapArmed;

        // Сид заезда: обычный заезд случайный, ежедневный — общий для всех.
        System.Random runRng = new System.Random();
        bool dailyRun;
        bool dailySubmitted;
        bool repeatAllowed = true;

        // Режим и время заезда: спринт финиширует на 1000 м, «натиск» плотнее.
        RunMode mode = RunMode.Classic;
        float runTime;

        // --- Развилки с выбором награды ---
        PickupKind forkLeft;
        PickupKind forkRight;
        bool forkWarned;

        // --- Комбо за риск ---
        int comboCount;
        float comboExpireAt;
        int riskBonus;
        float lastLaneRiskAt;

        // --- Слипстрим ---
        float slipTime;
        bool slipActive;
        float slipMul = 1f;
        SlipFx2D slipFx;

        // --- Усиления по ходу заезда (тикают только в заезде) ---
        UpgradeKind[] upgradeOffer;
        float upgradeDeadline;
        float magnetLeft;
        float fastCooldownLeft;
        float invulnerableBuffLeft;
        float doubleScoreLeft;
        float boostLeft;
        float boostMul = 1f;
        float coinBonusCarry;

        // --- Способность текущей машины ---
        AbilityKind abilityKind;
        AbilityFx2D abilityFx;
        UpgradeFx2D upgradeFx;
        bool abilityOn;
        float abilityLeft;
        float abilityTotal;
        float cooldownLeft;
        float cooldownTotal;
        int airLaneChanges;

        // --- Миссии заезда ---
        Mission[] missions;
        float missionToastLeft;
        string missionToastText;
        int abilityUses;
        int pickupUses;
        int riskEvents;

        /// <summary>
        /// Страховка: если в открытой сцене нет Game2Manager, игра всё равно запустится.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;

            var go = new GameObject("Game");
            go.AddComponent<Game2Manager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;

            // На старте приложение может «поймать» синтетическое нажатие окна —
            // первые доли секунды ввод игнорируем, чтобы заезд не начался сам.
            inputUnlockTime = Time.unscaledTime + 0.6f;

            Best = PlayerPrefs.GetInt(BestKey, 0);

            // После повышения порогов выбранная машина могла снова стать
            // закрытой — тогда возвращаемся к первой, чтобы не ездить на ней.
            if (!G2Cars.IsUnlocked(G2Cars.Selected, Best)) G2Cars.Select(0, Best);

            SetupCamera();
            G2Audio.Init(gameObject);
            G2Visuals.WarmupManholes();

            WorldScroller2D scroller;
            var world = G2World.Build(out scroller);
            worldRoot = world.transform;
            city = world.GetComponent<CityZone2D>();
            if (city != null) city.SetDistrict(0, true);

            var carRoot = new GameObject("Player");
            carId = G2Cars.Selected;
            var visual = G2Visuals.CreatePlayer(carRoot.transform, G2Cars.All[carId]);
            car = carRoot.AddComponent<PlayerCar2D>();
            car.Init(visual.transform);

            abilityKind = G2Ability.Of(G2Cars.All[carId].Kind);
            cooldownTotal = G2Ability.Cooldown(abilityKind);
            abilityFx = carRoot.AddComponent<AbilityFx2D>();
            abilityFx.Bind(visual.transform, G2Cars.All[carId]);

            upgradeFx = carRoot.AddComponent<UpgradeFx2D>();
            upgradeFx.Bind(visual.transform, G2Cars.All[carId]);

            slipFx = carRoot.AddComponent<SlipFx2D>();
            slipFx.Build(carRoot.transform);

            // В меню машину не показываем: на экране только трасса и заголовок.
            carVisual = visual;
            carVisual.SetActive(false);

            ui = UIManager2D.Create();
            ui.SetAbilityKind(abilityKind);
            ui.SetHud(0, Best, 0, 0f);
            ui.SetLives(G2.StartLives);
            ui.ShowLives(false);
            ui.ShowMenu(true);
        }

        void SetupCamera()
        {
            var cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }

            cam.orthographic = true;

            // Держим в кадре не только дорогу, но и полосу города за тротуаром.
            // На 20:9 камера отъезжает, но не бесконечно — машины не должны
            // становиться слишком мелкими.
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 0.5625f;
            float byWidth = G2.CameraMinHalfWidth / Mathf.Max(0.34f, aspect);
            cam.orthographicSize = Mathf.Clamp(Mathf.Max(G2.OrthoSize, byWidth),
                G2.OrthoSize, G2.CameraMaxOrtho);

            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = G2.Night;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;

            shake = cam.GetComponent<CameraShake2D>();
            if (shake == null) shake = cam.gameObject.AddComponent<CameraShake2D>();

            camX = CameraTarget(0f);
            shake.BasePosition = new Vector3(camX, 0f, -10f);
            cam.transform.position = shake.BasePosition;
        }

        void Update()
        {
            Input2D.EnsureTick();

            // Музыка звучит в меню, в заезде и на выборе усиления.
            G2Audio.SetMusic(State == Game2State.Menu || State == Game2State.Playing ||
                State == Game2State.Choosing);

            // Кнопки меню проверяем вручную: EventSystem в проекте не нужен,
            // весь ввод уже идёт через Input2D.
            bool pointerOnButton = ui != null && ui.HandlePointer();

            // Нажатие, попавшее в кнопку, не должно запускать заезд,
            // даже если кнопка закрыла экран и палец ещё не отпущен.
            if (pointerOnButton) pressConsumed = true;
            if (Input2D.Released) pressConsumed = false;

            if (State == Game2State.Menu)
            {
                Speed = 0f;
                G2Audio.SetEngine(0f, false);

                if (!pointerOnButton && !pressConsumed && !ui.OverlayOpen &&
                    Input2D.Confirm && Time.unscaledTime > inputUnlockTime)
                {
                    StartRun();
                }
            }
            else if (State == Game2State.Playing)
            {
                float dt = Time.deltaTime;
                float udt = Time.unscaledDeltaTime;

                // Старт: короткий отсчёт и окно «ГАЗ!» для точного тапа.
                if (Starting)
                {
                    TickStartSequence(dt, pointerOnButton);
                    Speed = 0f;
                    G2Audio.SetEngine(0f, true);
                    return;
                }

                TickAbility(udt);
                TickBuffs(udt);

                if (comboCount > 0 && Time.time > comboExpireAt) ResetCombo();

                // Жесты способностей: «вверх» для квадро и тап по бокам для мотоцикла.
                if (Input2D.AbilityPressed) ActivateAbility();
                if (abilityKind == AbilityKind.Jump && Input2D.SwipeY > 0) ActivateAbility();

                // «Междурядье» включается коротким тапом по левой или правой части
                // экрана. Ждём отпускания и проверяем, что это не свайп: иначе
                // каждое перестроение сначала включало бы, а потом отменяло режим.
                if (Input2D.Pressed && !pointerOnButton) splitTapArmed = true;

                if (Input2D.Released)
                {
                    bool sideTap = abilityKind == AbilityKind.Split && splitTapArmed &&
                        !pointerOnButton && Input2D.SwipeX == 0 && Input2D.SwipeY == 0 &&
                        IsSideTap(Input2D.Position);

                    splitTapArmed = false;
                    if (sideTap) ActivateAbility();
                }

                baseSpeed = Mathf.MoveTowards(baseSpeed, G2.MaxSpeed, G2.Acceleration * dt);
                speedMul = Mathf.MoveTowards(speedMul, 1f, G2.SpeedMulReturn * dt);
                boostMul = Mathf.MoveTowards(boostMul, boostLeft > 0f ? G2Pickup.BoostMul : 1f, dt * 2.4f);
                if (launchLeft > 0f) launchLeft = Mathf.Max(0f, launchLeft - dt);

                runTime += dt;

                TickSlipstream(dt);

                // Нитро спорткара: +35% к скорости на время действия.
                float nitro = abilityOn && abilityKind == AbilityKind.Nitro ? G2Ability.NitroBoost : 1f;
                float launch = launchLeft > 0f
                    ? Mathf.Clamp01(1f - launchLeft / StartLaunchTime)
                    : 1f;
                float startPush = startBoostLeft > 0f ? StartBoostMul : 1f;
                Speed = baseSpeed * speedMul * nitro * slipMul * boostMul * launch * startPush;
                Distance += Speed * dt;

                if (mode == RunMode.Sprint && Distance >= G2Modes.SprintGoal)
                {
                    FinishSprint();
                    return;
                }

                int zone = G2City.ZoneIndex(Distance);
                if (zone != district)
                {
                    district = zone;
                    if (city != null) city.SetDistrict(zone, false);
                    ui.ShowDistrict(G2City.Zones[zone].Name, G2City.Zones[zone].Accent);
                }

                TickGhost(dt);

                G2Audio.SetEngine(Mathf.InverseLerp(G2.StartSpeed, G2.MaxSpeed, Speed), true);

                // Жизнь возвращается по мере прокачки «Ремонта», но не больше пяти.
                if (Distance >= nextLifeAt)
                {
                    nextLifeAt += G2Perks.LifeRegenMeters * G2Modes.LifeScale(mode);
                    if (Lives < G2.MaxLives)
                    {
                        Lives++;
                        ui.SetLives(Lives);
                        G2Audio.Play(Sfx.Life);
                    }
                }

                // Золотая лихорадка: отрезок трассы, где монеты лежат во всех
                // свободных полосах и считаются вдвойне.
                if (Distance >= nextGoldRushAt)
                {
                    goldRushUntil = Distance + 180f;
                    nextGoldRushAt = goldRushUntil + Rand(950f, 1350f);
                    ui.ShowBanner("ЗОЛОТАЯ ЛИХОРАДКА · ×2 МОНЕТЫ", new Color(1f, 0.78f, 0.2f));
                    G2Audio.Play(Sfx.Coin);
                }

                if (Distance >= nextUpgradeAt)
                {
                    // Каждые 600 м — пауза на выбор одной из трёх карточек.
                    nextUpgradeAt += G2Upgrade.DistanceStep;
                    OpenUpgrade();
                }
                else
                {
                    // Сначала предупреждаем о развилке, потом выпускаем её на дорогу.
                    if (!forkWarned && Distance >= nextForkAt - 55f)
                    {
                        forkWarned = true;
                        ChooseForkRewards();
                        ui.ShowFork(G2Pickup.Name(forkLeft), G2Pickup.Name(forkRight));
                    }

                    if (forkWarned && Distance >= nextForkAt && ForkSpaceClear())
                    {
                        nextForkAt += 950f;
                        forkWarned = false;
                        SpawnFork(forkLeft, forkRight);
                    }

                    spawnTimer -= dt;
                    if (spawnTimer <= 0f)
                    {
                        SpawnRow();
                        spawnTimer = (12f + Speed * 0.55f) / Mathf.Max(1f, Speed) *
                            G2Modes.SpawnScale(mode);
                    }

                    CheckHits();
                }

                ui.SetHud(Score, Best, Coins, Speed, dailyRun, mode, Mathf.FloorToInt(Distance));
                ui.SetStatus(StatusLine());
                PushAbilityHud();
                TickMissions();
            }
            else if (State == Game2State.Choosing)
            {
                G2Audio.SetEngine(0f, false);
                float left = upgradeDeadline - Time.unscaledTime;
                ui.SetUpgradeTimer(left);

                if (left <= 0f)
                {
                    PickUpgrade(upgradeOffer != null && upgradeOffer.Length > 0
                        ? runRng.Next(0, upgradeOffer.Length)
                        : 0);
                }
            }
            else if (State == Game2State.Paused)
            {
                // Время остановлено (Time.timeScale = 0), но интерфейс
                // продолжает работать на unscaled-времени.
                G2Audio.SetEngine(0f, false);
            }
            else
            {
                Speed = Mathf.MoveTowards(Speed, 0f, 28f * Time.deltaTime);
                ui.SetHud(Score, Best, Coins, Speed, dailyRun, mode, Mathf.FloorToInt(Distance));
                G2Audio.SetEngine(0f, false);

                if (repeatAllowed && !pointerOnButton && !pressConsumed && !ui.OverlayOpen &&
                    !ui.NickEditing && Input2D.Confirm && Time.unscaledTime - crashTime > 0.8f)
                {
                    StartRun();
                }
            }

            if (Input2D.EscPressed)
            {
                if (ui != null && ui.CancelNickEdit()) { }
                else if (ui.OverlayOpen) ui.BackFromOverlay();
                else if (State == Game2State.Choosing) PickUpgrade(0);
                else if (State == Game2State.Paused) ResumeRun();
                else if (State == Game2State.Playing || State == Game2State.Crashed) ExitRun();
                else QuitGame();
            }

            FollowCurve();
        }

        // Камера смотрит чуть вперёд по трассе: в резком повороте машина
        // уходит к внутренней стороне, а дорога не «улетает» из кадра.
        const float CameraLookAhead = 4f;

        static float CameraTarget(float distance)
        {
            return G2Path.Center(distance + CameraLookAhead);
        }

        /// <summary>Камера плавно едет за поворотом трассы.</summary>
        void FollowCurve()
        {
            if (shake == null) return;

            float target = CameraTarget(Distance);
            float k = 1f - Mathf.Exp(-12f * Mathf.Max(0.0001f, Time.unscaledDeltaTime));
            camX = Mathf.Lerp(camX, target, k);

            shake.BasePosition = new Vector3(camX, 0f, -10f);
        }

        /// <summary>
        /// Запоминает лучший результат. Вызывается и при аварии, и при
        /// добровольном завершении заезда, иначе рекорд не растёт и машины
        /// не открываются, если игрок сам нажал «ЗАВЕРШИТЬ».
        /// </summary>
        void CommitBest()
        {
            // Общий рекорд и открытие машин — только в классике.
            if (mode != RunMode.Classic) return;
            if (Score <= Best) return;

            Best = Score;
            G2Ghost.Save(ghostRecorder, Best);
            PlayerPrefs.SetInt(BestKey, Best);
            PlayerPrefs.Save();
        }

        /// <summary>Создаёт полупрозрачную копию машины лучшего заезда.</summary>
        void PrepareGhostVisual()
        {
            if (ghostVisual != null) Destroy(ghostVisual);
            ghostVisual = null;

            if (ghostTrack == null || worldRoot == null) return;

            int id = Mathf.Clamp(ghostTrack.CarId, 0, G2Cars.All.Length - 1);
            ghostVisual = G2Visuals.CreateGhost(worldRoot, G2Cars.All[id]);
            ghostVisual.SetActive(false);
        }

        /// <summary>
        /// Пишем текущую траекторию и ведём призрака по времени лучшего заезда.
        /// Призрак живёт в мировых координатах: разница дистанций — это
        /// разница по высоте, поэтому обгон виден прямо на дороге.
        /// </summary>
        void TickGhost(float dt)
        {
            if (ghostRecorder != null)
            {
                float laneX = car.transform.position.x - G2Path.Center(Distance);
                ghostRecorder.Sample(dt, Distance, laneX);
            }

            if (ghostTrack == null || ghostVisual == null) return;

            ghostTime += dt;

            float ghostDistance;
            float ghostLane;
            ghostTrack.Evaluate(ghostTime, out ghostDistance, out ghostLane);

            float gap = ghostDistance - Distance;

            // Небольшой постоянный отступ вперёд: при равном темпе призрак
            // едет чуть перед машиной, а не растворяется внутри неё.
            const float lead = 2.6f;
            float y = G2.PlayerY + lead + gap;
            float x = G2Path.XAtY(ghostLane, y, Distance);

            ghostVisual.transform.position = new Vector3(x, y, 0.2f);

            bool visible = y > G2.DespawnY + 0.5f && y < G2.SpawnY + 0.5f;
            if (ghostVisual.activeSelf != visible) ghostVisual.SetActive(visible);

            ui.SetGhostPace(gap);
        }

        void Crash()
        {
            if (State != Game2State.Playing) return;

            // Способность сбрасывается: эффект выключается, кулдаун не тикает.
            ResetAbilityState();
            ResetRunBonuses();
            G2Wallet.Flush();

            // В ежедневном заезде попытка одна: фиксируем её и запрещаем повтор.
            SubmitDailyIfNeeded();
            repeatAllowed = !dailyRun;

            State = Game2State.Crashed;
            crashTime = Time.unscaledTime;

            CommitBest();

            if (mode == RunMode.Rush) G2Modes.SubmitRush(Score);

            crashPlace = mode == RunMode.Classic
                ? G2Records.Submit(G2Nick.Value, Score, Mathf.FloorToInt(Distance), Coins, out crashRecordId)
                : 0;

            car.Crash();
            if (shake != null) shake.Shake(0.45f, 0.35f);
            G2Audio.Play(Sfx.Crash);
            G2Audio.SetEngine(0f, false);
            ui.Flash();
            ui.ShowLives(false);
            ui.ShowHud(false);
            ui.ShowControlPad(false);
            ui.ShowPauseButton(false);
            ui.ShowAbility(false);
            ui.SetStatus(string.Empty);
            if (ghostVisual != null) ghostVisual.SetActive(false);

            StartCoroutine(SlowMotion());
            StartCoroutine(ShowCrashLater());
        }

        IEnumerator SlowMotion()
        {
            Time.timeScale = 0.35f;
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.unscaledDeltaTime;
                Time.timeScale = Mathf.Lerp(0.35f, 1f, t / 0.55f);
                yield return null;
            }
            Time.timeScale = 1f;
        }

        IEnumerator ShowCrashLater()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            if (State == Game2State.Crashed)
            {
                ui.ShowCrash(true, Score, Best, crashPlace, repeatAllowed, dailyRun, Coins);
            }
        }

        /// <summary>
        /// Финиш спринта: дистанция пройдена, время фиксируется в личный рекорд.
        /// Общий рекорд, таблица и открытие машин не меняются — это отдельный режим.
        /// </summary>
        void FinishSprint()
        {
            if (State != Game2State.Playing) return;

            ResetAbilityState();
            ResetRunBonuses();
            G2Wallet.Flush();

            bool record = G2Modes.SubmitSprint(runTime);

            State = Game2State.Finished;
            crashTime = Time.unscaledTime;

            G2Audio.Play(Sfx.Life);
            G2Audio.SetEngine(0f, false);
            ui.SetStatus(string.Empty);
            ui.ShowLives(false);
            ui.ShowHud(false);
            ui.ShowControlPad(false);
            ui.ShowPauseButton(false);
            ui.ShowAbility(false);
            if (ghostVisual != null) ghostVisual.SetActive(false);

            ui.ShowFinish(runTime, G2Modes.SprintBestSeconds, record, Score, Coins);
        }

        public void StartRun()
        {
            StartRun(false);
        }

        /// <summary>Старт ежедневного заезда: одна попытка с общим сидом трассы.</summary>
        public void StartDailyRun()
        {
            if (G2Daily.PlayedToday) return;
            StartRun(true);
        }

        void StartRun(bool daily)
        {
            StopAllCoroutines();
            Time.timeScale = 1f;

            ClearSpawned();
            Input2D.ResetTilt();
            ResetAbilityState();
            ResetRunBonuses();

            dailyRun = daily;
            dailySubmitted = false;
            repeatAllowed = true;
            mode = daily ? RunMode.Classic : G2Modes.Selected;
            runTime = 0f;
            runRng = new System.Random(daily ? G2Daily.Seed : Environment.TickCount);
            missions = G2Mission.Create(runRng);

            if (carVisual != null) carVisual.SetActive(true);

            car.ResetToCenter();
            Distance = 0f;
            district = 0;
            if (city != null) city.SetDistrict(0, true);

            ghostTime = 0f;
            ghostTrack = mode == RunMode.Classic ? G2Ghost.Load(Best) : null;
            ghostRecorder = new GhostRecorder(carId);
            PrepareGhostVisual();
            camX = CameraTarget(0f);
            if (shake != null) shake.BasePosition = new Vector3(camX, 0f, -10f);
            Coins = 0;
            Lives = G2.StartLives;
            nextLifeAt = G2Perks.LifeRegenMeters * G2Modes.LifeScale(mode);
            nextUpgradeAt = G2Upgrade.DistanceStep;
            nextPickupAt = 70f;
            nextForkAt = 480f;
            forkWarned = false;
            nextGoldRushAt = 700f;
            goldRushUntil = 0f;
            nextRampAt = 320f;
            rampJumpLeft = 0f;
            startCountdown = StartCountTime;
            startGoWindow = 0f;
            startBoostLeft = 0f;
            launchLeft = 0f;
            startBoostTaken = false;
            invulnerableUntil = 0f;
            invulnerableBuffLeft = G2Perks.StartShield;
            coinBonusCarry = 0f;
            baseSpeed = G2.StartSpeed * G2Modes.StartSpeedMul(mode);
            speedMul = 1f;
            Speed = baseSpeed;
            spawnTimer = 1.1f;

            ui.ShowMenu(false);
            ui.CloseOverlays();
            ui.ShowUpgrade(false, null);
            ui.ShowCrash(false, 0, Best);
            ui.ResetHud();
            ui.SetLives(Lives);
            ui.ShowHud(true);
            ui.ShowLives(true);
            ui.ShowControlPad(true);
            ui.ShowPauseButton(true);
            ui.ShowAbility(true);
            ui.ShowDailyMode(daily);
            ui.SetStatus(string.Empty);
            ui.SetHud(0, Best, 0, 0f, daily, mode, 0);
            ui.ShowDistrict(G2City.Zones[0].Name, G2City.Zones[0].Accent);
            startCountPhase = 3;
            ui.ShowStartCount("3", G2.Cyan);
            PushAbilityHud();

            G2Audio.Play(Sfx.Start);
            G2Audio.SetEngine(0f, true);

            State = Game2State.Playing;
        }

        /// <summary>
        /// Стартовая последовательность: «3-2-1-ГАЗ». В окне «ГАЗ!» точный
        /// тап даёт рывок +20% на две секунды и 120 очков риска.
        /// </summary>
        void TickStartSequence(float dt, bool pointerOnButton)
        {
            if (startCountdown > 0f)
            {
                startCountdown -= dt;

                int phase = startCountdown > 1.2f ? 3 : startCountdown > 0.6f ? 2 : 1;
                if (startCountdown > 0f && phase != startCountPhase)
                {
                    startCountPhase = phase;
                    ui.ShowStartCount(phase.ToString(), G2.Cyan);
                    G2Audio.Play(Sfx.Click);
                }

                if (startCountdown <= 0f)
                {
                    startCountdown = 0f;
                    startGoWindow = StartGoWindow;
                    ui.ShowStartCount("ГАЗ!", G2.Gold);
                    G2Audio.Play(Sfx.Start);
                }
                return;
            }

            startGoWindow -= dt;

            if (!startBoostTaken && !pointerOnButton && Input2D.Confirm)
            {
                startBoostTaken = true;
                startBoostLeft = StartBoostTime;
                riskBonus += 120;
                startGoWindow = 0f;
                ui.ShowBanner("РЫВОК +120", G2.Cyan);
            }

            if (startGoWindow <= 0f)
            {
                startGoWindow = 0f;
                ui.HideStartCount();
                launchLeft = StartLaunchTime;
            }
        }

        /// <summary>
        /// Пауза во время заезда: время останавливается, показывается тот же
        /// экран, что и после аварии, но с заголовком «ПАУЗА».
        /// </summary>
        public void PauseRun()
        {
            if (State != Game2State.Playing) return;

            State = Game2State.Paused;
            Time.timeScale = 0f;

            G2Audio.SetEngine(0f, false);
            ui.ShowControlPad(false);
            ui.ShowPauseButton(false);
            ui.ShowHud(false);
            ui.ShowLives(false);
            ui.ShowAbility(false);
            ui.SetStatus(string.Empty);
            if (ghostVisual != null) ghostVisual.SetActive(false);
            ui.ShowPause(true, Score, Best, dailyRun);
        }

        /// <summary>Продолжает заезд с паузы.</summary>
        public void ResumeRun()
        {
            if (State != Game2State.Paused) return;

            State = Game2State.Playing;
            Time.timeScale = abilityOn && abilityKind == AbilityKind.SlowMo
                ? G2Ability.SlowScale
                : 1f;

            ui.ShowPause(false, 0, Best);
            ui.ShowHud(true);
            ui.ShowLives(true);
            ui.ShowControlPad(true);
            ui.ShowPauseButton(true);
            ui.ShowAbility(true);
            ui.SetStatus(StatusLine());
            if (startCountdown > 0f)
            {
                ui.ShowStartCount(
                    Mathf.Max(1, Mathf.CeilToInt(startCountdown / 0.6f)).ToString(), G2.Cyan);
            }
            else if (startGoWindow > 0f)
            {
                ui.ShowStartCount("ГАЗ!", G2.Gold);
            }
            PushAbilityHud();
            inputUnlockTime = Time.unscaledTime + 0.25f;
        }

        /// <summary>
        /// Выход из заезда в меню по системному «назад» (свайп назад на Android, Esc на Windows).
        /// Работает и во время заезда, и на экране аварии.
        /// </summary>
        public void ExitRun()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;

            // Если игрок вышел из ежедневного заезда до аварии,
            // попытка всё равно считается использованной.
            // Если игрок сам завершил заезд, результат тоже должен попасть
            // в рекорд: иначе открытие машин «терялось».
            SubmitDailyIfNeeded();
            CommitBest();
            if (mode == RunMode.Rush) G2Modes.SubmitRush(Score);
            G2Wallet.Flush();

            ClearSpawned();
            Input2D.ResetTilt();
            ResetAbilityState();
            ResetRunBonuses();

            if (carVisual != null) carVisual.SetActive(false);
            if (ghostVisual != null) ghostVisual.SetActive(false);
            car.ResetToCenter();

            dailyRun = false;
            dailySubmitted = false;
            repeatAllowed = true;

            Distance = 0f;
            district = 0;
            if (city != null) city.SetDistrict(0, true);
            Speed = 0f;
            baseSpeed = 0f;
            speedMul = 1f;
            Coins = 0;
            camX = CameraTarget(0f);
            if (shake != null) shake.BasePosition = new Vector3(camX, 0f, -10f);

            G2Audio.SetEngine(0f, false);

            ui.ShowCrash(false, 0, Best);
            ui.ShowUpgrade(false, null);
            ui.CloseOverlays();
            ui.ResetHud();
            ui.ShowHud(true);
            ui.SetLives(G2.StartLives);
            ui.ShowLives(false);
            ui.ShowControlPad(false);
            ui.ShowPauseButton(false);
            ui.ShowAbility(false);
            ui.ShowDailyMode(false);
            ui.SetStatus(string.Empty);
            ui.SetHud(0, Best, 0, 0f);
            ui.ShowMenu(true);

            State = Game2State.Menu;
            inputUnlockTime = Time.unscaledTime + 0.4f;
        }

        /// <summary>Записывает имя, введённое на экране аварии, в последний заезд.</summary>
        public void RenameCrashRecord(string nickname)
        {
            G2Records.Rename(crashRecordId, nickname);
        }

        /// <summary>Закрывает игру: кнопка «ВЫХОД» и системный «назад» в главном меню.</summary>
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Пересобирает машину игрока под выбранную в гараже.</summary>
        public void ApplySelectedCar()
        {
            RebuildCar(false);
        }

        /// <summary>Пересобирает кузов после смены краски или дисков.</summary>
        public void RefreshAppearance()
        {
            RebuildCar(true);
        }

        void RebuildCar(bool force)
        {
            int id = G2Cars.Selected;
            if (id == carId && carVisual != null && !force) return;

            carId = id;

            if (carVisual != null) Destroy(carVisual);

            GameObject visual = G2Visuals.CreatePlayer(car.transform, G2Cars.All[id]);
            carVisual = visual;
            car.Init(visual.transform);

            abilityKind = G2Ability.Of(G2Cars.All[id].Kind);
            if (abilityFx != null) abilityFx.Bind(visual.transform, G2Cars.All[id]);
            if (upgradeFx != null) upgradeFx.Bind(visual.transform, G2Cars.All[id]);
            ResetAbilityState();
            if (ui != null)
            {
                ui.SetAbilityKind(abilityKind);
                PushAbilityHud();
            }

            carVisual.SetActive(State == Game2State.Playing || State == Game2State.Choosing);
        }

        void SubmitDailyIfNeeded()
        {
            if (!dailyRun || dailySubmitted) return;

            G2Daily.Submit(Score, Mathf.FloorToInt(Distance), Coins);
            dailySubmitted = true;
        }

        /// <summary>Сбрасывает комбо, слипстрим и временные усиления перед новым заездом.</summary>
        void ResetRunBonuses()
        {
            comboCount = 0;
            riskBonus = 0;
            comboExpireAt = 0f;
            lastLaneRiskAt = 0f;

            slipTime = 0f;
            slipActive = false;
            slipMul = 1f;

            magnetLeft = 0f;
            fastCooldownLeft = 0f;
            invulnerableBuffLeft = 0f;
            doubleScoreLeft = 0f;
            boostLeft = 0f;
            boostMul = 1f;
            rampJumpLeft = 0f;
            startBoostLeft = 0f;
            upgradeOffer = null;

            missionToastLeft = 0f;
            missionToastText = string.Empty;
            abilityUses = 0;
            pickupUses = 0;
            riskEvents = 0;

            if (slipFx != null) slipFx.SetActive(false);
            if (upgradeFx != null) upgradeFx.Clear();
            if (ui != null) ui.SetStatus(string.Empty);
        }

        void TickBuffs(float dt)
        {
            if (magnetLeft > 0f) magnetLeft = Mathf.Max(0f, magnetLeft - dt);
            if (fastCooldownLeft > 0f) fastCooldownLeft = Mathf.Max(0f, fastCooldownLeft - dt);
            if (rampJumpLeft > 0f) rampJumpLeft = Mathf.Max(0f, rampJumpLeft - dt);
            if (startBoostLeft > 0f) startBoostLeft = Mathf.Max(0f, startBoostLeft - dt);
            if (invulnerableBuffLeft > 0f) invulnerableBuffLeft = Mathf.Max(0f, invulnerableBuffLeft - dt);
            if (doubleScoreLeft > 0f) doubleScoreLeft = Mathf.Max(0f, doubleScoreLeft - dt);
            if (boostLeft > 0f) boostLeft = Mathf.Max(0f, boostLeft - dt);
        }

        public float ComboMultiplier
        {
            get
            {
                if (comboCount >= 8) return 3f;
                if (comboCount >= 5) return 2f;
                if (comboCount >= 2) return 1.2f;
                return 1f;
            }
        }

        public bool SlipstreamActive { get { return slipActive; } }

        static string ComboLabel(float multiplier)
        {
            if (multiplier >= 2.9f) return "×3";
            if (multiplier >= 1.9f) return "×2";
            if (multiplier >= 1.1f) return "×1.2";
            return string.Empty;
        }

        void ResetCombo()
        {
            comboCount = 0;
            if (ui != null) ui.SetStatus(StatusLine());
        }

        /// <summary>Смена полосы на высокой скорости — тоже риск и очко комбо.</summary>
        public void NotifyLaneChange()
        {
            if (State != Game2State.Playing) return;
            if (Speed < G2.StartSpeed * 1.6f) return;
            if (Time.unscaledTime - lastLaneRiskAt < 0.8f) return;

            lastLaneRiskAt = Time.unscaledTime;
            AddRisk(30);
        }

        void AddRisk(int points)
        {
            if (State != Game2State.Playing) return;

            // Множитель берём до увеличения счётчика: первое рискованное
            // действие ещё без бонуса, дальше растут уровни ×1.2, ×2 и ×3.
            float multiplier = ComboMultiplier;
            if (doubleScoreLeft > 0f) multiplier *= 2f;

            comboCount++;
            comboExpireAt = Time.time + 2.6f;
            riskBonus += Mathf.RoundToInt(points * multiplier);
            riskEvents++;

            if (ui != null) ui.SetStatus(StatusLine());
        }

        /// <summary>Держаться за грузовиком 0,8 с — и машина получает +15% скорости.</summary>
        void TickSlipstream(float dt)
        {
            bool draft = false;
            Vector3 p = car.transform.position;
            float travelled = Distance;
            float carLocalX = p.x - G2Path.OffsetAtY(p.y, travelled);

            for (int i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];
                if (obstacle == null || obstacle.kind != ObstacleKind.Truck) continue;

                Vector3 q = obstacle.transform.position;
                float qLocalX = q.x - G2Path.OffsetAtY(q.y, travelled);
                float dy = q.y - p.y;

                if (Mathf.Abs(qLocalX - carLocalX) < 0.8f && dy > 2.6f && dy < 10.5f)
                {
                    draft = true;
                    break;
                }
            }

            slipTime = draft
                ? Mathf.Min(2.2f, slipTime + dt)
                : Mathf.Max(0f, slipTime - dt * 1.3f);

            bool next = slipTime >= 0.8f;
            if (next && !slipActive) G2Audio.Play(Sfx.Boost);
            slipActive = next;

            slipMul = Mathf.MoveTowards(slipMul, slipActive ? 1.15f : 1f, dt * 0.9f);
            if (slipFx != null) slipFx.SetActive(slipActive);
        }

        /// <summary>Строка под счётом: комбо, слипстрим и активные усиления.</summary>
        string StatusLine()
        {
            string line = string.Empty;

            if (comboCount > 0)
            {
                string multiplier = ComboLabel(ComboMultiplier);
                line = "КОМБО " + comboCount + (multiplier.Length > 0 ? " " + multiplier : string.Empty);
            }

            if (slipActive) line = JoinStatus(line, "СЛИПСТРИМ +15%");
            if (magnetLeft > 0f) line = JoinStatus(line, "МАГНИТ " + Mathf.CeilToInt(magnetLeft));
            if (fastCooldownLeft > 0f) line = JoinStatus(line, "СПЕЦ ×3 " + Mathf.CeilToInt(fastCooldownLeft));
            if (invulnerableBuffLeft > 0f) line = JoinStatus(line, "ЩИТ " + Mathf.CeilToInt(invulnerableBuffLeft));
            if (doubleScoreLeft > 0f) line = JoinStatus(line, "×2 ОЧКИ " + Mathf.CeilToInt(doubleScoreLeft));
            if (boostLeft > 0f) line = JoinStatus(line, "БУСТ " + Mathf.CeilToInt(boostLeft));
            if (startBoostLeft > 0f) line = JoinStatus(line, "РЫВОК " + Mathf.CeilToInt(startBoostLeft));
            if (RampJumping) line = JoinStatus(line, "ПРЫЖОК");
            if (GoldRushActive) line = JoinStatus(line, "×2 МОНЕТЫ " + Mathf.CeilToInt(goldRushUntil - Distance) + " М");

            return line;
        }

        static string JoinStatus(string line, string part)
        {
            return line.Length == 0 ? part : line + " · " + part;
        }

        // ---------- Миссии заезда ----------

        int MissionProgress(MissionKind kind)
        {
            switch (kind)
            {
                case MissionKind.Coins: return Coins;
                case MissionKind.Distance: return Mathf.FloorToInt(Distance);
                case MissionKind.Ability: return abilityUses;
                case MissionKind.Risk: return riskEvents;
                default: return pickupUses;
            }
        }

        /// <summary>
        /// Проверяет миссии, начисляет награды и выводит в HUD одну
        /// ближайшую незакрытую цель. Выполненные цели не повторяются.
        /// </summary>
        void TickMissions()
        {
            if (missions == null || ui == null) return;

            for (int i = 0; i < missions.Length; i++)
            {
                var mission = missions[i];
                if (mission.done) continue;
                if (MissionProgress(mission.kind) < mission.target) continue;

                mission.done = true;
                G2Wallet.Add(mission.reward);
                G2Audio.Play(Sfx.Coin);
                missionToastLeft = 2.6f;
                missionToastText = "МИССИЯ ВЫПОЛНЕНА +" + mission.reward;
            }

            if (missionToastLeft > 0f)
            {
                missionToastLeft = Mathf.Max(0f, missionToastLeft - Time.deltaTime);
                ui.SetMission(missionToastText, true);
                return;
            }

            for (int i = 0; i < missions.Length; i++)
            {
                var mission = missions[i];
                if (mission.done) continue;
                ui.SetMission("МИССИЯ: " + G2Mission.Text(mission, MissionProgress(mission.kind)), false);
                return;
            }

            ui.SetMission("ВСЕ МИССИИ ВЫПОЛНЕНЫ", true);
        }

        void OpenUpgrade()
        {
            if (State != Game2State.Playing) return;

            State = Game2State.Choosing;
            Time.timeScale = 0f;
            upgradeOffer = G2Upgrade.Offer(runRng);
            upgradeDeadline = Time.unscaledTime + G2Upgrade.ChoiceTime;

            G2Audio.SetEngine(0f, false);
            G2Audio.Play(Sfx.Life);
            ui.ShowControlPad(false);
            ui.ShowPauseButton(false);
            ui.ShowAbility(false);
            ui.SetStatus(string.Empty);
            ui.ShowUpgrade(true, upgradeOffer);
            ui.SetUpgradeTimer(G2Upgrade.ChoiceTime);
        }

        /// <summary>Выбор карточки усиления. Вызывается кнопкой UI или по таймеру.</summary>
        public void PickUpgrade(int index)
        {
            if (State != Game2State.Choosing) return;

            if (upgradeOffer != null && upgradeOffer.Length > 0)
            {
                index = Mathf.Clamp(index, 0, upgradeOffer.Length - 1);
                ApplyUpgrade(upgradeOffer[index]);
            }

            upgradeOffer = null;
            ui.ShowUpgrade(false, null);
            ui.ShowControlPad(true);
            ui.ShowPauseButton(true);
            ui.ShowAbility(true);
            ui.SetStatus(StatusLine());

            State = Game2State.Playing;
            Time.timeScale = abilityOn && abilityKind == AbilityKind.SlowMo
                ? G2Ability.SlowScale
                : 1f;
            G2Audio.SetEngine(Mathf.InverseLerp(G2.StartSpeed, G2.MaxSpeed, Speed), true);
            PushAbilityHud();
            inputUnlockTime = Time.unscaledTime + 0.35f;
        }

        void ApplyUpgrade(UpgradeKind kind)
        {
            G2Audio.Play(Sfx.Shield);

            switch (kind)
            {
                case UpgradeKind.Magnet:
                    magnetLeft = G2Upgrade.Duration(kind);
                    break;

                case UpgradeKind.ExtraLife:
                    if (Lives < G2.MaxLives)
                    {
                        Lives++;
                        ui.SetLives(Lives);
                    }
                    else
                    {
                        // На максимуме жизней бонус превращается в очки.
                        riskBonus += 250;
                    }
                    break;

                case UpgradeKind.FastCooldown:
                    fastCooldownLeft = G2Upgrade.Duration(kind);
                    break;

                case UpgradeKind.Invulnerable:
                    invulnerableBuffLeft = G2Upgrade.Duration(kind);
                    break;

                case UpgradeKind.DoubleScore:
                    doubleScoreLeft = G2Upgrade.Duration(kind);
                    break;
            }

            if (upgradeFx != null) upgradeFx.Play(kind);
        }

        // ---------- Случайность заезда ----------

        float Rand()
        {
            return (float)runRng.NextDouble();
        }

        float Rand(float min, float max)
        {
            return min + (float)runRng.NextDouble() * (max - min);
        }

        int RandInt(int min, int maxExclusive)
        {
            return runRng.Next(min, maxExclusive);
        }

        void ClearSpawned()
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                if (obstacles[i] != null) Destroy(obstacles[i].gameObject);
            }
            obstacles.Clear();

            for (int i = 0; i < coins.Count; i++)
            {
                if (coins[i] != null) Destroy(coins[i]);
            }
            coins.Clear();

            for (int i = 0; i < manholes.Count; i++)
            {
                if (manholes[i] != null) Destroy(manholes[i].gameObject);
            }
            manholes.Clear();

            for (int i = 0; i < pickups.Count; i++)
            {
                if (pickups[i] != null) Destroy(pickups[i].gameObject);
            }
            pickups.Clear();

            for (int i = 0; i < ramps.Count; i++)
            {
                if (ramps[i] != null) Destroy(ramps[i].gameObject);
            }
            ramps.Clear();
        }

        void SpawnRow()
        {
            float difficulty = Mathf.InverseLerp(5f, 60f, Distance);

            int blocked = 2;
            if (difficulty < 0.2f)
            {
                blocked = Rand() < 0.4f ? 1 : 2;
            }
            else if (difficulty > 0.5f)
            {
                blocked = Rand() < 0.35f ? 3 : 2;
            }

            // Перемешиваем полосы, чтобы занятые шли в случайном порядке.
            var lanes = new List<int>(G2.LaneCount);
            for (int i = 0; i < G2.LaneCount; i++) lanes.Add(i);

            for (int i = 0; i < lanes.Count; i++)
            {
                int j = RandInt(i, lanes.Count);
                int tmp = lanes[i];
                lanes[i] = lanes[j];
                lanes[j] = tmp;
            }

            var rowObstacles = new List<Mover2D>(blocked);
            for (int i = 0; i < blocked; i++)
            {
                var spawned = SpawnObstacle(lanes[i]);
                if (spawned != null) rowObstacles.Add(spawned);
            }

            // Иногда легковушка перестраивается в свободную полосу:
            // игрок должен читать не только ряд, но и мигающий поворотник.
            if (Distance > 60f && rowObstacles.Count > 0 && Rand() < 0.35f)
            {
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    var car = rowObstacles[RandInt(0, rowObstacles.Count)];
                    if (car == null || car.kind != ObstacleKind.Car) continue;

                    int target = -1;
                    for (int i = blocked; i < lanes.Count; i++)
                    {
                        if (Mathf.Abs(lanes[i] - car.lane) == 1)
                        {
                            target = lanes[i];
                            break;
                        }
                    }

                    if (target < 0) continue;
                    StartWeave(car, target);
                    break;
                }
            }

            // Монеты в свободных полосах. В золотую лихорадку они лежат
            // сразу во всех свободных полосах, а не в одной.
            int freeLane = lanes[blocked];
            int coinLane = -1;
            bool goldRush = GoldRushActive;

            if (goldRush)
            {
                for (int i = blocked; i < lanes.Count; i++) SpawnCoins(lanes[i]);
            }
            else if (Rand() < 0.55f)
            {
                coinLane = freeLane;
                SpawnCoins(coinLane);
            }

            // Люк — в другой свободной полосе, чтобы не накрывать монеты.
            int manholeLane = -1;
            if (!goldRush && Rand() < 0.5f)
            {
                for (int i = blocked; i < lanes.Count; i++)
                {
                    if (lanes[i] == coinLane) continue;
                    manholeLane = lanes[i];
                    SpawnManhole(manholeLane, Rand() < 0.5f);
                    break;
                }
            }

            // Дорожный бонус: не чаще, чем раз в 300–480 м, и только
            // в полосе без препятствия, монет и люка. В лихорадку
            // все свободные полосы заняты монетами, поэтому бонус ждёт.
            int pickupLane = -1;
            if (!goldRush && Distance >= nextPickupAt)
            {
                for (int i = blocked; i < lanes.Count; i++)
                {
                    if (lanes[i] == coinLane || lanes[i] == manholeLane) continue;
                    SpawnPickup(lanes[i]);
                    pickupLane = lanes[i];
                    nextPickupAt = Distance + Rand(300f, 480f);
                    break;
                }
            }

            // Трамплин: не чаще, чем раз в 420–600 м, в свободной полосе.
            if (!goldRush && Distance >= nextRampAt)
            {
                for (int i = blocked; i < lanes.Count; i++)
                {
                    if (lanes[i] == coinLane || lanes[i] == manholeLane || lanes[i] == pickupLane) continue;
                    SpawnRamp(lanes[i]);
                    nextRampAt = Distance + Rand(420f, 600f);
                    break;
                }
            }
        }

        Mover2D SpawnObstacle(int lane)
        {
            var go = new GameObject("Obstacle");
            go.transform.SetParent(worldRoot, false);

            float laneBase = G2.LaneX(lane);
            float spawnY = G2.SpawnY + Rand(-1.5f, 1.5f);
            go.transform.position = new Vector3(G2Path.XAtY(laneBase, spawnY, Distance), spawnY, 0f);

            var mover = go.AddComponent<Mover2D>();
            mover.baseX = laneBase;
            float roll = Rand();

            if (roll < 0.22f)
            {
                G2Visuals.CreateBarrier(go.transform);
                mover.relativeSpeed = 1f;
                mover.kind = ObstacleKind.Barrier;
                mover.halfX = 0.74f;
                mover.halfY = 0.36f;
            }
            else if (roll < 0.4f)
            {
                Color color = G2.TrafficColors[RandInt(0, G2.TrafficColors.Length)];

                // Кузов грузовика тоже варьируется: белый, стальной или синий.
                float cargoRoll = Rand();
                Color cargo = G2.Cargo;
                if (cargoRoll > 0.66f) cargo = new Color(0.68f, 0.72f, 0.8f);
                else if (cargoRoll > 0.33f) cargo = new Color(0.34f, 0.46f, 0.68f);

                var truck = G2Visuals.CreateTruck(go.transform, color, cargo);
                truck.transform.localScale = Vector3.one * Rand(0.96f, 1.06f);
                mover.relativeSpeed = Rand(0.52f, 0.6f);
                mover.kind = ObstacleKind.Truck;
                mover.halfX = 0.68f;
                mover.halfY = 1.95f;
            }
            else
            {
                TrafficBody kind = (TrafficBody)RandInt(0, 5);
                Color color = G2.TrafficColors[RandInt(0, G2.TrafficColors.Length)];
                if (kind == TrafficBody.Taxi) color = new Color(1f, 0.78f, 0.2f);

                var car = G2Visuals.CreateTrafficCar(go.transform, color, kind);
                car.transform.localScale = Vector3.one * Rand(0.94f, 1.07f);

                mover.relativeSpeed = Rand(0.7f, 0.82f);
                mover.kind = ObstacleKind.Car;

                switch (kind)
                {
                    case TrafficBody.Van:
                        mover.halfX = 0.56f;
                        mover.halfY = 1.2f;
                        break;
                    case TrafficBody.Pickup:
                        mover.halfX = 0.5f;
                        mover.halfY = 1.16f;
                        break;
                    case TrafficBody.Hatchback:
                        mover.halfX = 0.5f;
                        mover.halfY = 1.02f;
                        break;
                    default:
                        mover.halfX = 0.5f;
                        mover.halfY = 1.15f;
                        break;
                }
            }

            mover.lane = lane;
            obstacles.Add(mover);
            return mover;
        }

        /// <summary>Плавное перестроение с мигающим поворотником.</summary>
        void StartWeave(Mover2D mover, int targetLane)
        {
            int dir = targetLane > mover.lane ? 1 : -1;

            mover.weaving = true;
            mover.weaveTarget = G2.LaneX(targetLane);
            mover.weaveDelay = Rand(0.5f, 1.2f);
            mover.weaveSpeed = G2.LaneWidth / Rand(1f, 1.5f);

            // Поворотник на стороне перестроения: два огня, спереди и сзади,
            // чтобы намерение машины читалось заранее.
            var signalRoot = new GameObject("TurnSignal");
            signalRoot.transform.SetParent(mover.transform, false);

            Color amber = new Color(1f, 0.6f, 0.1f);
            G2Quad.Create(signalRoot.transform, "SideStrip",
                dir * 0.49f, 0f, 0.07f, 1.45f, amber, -0.43f);
            G2Quad.Create(signalRoot.transform, "SignalFront",
                dir * 0.47f, 0.68f, 0.24f, 0.14f, amber, -0.42f);
            G2Quad.Create(signalRoot.transform, "SignalRear",
                dir * 0.47f, -0.62f, 0.24f, 0.14f, amber, -0.42f);

            var blink = signalRoot.AddComponent<Blink2D>();
            blink.period = 0.5f;
            blink.duty = 0.55f;

            mover.turnSignal = signalRoot;
        }

        void SpawnCoins(int lane)
        {
            float laneBase = G2.LaneX(lane);

            for (int i = 0; i < 4; i++)
            {
                float y = G2.SpawnY + 1.5f + i * 1.6f;

                var go = new GameObject("Coin");
                go.transform.SetParent(worldRoot, false);
                go.transform.position = new Vector3(G2Path.XAtY(laneBase, y, Distance), y, -0.5f);

                var visual = G2Visuals.CreateCoin(go.transform);
                var mover = go.AddComponent<Mover2D>();
                mover.baseX = laneBase;
                mover.relativeSpeed = 1f;
                mover.spin = true;
                mover.visual = visual.transform;
                mover.halfX = 0.3f;
                mover.halfY = 0.3f;

                coins.Add(go);
            }
        }

        void SpawnManhole(int lane, bool faster)
        {
            var go = new GameObject("Manhole");
            go.transform.SetParent(worldRoot, false);

            float laneBase = G2.LaneX(lane);
            float y = G2.SpawnY + Rand(-2.5f, 2.5f);
            go.transform.position = new Vector3(G2Path.XAtY(laneBase, y, Distance), y, 4f);

            G2Visuals.CreateManhole(go.transform, faster);

            // Люк лежит на асфальте и едет вместе с дорогой, как монета.
            var mover = go.AddComponent<Mover2D>();
            mover.baseX = laneBase;
            mover.relativeSpeed = 1f;

            var manhole = go.AddComponent<Manhole2D>();
            manhole.faster = faster;

            manholes.Add(manhole);
        }

        void SpawnPickup(int lane)
        {
            var go = new GameObject("Pickup");
            go.transform.SetParent(worldRoot, false);

            float laneBase = G2.LaneX(lane);
            float y = G2.SpawnY + 1f;
            go.transform.position = new Vector3(G2Path.XAtY(laneBase, y, Distance), y, -0.6f);

            PickupKind kind = G2Pickup.Roll(runRng);
            G2Visuals.CreatePickup(go.transform, kind);

            var mover = go.AddComponent<Mover2D>();
            mover.baseX = laneBase;
            mover.relativeSpeed = 1f;

            var pickup = go.AddComponent<Pickup2D>();
            pickup.kind = kind;

            pickups.Add(pickup);
        }

        /// <summary>
        /// Трамплин в свободной полосе: на нём машина подпрыгивает и
        /// перелетает легковушки и барьеры.
        /// </summary>
        void SpawnRamp(int lane)
        {
            var go = new GameObject("Ramp");
            go.transform.SetParent(worldRoot, false);

            float laneBase = G2.LaneX(lane);
            float y = G2.SpawnY + 1f;
            go.transform.position = new Vector3(G2Path.XAtY(laneBase, y, Distance), y, -0.7f);

            G2Visuals.CreateRamp(go.transform);

            var mover = go.AddComponent<Mover2D>();
            mover.baseX = laneBase;
            mover.relativeSpeed = 1f;

            ramps.Add(mover);
        }

        /// <summary>Прыжок с трамплина: короткая неуязвимость к трафику и очки.</summary>
        void LaunchRamp()
        {
            rampJumpLeft = RampJumpTime;
            riskBonus += 150;
            G2Audio.Play(Sfx.Jump);
            if (shake != null) shake.Shake(0.1f, 0.08f);
        }

        /// <summary>
        /// Развилка: центральная полоса перекрыта барьером, а слева и справа
        /// ждут разные награды. Игрок выбирает полосу и забирает свой бонус.
        /// </summary>
        void SpawnFork(PickupKind left, PickupKind right)
        {
            float y = G2.SpawnY;
            SpawnForkBarrier(y);
            SpawnForkPickup(1, y, left);
            SpawnForkPickup(3, y, right);
            SpawnForkMark(y + 2.4f, G2Pickup.Color(left), G2Pickup.Color(right));

            // Обновляем подпись: если развилку пришлось задержать,
            // предупреждение могло уже погаснуть.
            ui.ShowFork(G2Pickup.Name(left), G2Pickup.Name(right));

            // Даём развилке место: следующий обычный ряд появится не сразу.
            if (spawnTimer < 1.2f) spawnTimer = 1.2f;
        }

        /// <summary>Две разные награды для левой и правой полосы.</summary>
        void ChooseForkRewards()
        {
            forkLeft = G2Pickup.Roll(runRng);
            forkRight = G2Pickup.Roll(runRng);

            if (forkRight == forkLeft)
            {
                forkRight = forkLeft == PickupKind.Chest ? PickupKind.Boost : PickupKind.Chest;
            }
        }

        /// <summary>Не ставим развилку поверх только что выехавшего ряда.</summary>
        bool ForkSpaceClear()
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];
                if (obstacle != null && obstacle.transform.position.y > 8f) return false;
            }

            return true;
        }

        void SpawnForkBarrier(float y)
        {
            var go = new GameObject("ForkBarrier");
            go.transform.SetParent(worldRoot, false);

            float laneBase = G2.LaneX(2);
            go.transform.position = new Vector3(G2Path.XAtY(laneBase, y, Distance), y, 0f);
            G2Visuals.CreateBarrier(go.transform);

            var mover = go.AddComponent<Mover2D>();
            mover.baseX = laneBase;
            mover.relativeSpeed = 1f;
            mover.kind = ObstacleKind.Barrier;
            mover.halfX = 0.74f;
            mover.halfY = 0.36f;
            obstacles.Add(mover);
        }

        void SpawnForkPickup(int lane, float y, PickupKind kind)
        {
            var go = new GameObject("ForkPickup");
            go.transform.SetParent(worldRoot, false);

            float laneBase = G2.LaneX(lane);
            go.transform.position = new Vector3(G2Path.XAtY(laneBase, y, Distance), y, -0.6f);
            G2Visuals.CreatePickup(go.transform, kind);

            var mover = go.AddComponent<Mover2D>();
            mover.baseX = laneBase;
            mover.relativeSpeed = 1f;

            var pickup = go.AddComponent<Pickup2D>();
            pickup.kind = kind;
            pickups.Add(pickup);
        }

        void SpawnForkMark(float y, Color left, Color right)
        {
            var go = new GameObject("ForkMark");
            go.transform.SetParent(worldRoot, false);
            go.transform.position = new Vector3(G2Path.XAtY(0f, y, Distance), y, 0.35f);

            G2Visuals.CreateForkMark(go.transform, left, right);

            var mover = go.AddComponent<Mover2D>();
            mover.baseX = 0f;
            mover.relativeSpeed = 1f;
        }

        void CheckHits()
        {
            // «Междурядье»: мотоцикл не задевает вообще ничего и ничего не собирает.
            if (SplitActive) return;

            Vector3 p = car.transform.position;
            float travelled = Distance;
            CarSkin skin = G2Cars.All[carId];

            // X считаем вдоль дороги: на повороте соседняя полоса смещена по мировой X,
            // и проверка «в лоб» ловила машины из соседних полос.
            float carLocalX = p.x - G2Path.OffsetAtY(p.y, travelled);

            // Столкновения с трафиком: теряем жизнь, но заезд продолжается.
            // С конца списка — чтобы безопасно убирать снесённые препятствия.
            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                var obstacle = obstacles[i];
                if (obstacle == null)
                {
                    obstacles.RemoveAt(i);
                    continue;
                }

                Vector3 q = obstacle.transform.position;
                float qLocalX = q.x - G2Path.OffsetAtY(q.y, travelled);

                if (Mathf.Abs(q.y - p.y) < skin.HalfY + obstacle.halfY &&
                    Mathf.Abs(qLocalX - carLocalX) < skin.HalfX + obstacle.halfX)
                {
                    if (RamActive)
                    {
                        if (obstacle.kind == ObstacleKind.Truck)
                        {
                            // Грузовик и фура непреодолимы: жизнь и конец тарана.
                            EndAbility(true);
                            HitObstacle(obstacle);
                        }
                        else
                        {
                            RamThrough(obstacle);
                        }
                        break;
                    }

                    if (ShieldActive)
                    {
                        AbsorbHit(obstacle);
                        break;
                    }

                    // Прыжок перепрыгивает барьеры и легковушки, но не грузовики.
                    if ((Airborne || RampJumping) && obstacle.kind != ObstacleKind.Truck) continue;

                    HitObstacle(obstacle);
                    break;
                }

                // Опасный обгон: препятствие прошло рядом, но не задело.
                if (!obstacle.riskScored)
                {
                    float dy = q.y - p.y;
                    float gap = Mathf.Abs(qLocalX - carLocalX) - (skin.HalfX + obstacle.halfX);

                    if (Mathf.Abs(dy) < 2.4f && gap > -0.05f && gap < 0.8f)
                    {
                        obstacle.riskScored = true;
                        AddRisk(obstacle.kind == ObstacleKind.Car ? 45 : 30);
                    }
                }
            }

            if (State != Game2State.Playing) return;

            // Люки: красный прибавляет скорость, зелёный отнимает.
            // В прыжке машина над дорогой и крышки не срабатывают.
            if (!Airborne && !RampJumping)
            {
                for (int i = manholes.Count - 1; i >= 0; i--)
                {
                    var manhole = manholes[i];
                    if (manhole == null)
                    {
                        manholes.RemoveAt(i);
                        continue;
                    }

                    Vector3 q = manhole.transform.position;
                    float qLocalX = q.x - G2Path.OffsetAtY(q.y, travelled);

                    if (Mathf.Abs(q.y - p.y) < 1.05f && Mathf.Abs(qLocalX - carLocalX) < 0.95f)
                    {
                        ApplySpeedChange(manhole.faster);
                        Destroy(manhole.gameObject);
                        manholes.RemoveAt(i);
                    }
                }
            }

            // Трамплины: наезд запускает короткий прыжок.
            for (int i = ramps.Count - 1; i >= 0; i--)
            {
                var ramp = ramps[i];
                if (ramp == null)
                {
                    ramps.RemoveAt(i);
                    continue;
                }

                Vector3 q = ramp.transform.position;
                float qLocalX = q.x - G2Path.OffsetAtY(q.y, travelled);

                if (Mathf.Abs(q.y - p.y) < 1.5f && Mathf.Abs(qLocalX - carLocalX) < 0.95f)
                {
                    Destroy(ramp.gameObject);
                    ramps.RemoveAt(i);
                    LaunchRamp();
                }
            }

            // Сбор монет.
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                var coin = coins[i];
                if (coin == null)
                {
                    coins.RemoveAt(i);
                    continue;
                }

                Vector3 q = coin.transform.position;
                float qLocalX = q.x - G2Path.OffsetAtY(q.y, travelled);

                // Магнит собирает монеты из соседних полос.
                float reachX = magnetLeft > 0f ? 2.4f : 0.78f;
                float reachY = magnetLeft > 0f ? 3.6f : 1.25f;

                if (Mathf.Abs(q.y - p.y) < reachY && Mathf.Abs(qLocalX - carLocalX) < reachX)
                {
                    CollectCoin();
                    if (doubleScoreLeft > 0f) riskBonus += CoinValue;
                    G2Audio.Play(Sfx.Coin);
                    Destroy(coin);
                    coins.RemoveAt(i);
                }
            }

            // Подбор бонусов на дороге.
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var pickup = pickups[i];
                if (pickup == null)
                {
                    pickups.RemoveAt(i);
                    continue;
                }

                Vector3 q = pickup.transform.position;
                float qLocalX = q.x - G2Path.OffsetAtY(q.y, travelled);

                if (Mathf.Abs(q.y - p.y) < 1.1f && Mathf.Abs(qLocalX - carLocalX) < 0.86f)
                {
                    ApplyPickup(pickup.kind);
                    Destroy(pickup.gameObject);
                    pickups.RemoveAt(i);
                }
            }
        }

        /// <summary>Эффект подобранного бонуса. Ремонт на полных жизнях даёт очки.</summary>
        void ApplyPickup(PickupKind kind)
        {
            pickupUses++;

            switch (kind)
            {
                case PickupKind.Repair:
                    if (Lives < G2.MaxLives)
                    {
                        Lives++;
                        ui.SetLives(Lives);
                    }
                    else
                    {
                        riskBonus += 250;
                    }
                    G2Audio.Play(Sfx.Life);
                    break;

                case PickupKind.Boost:
                    boostLeft = Mathf.Max(boostLeft, G2Pickup.BoostTime);
                    G2Audio.Play(Sfx.Boost);
                    ui.PulseSpeed(true);
                    break;

                case PickupKind.Shield:
                    invulnerableBuffLeft = Mathf.Max(invulnerableBuffLeft, G2Pickup.ShieldTime);
                    G2Audio.Play(Sfx.Shield);
                    break;

                case PickupKind.Chest:
                    int chest = G2Perks.ChestCoins;
                    Coins += chest;
                    G2Wallet.Add(chest);
                    if (doubleScoreLeft > 0f) riskBonus += chest * CoinValue;
                    G2Audio.Play(Sfx.Coin);
                    break;
            }

            ui.SetStatus(StatusLine());
        }

        /// <summary>
        /// Монета с дороги. Прокачка «Монеты» копит дробную долю,
        /// поэтому каждый четвёртый (при +30%) подобранный бонус даёт лишнюю монету.
        /// </summary>
        void CollectCoin()
        {
            // В золотую лихорадку каждая монета считается за две.
            int amount = GoldRushActive ? 2 : 1;

            Coins += amount;
            G2Wallet.Add(amount);

            coinBonusCarry += G2Perks.CoinBonus;
            while (coinBonusCarry >= 1f)
            {
                coinBonusCarry -= 1f;
                Coins++;
                G2Wallet.Add(1);
            }
        }

        void RemoveObstacle(Mover2D obstacle)
        {
            obstacles.Remove(obstacle);
            if (obstacle != null) Destroy(obstacle.gameObject);
        }

        /// <summary>Таран сносит легковушку или барьер без потери жизни.</summary>
        void RamThrough(Mover2D obstacle)
        {
            RemoveObstacle(obstacle);
            if (shake != null) shake.Shake(0.14f, 0.1f);
            G2Audio.Play(Sfx.Hit);
        }

        /// <summary>Броня грузовика поглощает один удар: жизнь не отнимается.</summary>
        void AbsorbHit(Mover2D obstacle)
        {
            RemoveObstacle(obstacle);
            invulnerableUntil = Time.time + 0.4f;
            if (shake != null) shake.Shake(0.2f, 0.16f);
            G2Audio.Play(Sfx.Hit);
            EndAbility(true);
            StartCoroutine(BlinkCar(0.4f));
        }

        /// <summary>Удар о препятствие: минус жизнь, короткая неуязвимость и мигание.</summary>
        void HitObstacle(Mover2D obstacle)
        {
            if (State != Game2State.Playing) return;
            if (Time.time < invulnerableUntil) return;
            if (invulnerableBuffLeft > 0f) return;

            // Убираем препятствие, чтобы не таранить его повторно.
            RemoveObstacle(obstacle);

            Lives--;
            ui.SetLives(Lives);
            ui.Flash();
            if (shake != null) shake.Shake(0.28f, 0.24f);

            if (Lives <= 0)
            {
                Crash();
                return;
            }

            G2Audio.Play(Sfx.Hit);
            invulnerableUntil = Time.time + G2.InvulnerableTime;
            StartCoroutine(BlinkCar(G2.InvulnerableTime));
        }

        IEnumerator BlinkCar(float duration)
        {
            float t = 0f;

            while (t < duration)
            {
                if (carVisual != null) carVisual.SetActive(!carVisual.activeSelf);
                t += 0.09f;
                yield return new WaitForSecondsRealtime(0.09f);
            }

            if (carVisual != null) carVisual.SetActive(true);
        }

        void ApplySpeedChange(bool faster)
        {
            float factor = faster ? 1f + G2.ManholeSpeedStep : 1f - G2.ManholeSpeedStep;

            speedMul = Mathf.Clamp(speedMul * factor, G2.SpeedMulMin, G2.SpeedMulMax);

            float nitro = abilityOn && abilityKind == AbilityKind.Nitro ? G2Ability.NitroBoost : 1f;
            Speed = baseSpeed * speedMul * nitro * slipMul * boostMul;

            G2Audio.Play(faster ? Sfx.Boost : Sfx.Slow);
            ui.PulseSpeed(faster);
        }

        // ---------- Способности ----------

        public AbilityKind Ability { get { return abilityKind; } }

        public bool SplitActive
        {
            get { return abilityOn && abilityKind == AbilityKind.Split; }
        }

        public bool RamActive
        {
            get { return abilityOn && abilityKind == AbilityKind.Ram; }
        }

        public bool ShieldActive
        {
            get { return abilityOn && abilityKind == AbilityKind.Shield; }
        }

        public bool Airborne
        {
            get { return abilityOn && abilityKind == AbilityKind.Jump; }
        }

        public bool CanAirLaneChange
        {
            get { return Airborne && airLaneChanges < 1; }
        }

        public bool AbilityReady
        {
            get { return abilityKind != AbilityKind.None && !abilityOn && cooldownLeft <= 0.0001f; }
        }

        /// <summary>Высота «прыжка» от 0 до 1 — для масштаба машины.</summary>
        public float JumpAmount
        {
            get
            {
                if (!Airborne) return 0f;
                float k = abilityTotal > 0.0001f ? 1f - abilityLeft / abilityTotal : 0f;
                return Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
            }
        }

        /// <summary>Включает спецприём кнопкой «СПЕЦ», свайпом вверх или тапом по бокам.</summary>
        public void ActivateAbility()
        {
            if (State != Game2State.Playing) return;
            if (Starting) return;
            if (abilityKind == AbilityKind.None) return;
            if (abilityOn || cooldownLeft > 0.0001f) return;

            abilityOn = true;
            abilityTotal = G2Ability.Duration(abilityKind);
            abilityLeft = abilityTotal;
            airLaneChanges = 0;
            abilityUses++;
            Debug.Log("[FiveLineRace] Спецприём: " + abilityKind + " на " + Distance.ToString("0") + " м");

            switch (abilityKind)
            {
                case AbilityKind.Siren:
                    // Мигалка расчищает полосу только в момент включения.
                    ClearCorridor();
                    break;

                case AbilityKind.SlowMo:
                    Time.timeScale = G2Ability.SlowScale;
                    break;
            }

            if (abilityFx != null) abilityFx.Set(abilityKind, true);

            switch (abilityKind)
            {
                case AbilityKind.Siren: G2Audio.Play(Sfx.Siren); break;
                case AbilityKind.Nitro: G2Audio.Play(Sfx.Nitro); break;
                case AbilityKind.Jump: G2Audio.Play(Sfx.Jump); break;
                case AbilityKind.Split: G2Audio.Play(Sfx.Split); break;
                case AbilityKind.SlowMo: G2Audio.Play(Sfx.TimeWarp); break;
                case AbilityKind.Shield: G2Audio.Play(Sfx.Shield); break;
                case AbilityKind.Ram: G2Audio.Play(Sfx.Ram); break;
                default: G2Audio.Play(Sfx.Boost); break;
            }

            PushAbilityHud();
        }

        /// <summary>Свайп в сторону отменяет «междурядье» и запускает кулдаун.</summary>
        public void CancelSplit()
        {
            if (SplitActive) EndAbility(true);
        }

        public void UseAirLaneChange()
        {
            if (Airborne) airLaneChanges++;
        }

        void TickAbility(float dt)
        {
            if (abilityOn)
            {
                abilityLeft -= dt;
                if (abilityLeft > 0f) return;

                abilityLeft = 0f;
                abilityOn = false;
                airLaneChanges = 0;
                if (abilityFx != null) abilityFx.Set(abilityKind, false);
                if (abilityKind == AbilityKind.SlowMo && State == Game2State.Playing)
                {
                    Time.timeScale = 1f;
                }

                cooldownTotal = G2Ability.Cooldown(abilityKind);
                cooldownLeft = cooldownTotal;
            }
            else if (cooldownLeft > 0f)
            {
                // Карточка «БЫСТРЫЙ СПЕЦ» ускоряет перезарядку втрое.
                float speed = fastCooldownLeft > 0f ? 3f : 1f;
                cooldownLeft = Mathf.Max(0f, cooldownLeft - dt * speed);
            }
        }

        void EndAbility(bool startCooldown)
        {
            bool wasActive = abilityOn;

            abilityOn = false;
            abilityLeft = 0f;
            airLaneChanges = 0;
            if (abilityFx != null) abilityFx.Set(abilityKind, false);

            if (wasActive && abilityKind == AbilityKind.SlowMo && State == Game2State.Playing)
            {
                Time.timeScale = 1f;
            }

            if (startCooldown && wasActive)
            {
                cooldownTotal = G2Ability.Cooldown(abilityKind);
                cooldownLeft = cooldownTotal;
            }

            PushAbilityHud();
        }

        /// <summary>Сброс без кулдауна: старт заезда, выход в меню и авария.</summary>
        void ResetAbilityState()
        {
            abilityOn = false;
            abilityLeft = 0f;
            abilityTotal = 0f;
            airLaneChanges = 0;
            splitTapArmed = false;
            cooldownLeft = 0f;
            cooldownTotal = G2Ability.Cooldown(abilityKind);

            if (abilityFx != null) abilityFx.Set(abilityKind, false);
            if (State == Game2State.Playing) Time.timeScale = 1f;

            PushAbilityHud();
        }

        void PushAbilityHud()
        {
            if (ui == null) return;
            ui.SetAbility(abilityKind, abilityOn, abilityLeft, abilityTotal,
                cooldownLeft, cooldownTotal);
        }

        static bool IsSideTap(Vector2 point)
        {
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);

            if (point.y > h * 0.6f) return false;
            return point.x < w * 0.34f || point.x > w * 0.66f;
        }

        /// <summary>
        /// Мигалка раздвигает только легковые машины из полосы игрока.
        /// Грузовики, фуры и барьеры остаются на месте — их нужно объезжать.
        /// </summary>
        void ClearCorridor()
        {
            Vector3 p = car.transform.position;
            float travelled = Distance;
            float laneX = p.x - G2Path.OffsetAtY(p.y, travelled);

            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                var obstacle = obstacles[i];
                if (obstacle == null)
                {
                    obstacles.RemoveAt(i);
                    continue;
                }

                Vector3 q = obstacle.transform.position;
                if (q.y < p.y - 1f) continue;

                float qLocalX = q.x - G2Path.OffsetAtY(q.y, travelled);
                if (Mathf.Abs(qLocalX - laneX) > 1.15f) continue;

                // Барьер не сдвигается: мигалка освобождает полосу только
                // от легковушек. Грузовики и фуры тоже остаются на месте.
                if (obstacle.kind != ObstacleKind.Car) continue;

                int from = Mathf.RoundToInt(
                    obstacle.baseX / G2.LaneWidth + (G2.LaneCount - 1) * 0.5f);
                int target = FindFreeLane(from, q.y, obstacle);

                if (target < 0)
                {
                    RemoveObstacle(obstacle);
                    continue;
                }

                obstacle.baseX = G2.LaneX(target);
                obstacle.transform.position = new Vector3(
                    G2Path.XAtY(obstacle.baseX, q.y, travelled), q.y, q.z);
            }
        }

        int FindFreeLane(int from, float y, Mover2D ignore)
        {
            for (int step = 1; step < G2.LaneCount; step++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int lane = from + step * side;
                    if (lane < 0 || lane >= G2.LaneCount) continue;
                    if (LaneFree(lane, y, ignore)) return lane;
                }
            }

            return -1;
        }

        bool LaneFree(int lane, float y, Mover2D ignore)
        {
            float laneX = G2.LaneX(lane);

            for (int i = 0; i < obstacles.Count; i++)
            {
                Mover2D other = obstacles[i];
                if (other == null || other == ignore) continue;
                if (Mathf.Abs(other.baseX - laneX) > 0.2f) continue;
                if (Mathf.Abs(other.transform.position.y - y) < 3.2f) return false;
            }

            return true;
        }
    }
}
