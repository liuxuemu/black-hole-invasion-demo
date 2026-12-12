using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Demo2.BlackHole
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class BlackHoleUIController : MonoBehaviour
    {
        private sealed class FloatingXpItem
        {
            public Label Element;
            public float StartTime;
            public float Duration;
            public Vector2 StartPosition;
            public float Drift;
            public bool Active;
        }

        private UIDocument document;
        [SerializeField] private Font uiFont;
        private FontAsset cjkFontAsset;
        private BlackHoleGameManager game;
        private VisualElement root;
        private VisualElement titleScreen;
        private VisualElement hudScreen;
        private VisualElement settingsScreen;
        private VisualElement pauseScreen;
        private VisualElement gameOverScreen;
        private VisualElement fadeLayer;
        private VisualElement floatingXpLayer;
        private VisualElement joystickRoot;
        private VisualElement joystickPad;
        private VisualElement joystickNub;
        private VisualElement xpFill;
        private VisualElement xpLag;
        private VisualElement clearProgressFill;
        private VisualElement levelBanner;
        private VisualElement comboElement;
        private VisualElement toastElement;
        private Label levelLabel;
        private Label radiusLabel;
        private Label xpLabel;
        private Label timerLabel;
        private Label rankLabel;
        private Label rankSubLabel;
        private Label scoreLabel;
        private Label massLabel;
        private Label bestLabel;
        private Label comboLabel;
        private Label toastLabel;
        private Label resultTitle;
        private Label resultRank;
        private Label resultLevel;
        private Label resultXp;
        private Label resultCount;
        private Label resultBest;
        private Label clearProgressLabel;
        private Label levelBannerTitle;
        private Label levelBannerUnlock;
        private readonly List<FloatingXpItem> floatingItems = new List<FloatingXpItem>();
        private BlackHoleGameState previousMenuState = BlackHoleGameState.Title;
        private Coroutine levelUpRoutine;
        private Coroutine toastRoutine;
        private int joystickPointerId = -1;
        private float joystickScale = 1f;
        private float targetXpPercent;
        private float displayedLagPercent;
        private float displayedXpValue;
        private int targetXpValue;
        private int displayedRequiredXp = 5;
        private bool reducedMotion;
        private bool bound;
        private bool transitioningToGame;

        private void Awake()
        {
            document = GetComponent<UIDocument>();
        }

        private void Update()
        {
            if (!bound)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (settingsScreen != null && !settingsScreen.ClassListContains("hidden"))
                {
                    CloseSettings();
                }
                else if (game.State == BlackHoleGameState.Playing)
                {
                    game.PauseGame();
                }
                else if (game.State == BlackHoleGameState.Paused)
                {
                    game.ResumeGame();
                }
            }

            displayedLagPercent = Mathf.MoveTowards(
                displayedLagPercent,
                targetXpPercent,
                Time.unscaledDeltaTime * 1.9f);
            if (xpLag != null)
            {
                xpLag.style.width = Length.Percent(displayedLagPercent * 100f);
            }

            if (Mathf.Abs(displayedXpValue - targetXpValue) > 0.25f)
            {
                float speed = Mathf.Max(18f, Mathf.Abs(targetXpValue - displayedXpValue) * 5f);
                displayedXpValue = Mathf.MoveTowards(
                    displayedXpValue,
                    targetXpValue,
                    speed * Time.unscaledDeltaTime);
                xpLabel.text = Mathf.RoundToInt(displayedXpValue) + " / " + displayedRequiredXp;
            }

            if (radiusLabel != null && game.Player != null)
            {
                radiusLabel.text = "半径 " + game.Player.CurrentRadius.ToString("0.00") + " 米";
            }

            UpdateFloatingXp();
        }

        public void Bind(BlackHoleGameManager manager)
        {
            if (bound)
            {
                return;
            }

            game = manager;
            root = document.rootVisualElement;
            if (root == null)
            {
                Debug.LogError("Black Hole UI root is missing.");
                return;
            }

            CacheElements();
            ApplyFont();
            RegisterButtons();
            RegisterSettings();
            CreateFloatingXpPool();
            SetupJoystick();
            LayoutSafeArea();

            game.StateChanged += OnStateChanged;
            game.ProgressChanged += OnProgressChanged;
            game.LevelUp += OnLevelUp;
            game.TimerChanged += OnTimerChanged;
            game.XpPopupRequested += OnXpPopupRequested;
            game.ToastRequested += ShowToast;
            game.GameFinished += OnGameFinished;
            game.RankChanged += OnRankChanged;
            game.ClearProgressChanged += OnClearProgressChanged;

            root.RegisterCallback<GeometryChangedEvent>(OnRootGeometryChanged);
            bound = true;
            LoadSettings();
            StartCoroutine(PrewarmHiddenScreens());
        }

        public void ShowTitle(int bestLevel)
        {
            if (root == null)
            {
                root = document.rootVisualElement;
                if (root == null)
                {
                    return;
                }

                CacheElements();
            }

            titleScreen.RemoveFromClassList("hidden");
            hudScreen.AddToClassList("hidden");
            settingsScreen.AddToClassList("hidden");
            pauseScreen.AddToClassList("hidden");
            gameOverScreen.AddToClassList("hidden");
            bestLabel.text = "最高等级  " + Mathf.Max(1, bestLevel);
            ResetJoystick();
        }

        private void CacheElements()
        {
            titleScreen = root.Q<VisualElement>("title-screen");
            hudScreen = root.Q<VisualElement>("hud-screen");
            settingsScreen = root.Q<VisualElement>("settings-screen");
            pauseScreen = root.Q<VisualElement>("pause-screen");
            gameOverScreen = root.Q<VisualElement>("gameover-screen");
            fadeLayer = root.Q<VisualElement>("fade-layer");
            floatingXpLayer = root.Q<VisualElement>("floating-xp-layer");
            joystickRoot = root.Q<VisualElement>("joystick-root");
            joystickPad = root.Q<VisualElement>("joystick-pad");
            joystickNub = root.Q<VisualElement>("joystick-nub");
            xpFill = root.Q<VisualElement>("xp-fill");
            xpLag = root.Q<VisualElement>("xp-lag");
            clearProgressFill = root.Q<VisualElement>("clear-progress-fill");
            levelBanner = root.Q<VisualElement>("level-banner");
            comboElement = root.Q<VisualElement>("combo-chip");
            toastElement = root.Q<VisualElement>("context-toast");
            levelLabel = root.Q<Label>("level-label");
            radiusLabel = root.Q<Label>("radius-label");
            xpLabel = root.Q<Label>("xp-label");
            timerLabel = root.Q<Label>("timer-label");
            rankLabel = root.Q<Label>("rank-label");
            rankSubLabel = root.Q<Label>("rank-sub-label");
            scoreLabel = root.Q<Label>("score-label");
            massLabel = root.Q<Label>("mass-label");
            bestLabel = root.Q<Label>("best-label");
            comboLabel = root.Q<Label>("combo-label");
            toastLabel = root.Q<Label>("context-toast-label");
            resultTitle = root.Q<Label>("result-title");
            resultRank = root.Q<Label>("result-rank");
            resultLevel = root.Q<Label>("result-level");
            resultXp = root.Q<Label>("result-xp");
            resultCount = root.Q<Label>("result-count");
            resultBest = root.Q<Label>("result-best");
            clearProgressLabel = root.Q<Label>("clear-progress-label");
            levelBannerTitle = root.Q<Label>("level-banner-title");
            levelBannerUnlock = root.Q<Label>("level-banner-unlock");
        }

        private void ApplyFont()
        {
            cjkFontAsset = Resources.Load<FontAsset>("BlackHoleCJK Final SDF");
            if (cjkFontAsset != null)
            {
                root.style.unityFontDefinition = FontDefinition.FromSDFFont(cjkFontAsset);
                return;
            }

            if (uiFont != null)
            {
                root.style.unityFontDefinition = FontDefinition.FromFont(uiFont);
            }
        }

        private IEnumerator PrewarmHiddenScreens()
        {
            VisualElement[] screens =
            {
                settingsScreen,
                pauseScreen,
                gameOverScreen
            };

            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] == null)
                {
                    continue;
                }

                screens[i].pickingMode = PickingMode.Ignore;
                screens[i].style.opacity = 0.001f;
                screens[i].RemoveFromClassList("hidden");
            }

            yield return null;
            yield return null;

            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] == null)
                {
                    continue;
                }

                screens[i].style.opacity = 1f;
                screens[i].pickingMode = PickingMode.Position;
                screens[i].AddToClassList("hidden");
            }
        }

        private void RegisterButtons()
        {
            RegisterButton("start-button", StartGame);
            RegisterButton("title-settings-button", OpenSettings);
            RegisterButton("exit-button", QuitGame);
            RegisterButton("pause-button", PauseGame);
            RegisterButton("resume-button", ResumeGame);
            RegisterButton("pause-settings-button", OpenSettings);
            RegisterButton("restart-button", RestartGame);
            RegisterButton("back-title-button", ReturnToTitle);
            RegisterButton("settings-close-button", CloseSettings);
            RegisterButton("settings-apply-button", ApplyAndCloseSettings);
            RegisterButton("settings-defaults-button", ResetSettings);
            RegisterButton("play-again-button", RestartGame);
            RegisterButton("result-title-button", ReturnToTitle);
        }

        private void RegisterButton(string name, System.Action action)
        {
            Button button = root.Q<Button>(name);
            if (button == null)
            {
                Debug.LogWarning("Missing UI button: " + name);
                return;
            }

            button.clicked += () =>
            {
                game?.PlayUiClick();
                action();
            };
        }

        private void RegisterSettings()
        {
            Slider master = root.Q<Slider>("master-volume-slider");
            Slider sfx = root.Q<Slider>("sfx-volume-slider");
            Slider vfx = root.Q<Slider>("vfx-quality-slider");
            Slider shake = root.Q<Slider>("shake-slider");
            Slider joystickSize = root.Q<Slider>("joystick-size-slider");
            Slider joystickOpacity = root.Q<Slider>("joystick-opacity-slider");
            Toggle reduced = root.Q<Toggle>("reduced-motion-toggle");

            master?.RegisterValueChangedCallback(evt => game?.SetMasterVolume(evt.newValue / 100f));
            sfx?.RegisterValueChangedCallback(evt => game?.SetSfxVolume(evt.newValue / 100f));
            vfx?.RegisterValueChangedCallback(evt => game?.SetEffectQuality(Mathf.RoundToInt(evt.newValue)));
            shake?.RegisterValueChangedCallback(evt => game?.SetShakeStrength(evt.newValue / 100f));
            joystickSize?.RegisterValueChangedCallback(evt => ApplyJoystickSize(evt.newValue / 100f));
            joystickOpacity?.RegisterValueChangedCallback(evt => ApplyJoystickOpacity(evt.newValue / 100f));
            reduced?.RegisterValueChangedCallback(evt => ApplyReducedMotion(evt.newValue));
        }

        private void StartGame()
        {
            if (transitioningToGame)
            {
                return;
            }

            StartCoroutine(StartGameTransition());
        }

        private IEnumerator StartGameTransition()
        {
            transitioningToGame = true;
            settingsScreen.AddToClassList("hidden");
            pauseScreen.AddToClassList("hidden");
            gameOverScreen.AddToClassList("hidden");

            if (fadeLayer != null)
            {
                fadeLayer.RemoveFromClassList("hidden");
                fadeLayer.style.opacity = 0f;
                float elapsed = 0f;
                while (elapsed < 0.2f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    fadeLayer.style.opacity = Mathf.Clamp01(elapsed / 0.2f);
                    yield return null;
                }
            }

            game.StartGame();
            yield return null;

            if (fadeLayer != null)
            {
                float elapsed = 0f;
                while (elapsed < 0.28f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    fadeLayer.style.opacity = 1f - Mathf.Clamp01(elapsed / 0.28f);
                    yield return null;
                }

                fadeLayer.AddToClassList("hidden");
                fadeLayer.style.opacity = 0f;
            }

            transitioningToGame = false;
        }

        private void PauseGame()
        {
            game.PauseGame();
        }

        private void ResumeGame()
        {
            game.ResumeGame();
        }

        private void RestartGame()
        {
            game.RestartGame();
        }

        private void ReturnToTitle()
        {
            game.ReturnToTitle();
        }

        private void QuitGame()
        {
            Application.Quit();
        }

        private void OpenSettings()
        {
            previousMenuState = game.State;
            settingsScreen.RemoveFromClassList("hidden");
            settingsScreen.BringToFront();
            ResetJoystick();
        }

        private void CloseSettings()
        {
            settingsScreen.AddToClassList("hidden");
        }

        private void ApplyAndCloseSettings()
        {
            SaveSettings();
            CloseSettings();
        }

        private void ResetSettings()
        {
            root.Q<Slider>("master-volume-slider").value = 80f;
            root.Q<Slider>("sfx-volume-slider").value = 85f;
            root.Q<Slider>("vfx-quality-slider").value = 2f;
            root.Q<Slider>("shake-slider").value = 100f;
            root.Q<Slider>("joystick-size-slider").value = 100f;
            root.Q<Slider>("joystick-opacity-slider").value = 75f;
            root.Q<Toggle>("reduced-motion-toggle").value = false;
            SaveSettings();
        }

        private void OnStateChanged(BlackHoleGameState state)
        {
            switch (state)
            {
                case BlackHoleGameState.Title:
                    ShowTitle(PlayerPrefs.GetInt("BlackHole.BestLevel", 1));
                    break;
                case BlackHoleGameState.Playing:
                    titleScreen.AddToClassList("hidden");
                    hudScreen.RemoveFromClassList("hidden");
                    pauseScreen.AddToClassList("hidden");
                    settingsScreen.AddToClassList("hidden");
                    gameOverScreen.AddToClassList("hidden");
                    break;
                case BlackHoleGameState.Paused:
                    pauseScreen.RemoveFromClassList("hidden");
                    ResetJoystick();
                    break;
                case BlackHoleGameState.GameOver:
                    pauseScreen.AddToClassList("hidden");
                    settingsScreen.AddToClassList("hidden");
                    gameOverScreen.RemoveFromClassList("hidden");
                    ResetJoystick();
                    break;
            }
        }

        private void OnProgressChanged(HoleActor actor)
        {
            if (actor != game.Player)
            {
                return;
            }

            levelLabel.text = actor.Level.ToString();
            if (radiusLabel != null)
            {
                radiusLabel.text = "半径 " + actor.CurrentRadius.ToString("0.00") + " 米";
            }
            int required = game.GetRequiredXp(actor.Level);
            if (actor.CurrentXp < displayedXpValue || displayedRequiredXp != required)
            {
                displayedXpValue = actor.CurrentXp;
            }

            targetXpValue = actor.CurrentXp;
            displayedRequiredXp = required;
            xpLabel.text = Mathf.RoundToInt(displayedXpValue) + " / " + required;
            targetXpPercent = required > 0 ? Mathf.Clamp01(actor.CurrentXp / (float)required) : 1f;
            xpFill.style.width = Length.Percent(targetXpPercent * 100f);
            scoreLabel.text = actor.TotalXp.ToString("N0") + " 经验";
            massLabel.text = Mathf.RoundToInt(actor.MassScore).ToString("N0");
        }

        private void OnLevelUp(HoleActor actor, int previousLevel, int newLevel)
        {
            if (actor != game.Player)
            {
                return;
            }

            float previousRadius = game.GetRadiusForLevel(previousLevel);
            float radius = game.GetRadiusForLevel(newLevel);
            float growth = Mathf.Max(0f, radius - previousRadius);
            if (levelBannerTitle != null)
            {
                levelBannerTitle.text = "等级 " + newLevel + "  ·  +" + growth.ToString("0.00") + " 米";
            }

            if (levelBannerUnlock != null)
            {
                levelBannerUnlock.text = "半径 " + radius.ToString("0.00") + " 米  ·  " + GetUnlockText(newLevel);
            }

            if (levelBanner != null)
            {
                levelBanner.RemoveFromClassList("hidden");
            }

            if (levelUpRoutine != null)
            {
                StopCoroutine(levelUpRoutine);
            }

            levelUpRoutine = StartCoroutine(AnimateLevelBanner());
        }

        private IEnumerator AnimateLevelBanner()
        {
            levelBanner.style.opacity = 0f;
            levelBanner.style.scale = new Scale(new Vector2(0.86f, 0.86f));
            float elapsed = 0f;
            while (elapsed < 0.14f)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / 0.14f);
                levelBanner.style.opacity = t;
                float scale = Mathf.Lerp(0.86f, 1f, 1f - Mathf.Pow(1f - t, 3f));
                levelBanner.style.scale = new Scale(new Vector2(scale, scale));
                yield return null;
            }

            yield return new WaitForSecondsRealtime(2.8f);
            elapsed = 0f;
            while (elapsed < 0.22f)
            {
                elapsed += Time.unscaledDeltaTime;
                levelBanner.style.opacity = 1f - Mathf.Clamp01(elapsed / 0.22f);
                levelBanner.style.scale = new Scale(Vector2.one);
                yield return null;
            }

            levelBanner.AddToClassList("hidden");
            levelBanner.style.opacity = 1f;
            levelUpRoutine = null;
        }

        private void OnTimerChanged(float remaining)
        {
            int seconds = Mathf.CeilToInt(remaining);
            int minutes = seconds / 60;
            int rest = seconds % 60;
            timerLabel.text = minutes.ToString("00") + ":" + rest.ToString("00");
            timerLabel.EnableInClassList("timing-warning", seconds <= 10);
        }

        private void OnRankChanged(int rank)
        {
            rankLabel.text = "第 " + rank + " 名";
            rankSubLabel.text = game.Actors.Count + " 个黑洞";
            rankLabel.EnableInClassList("rank-up", rank == 1);
        }

        private void OnClearProgressChanged(float progress)
        {
            if (clearProgressFill != null)
            {
                clearProgressFill.style.width = Length.Percent(progress * 100f);
            }

            if (clearProgressLabel != null)
            {
                clearProgressLabel.text = (progress * 100f).ToString("0.0") + "%";
            }
        }

        private void OnXpPopupRequested(Vector3 worldPosition, int amount, SwallowCategory category)
        {
            ShowFloatingXp(worldPosition, amount, category);
            if (amount >= 30)
            {
                ShowCombo(amount);
            }
        }

        private void OnGameFinished(GameResult result)
        {
            resultTitle.text = result.completed
                ? "城市已被完全吞噬"
                : result.rank == 1
                    ? "本局最大黑洞"
                    : "城市已被重塑";
            resultRank.text = "第 " + result.rank + " 名";
            resultLevel.text = result.level.ToString();
            resultXp.text = result.totalXp.ToString("N0");
            resultCount.text = result.consumedCount.ToString();
            resultBest.text = "+" + result.bestConsumeXp;
            PlayerPrefs.SetInt("BlackHole.BestLevel", Mathf.Max(
                PlayerPrefs.GetInt("BlackHole.BestLevel", 1),
                result.level));
            PlayerPrefs.Save();
        }

        private void ShowFloatingXp(Vector3 worldPosition, int amount, SwallowCategory category)
        {
            Camera cameraComponent = Camera.main;
            if (cameraComponent == null || root.panel == null)
            {
                return;
            }

            Vector3 screenPoint = cameraComponent.WorldToScreenPoint(worldPosition + Vector3.up * 1.1f);
            if (screenPoint.z < 0f)
            {
                return;
            }

            Vector2 panelPoint = RuntimePanelUtils.ScreenToPanel(
                root.panel,
                new Vector2(screenPoint.x, screenPoint.y));
            FloatingXpItem item = GetFloatingItem();
            Vector2 width = new Vector2(
                Mathf.Max(1f, root.resolvedStyle.width),
                Mathf.Max(1f, root.resolvedStyle.height));
            panelPoint.x = Mathf.Clamp(panelPoint.x, width.x * 0.08f, width.x * 0.86f);
            panelPoint.y = Mathf.Clamp(panelPoint.y, width.y * 0.12f, width.y * 0.82f);

            item.Active = true;
            item.StartPosition = panelPoint;
            item.StartTime = Time.unscaledTime;
            item.Duration = category >= SwallowCategory.Residential
                ? 1.15f
                : category >= SwallowCategory.Vehicle
                    ? 0.9f
                    : 0.78f;
            item.Drift = Random.Range(-24f, 24f);

            item.Element.text = "+" + amount + " 经验";
            item.Element.RemoveFromClassList("floating-xp-medium");
            item.Element.RemoveFromClassList("floating-xp-large");
            item.Element.RemoveFromClassList("floating-xp-massive");
            if (amount >= 300)
            {
                item.Element.AddToClassList("floating-xp-massive");
            }
            else if (amount >= 50)
            {
                item.Element.AddToClassList("floating-xp-large");
            }
            else if (amount >= 8)
            {
                item.Element.AddToClassList("floating-xp-medium");
            }

            item.Element.style.display = DisplayStyle.Flex;
            item.Element.style.left = item.StartPosition.x;
            item.Element.style.top = item.StartPosition.y;
            item.Element.style.opacity = 1f;
            item.Element.style.scale = new Scale(new Vector2(0.74f, 0.74f));
        }

        private void CreateFloatingXpPool()
        {
            for (int i = 0; i < 24; i++)
            {
                Label label = new Label();
                label.AddToClassList("floating-xp");
                label.pickingMode = PickingMode.Ignore;
                label.style.display = DisplayStyle.None;
                floatingXpLayer.Add(label);
                floatingItems.Add(new FloatingXpItem
                {
                    Element = label,
                    Active = false
                });
            }
        }

        private FloatingXpItem GetFloatingItem()
        {
            for (int i = 0; i < floatingItems.Count; i++)
            {
                if (!floatingItems[i].Active)
                {
                    return floatingItems[i];
                }
            }

            return floatingItems[0];
        }

        private void UpdateFloatingXp()
        {
            if (reducedMotion)
            {
                for (int i = 0; i < floatingItems.Count; i++)
                {
                    FloatingXpItem item = floatingItems[i];
                    if (!item.Active)
                    {
                        continue;
                    }

                    float t = (Time.unscaledTime - item.StartTime) / item.Duration;
                    if (t >= 1f)
                    {
                        item.Active = false;
                        item.Element.style.display = DisplayStyle.None;
                        continue;
                    }

                    item.Element.style.top = item.StartPosition.y - 28f * t;
                    item.Element.style.opacity = 1f - Mathf.SmoothStep(0.55f, 1f, t);
                    item.Element.style.scale = new Scale(new Vector2(1f, 1f));
                }

                return;
            }

            for (int i = 0; i < floatingItems.Count; i++)
            {
                FloatingXpItem item = floatingItems[i];
                if (!item.Active)
                {
                    continue;
                }

                float t = (Time.unscaledTime - item.StartTime) / item.Duration;
                if (t >= 1f)
                {
                    item.Active = false;
                    item.Element.style.display = DisplayStyle.None;
                    continue;
                }

                float rise = (1f - Mathf.Pow(1f - t, 3f)) * 76f;
                float scale = t < 0.14f
                    ? Mathf.Lerp(0.74f, 1.15f, t / 0.14f)
                    : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.14f) / 0.22f));
                item.Element.style.left = item.StartPosition.x + item.Drift * t;
                item.Element.style.top = item.StartPosition.y - rise;
                item.Element.style.opacity = 1f - Mathf.SmoothStep(0.6f, 1f, t);
                item.Element.style.scale = new Scale(new Vector2(scale, scale));
            }
        }

        private void ShowCombo(int amount)
        {
            comboLabel.text = amount >= 250 ? "狂暴连吞" : "巨型目标 +" + amount;
            comboElement.RemoveFromClassList("hidden");
            if (toastRoutine != null)
            {
                StopCoroutine(toastRoutine);
            }

            toastRoutine = StartCoroutine(HideComboAfterDelay());
        }

        private IEnumerator HideComboAfterDelay()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            comboElement.AddToClassList("hidden");
            toastRoutine = null;
        }

        private void ShowToast(string message)
        {
            toastLabel.text = message;
            toastElement.RemoveFromClassList("hidden");
            if (toastRoutine != null)
            {
                StopCoroutine(toastRoutine);
            }

            toastRoutine = StartCoroutine(HideToastAfterDelay());
        }

        private IEnumerator HideToastAfterDelay()
        {
            yield return new WaitForSecondsRealtime(1.8f);
            toastElement.AddToClassList("hidden");
            toastRoutine = null;
        }

        private void SetupJoystick()
        {
            if (Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld)
            {
                joystickRoot.RemoveFromClassList("hidden");
                root.Q<Label>("move-hint").text = "拖动摇杆移动";
            }
            else
            {
                joystickRoot.AddToClassList("hidden");
                root.Q<Label>("move-hint").text = "WASD / 方向键移动";
            }

            joystickPad.RegisterCallback<PointerDownEvent>(OnJoystickDown);
            joystickPad.RegisterCallback<PointerMoveEvent>(OnJoystickMove);
            joystickPad.RegisterCallback<PointerUpEvent>(OnJoystickUp);
            joystickPad.RegisterCallback<PointerCancelEvent>(OnJoystickCancel);
            joystickPad.RegisterCallback<PointerCaptureOutEvent>(OnJoystickCaptureOut);
            ResetJoystick();
        }

        private void OnJoystickDown(PointerDownEvent evt)
        {
            if (game == null || game.State != BlackHoleGameState.Playing)
            {
                return;
            }

            joystickPointerId = evt.pointerId;
            joystickPad.CapturePointer(evt.pointerId);
            UpdateJoystick(evt.position);
            evt.StopPropagation();
        }

        private void OnJoystickMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != joystickPointerId)
            {
                return;
            }

            UpdateJoystick(evt.position);
            evt.StopPropagation();
        }

        private void OnJoystickUp(PointerUpEvent evt)
        {
            if (evt.pointerId != joystickPointerId)
            {
                return;
            }

            joystickPad.ReleasePointer(evt.pointerId);
            joystickPointerId = -1;
            ResetJoystick();
            evt.StopPropagation();
        }

        private void OnJoystickCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId == joystickPointerId)
            {
                joystickPointerId = -1;
                ResetJoystick();
            }
        }

        private void OnJoystickCaptureOut(PointerCaptureOutEvent evt)
        {
            joystickPointerId = -1;
            ResetJoystick();
        }

        private void UpdateJoystick(Vector2 panelPosition)
        {
            Vector2 local = joystickPad.WorldToLocal(panelPosition);
            float padSize = joystickPad.resolvedStyle.width;
            Vector2 center = Vector2.one * (padSize * 0.5f);
            Vector2 delta = local - center;
            float maxRadius = padSize * 0.34f;
            if (delta.magnitude > maxRadius)
            {
                delta = delta.normalized * maxRadius;
            }

            float nubSize = joystickNub.resolvedStyle.width;
            joystickNub.style.left = center.x + delta.x - nubSize * 0.5f;
            joystickNub.style.top = center.y + delta.y - nubSize * 0.5f;
            game?.SetJoystickInput(new Vector2(delta.x / maxRadius, -delta.y / maxRadius));
        }

        private void ResetJoystick()
        {
            game?.SetJoystickInput(Vector2.zero);
            joystickPointerId = -1;
            if (joystickPad == null || joystickNub == null)
            {
                return;
            }

            float padSize = joystickPad.resolvedStyle.width;
            if (float.IsNaN(padSize) || padSize <= 0f)
            {
                padSize = 168f;
            }

            float nubSize = joystickNub.resolvedStyle.width;
            if (float.IsNaN(nubSize) || nubSize <= 0f)
            {
                nubSize = 66f;
            }

            joystickNub.style.left = (padSize - nubSize) * 0.5f;
            joystickNub.style.top = (padSize - nubSize) * 0.5f;
        }

        private void ApplyJoystickSize(float scale)
        {
            joystickScale = Mathf.Clamp(scale, 0.8f, 1.3f);
            joystickPad.style.width = 168f * joystickScale;
            joystickPad.style.height = 168f * joystickScale;
            ResetJoystick();
        }

        private void ApplyJoystickOpacity(float opacity)
        {
            joystickRoot.style.opacity = Mathf.Clamp(opacity, 0.3f, 1f);
        }

        private void ApplyReducedMotion(bool value)
        {
            reducedMotion = value;
            game?.SetReducedMotion(value);
        }

        private void LoadSettings()
        {
            Slider master = root.Q<Slider>("master-volume-slider");
            Slider sfx = root.Q<Slider>("sfx-volume-slider");
            Slider vfx = root.Q<Slider>("vfx-quality-slider");
            Slider shake = root.Q<Slider>("shake-slider");
            Slider joystickSize = root.Q<Slider>("joystick-size-slider");
            Slider joystickOpacity = root.Q<Slider>("joystick-opacity-slider");
            Toggle reduced = root.Q<Toggle>("reduced-motion-toggle");

            if (master != null) master.value = PlayerPrefs.GetFloat("BlackHole.Volume", 0.8f) * 100f;
            if (sfx != null) sfx.value = PlayerPrefs.GetFloat("BlackHole.Sfx", 0.85f) * 100f;
            if (vfx != null) vfx.value = PlayerPrefs.GetInt("BlackHole.Vfx", 2);
            if (shake != null) shake.value = PlayerPrefs.GetFloat("BlackHole.Shake", 1f) * 100f;
            if (joystickSize != null) joystickSize.value = PlayerPrefs.GetFloat("BlackHole.JoystickSize", 1f) * 100f;
            if (joystickOpacity != null) joystickOpacity.value = PlayerPrefs.GetFloat("BlackHole.JoystickOpacity", 0.75f) * 100f;
            if (reduced != null) reduced.value = PlayerPrefs.GetInt("BlackHole.ReducedMotion", 0) == 1;
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetFloat("BlackHole.Volume", root.Q<Slider>("master-volume-slider").value / 100f);
            PlayerPrefs.SetFloat("BlackHole.Sfx", root.Q<Slider>("sfx-volume-slider").value / 100f);
            PlayerPrefs.SetInt("BlackHole.Vfx", Mathf.RoundToInt(root.Q<Slider>("vfx-quality-slider").value));
            PlayerPrefs.SetFloat("BlackHole.Shake", root.Q<Slider>("shake-slider").value / 100f);
            PlayerPrefs.SetFloat("BlackHole.JoystickSize", root.Q<Slider>("joystick-size-slider").value / 100f);
            PlayerPrefs.SetFloat("BlackHole.JoystickOpacity", root.Q<Slider>("joystick-opacity-slider").value / 100f);
            PlayerPrefs.SetInt("BlackHole.ReducedMotion", root.Q<Toggle>("reduced-motion-toggle").value ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void LayoutSafeArea()
        {
            Rect safe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            root.style.paddingLeft = Length.Percent(safe.xMin / Screen.width * 100f);
            root.style.paddingRight = Length.Percent((1f - safe.xMax / Screen.width) * 100f);
            root.style.paddingTop = Length.Percent((1f - safe.yMax / Screen.height) * 100f);
            root.style.paddingBottom = Length.Percent(safe.yMin / Screen.height * 100f);
        }

        private void OnRootGeometryChanged(GeometryChangedEvent evt)
        {
            LayoutSafeArea();
        }

        private static string GetUnlockText(int level)
        {
            if (level >= 12)
            {
                return "大型地标与终局高楼已解锁";
            }

            if (level >= 9)
            {
                return "商业高楼与城市设施已解锁";
            }

            if (level >= 6)
            {
                return "居民楼、商铺与大树已解锁";
            }

            if (level >= 3)
            {
                return "汽车、公交与街道物体已解锁";
            }

            return "继续吞噬密集的城市物体";
        }

    }
}
