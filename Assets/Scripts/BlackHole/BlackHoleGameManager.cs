using System;
using System.Collections.Generic;
using Demo2.City;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Demo2.BlackHole
{
    public enum BlackHoleGameState
    {
        Title,
        Playing,
        Paused,
        GameOver
    }

    [Serializable]
    public sealed class GameResult
    {
        public int rank;
        public int level;
        public int totalXp;
        public int consumedCount;
        public int bestConsumeXp;
        public float duration;
        public bool completed;
    }

    public sealed class BlackHoleGameManager : MonoBehaviour
    {
        private static readonly int[] RequiredExperience =
        {
            5, 12, 24, 42, 68,
            100, 140, 190, 250, 320,
            400, 490, 590, 700, 820,
            950, 1100, 1260, 1440, 1440
        };

        private static readonly float[] LevelRadius =
        {
            1.00f, 1.55f, 2.20f, 3.00f, 3.90f,
            4.90f, 6.10f, 7.40f, 8.80f, 10.30f,
            11.90f, 13.60f, 15.40f, 17.20f, 19.00f,
            20.80f, 22.50f, 24.00f, 25.50f, 27.00f
        };

        private static readonly float[] LevelSpeed =
        {
            12.45f, 12.30f, 12.15f, 12.00f, 11.85f,
            11.70f, 11.55f, 11.40f, 11.25f, 11.025f,
            10.80f, 10.575f, 10.35f, 10.125f, 9.90f,
            9.75f, 9.60f, 9.45f, 9.30f, 9.15f
        };

        private static readonly int[] RoadCenters = { -180, -120, -60, 0, 60, 120, 180 };

        [SerializeField] private float matchDuration = 300f;
        [SerializeField] private float worldRadius = 184f;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip consumeClip;
        [SerializeField] private AudioClip levelUpClip;

        private readonly List<Swallowable> swallowables = new List<Swallowable>();
        private readonly List<HoleActor> actors = new List<HoleActor>();
        private readonly List<Collider> groundColliders = new List<Collider>();
        private BlackHoleEffectDirector effects;
        private BlackHoleCameraController cameraController;
        private BlackHoleUIController ui;
        private GroundHoleController groundHoleController;
        private AudioSource audioSource;
        private CityVehicleMover[] cityVehicles;
        private CityAnimatedPedestrian[] animatedPedestrians;
        private CityPedestrianWalker[] simplePedestrians;
        private CityBirdFlock[] birdFlocks;
        private Animator[] cityAnimators;
        private float[] animatorSpeeds;
        private bool worldPaused;
        private float remainingTime;
        private float rankRefreshTimer;
        private float initialSwallowableMass;
        private float clearedMass;
        private int localRank = 1;
        private int totalConsumed;
        private int bestConsume;
        private Vector2 joystickInput;
        private bool endedRaised;
        private float nextRejectHintTime;

        public static BlackHoleGameManager Instance { get; private set; }

        public BlackHoleGameState State { get; private set; } = BlackHoleGameState.Title;
        public HoleActor Player { get; private set; }
        public float RemainingTime => remainingTime;
        public float MatchDuration => matchDuration;
        public float WorldRadius => worldRadius;
        public int MaxLevel => LevelRadius.Length;
        public int LocalRank => localRank;
        public float ClearProgress =>
            initialSwallowableMass <= 0f
                ? 0f
                : Mathf.Clamp01(clearedMass / initialSwallowableMass);
        public IReadOnlyList<Swallowable> Swallowables => swallowables;
        public IReadOnlyList<HoleActor> Actors => actors;
        public IReadOnlyList<Collider> GroundColliders
        {
            get
            {
                if (groundColliders.Count == 0)
                {
                    CacheGroundColliders();
                }

                return groundColliders;
            }
        }
        public bool CanReceiveProgress => State == BlackHoleGameState.Playing;

        public event Action<BlackHoleGameState> StateChanged;
        public event Action<HoleActor> ProgressChanged;
        public event Action<HoleActor, int, int> LevelUp;
        public event Action<float> TimerChanged;
        public event Action<Vector3, int, SwallowCategory> XpPopupRequested;
        public event Action<string> ToastRequested;
        public event Action<GameResult> GameFinished;
        public event Action<int> RankChanged;
        public event Action<float> ClearProgressChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        private void Start()
        {
            Camera cameraComponent = Camera.main;
            if (cameraComponent != null)
            {
                cameraController = cameraComponent.GetComponent<BlackHoleCameraController>();
                if (cameraController == null)
                {
                    cameraController = cameraComponent.gameObject.AddComponent<BlackHoleCameraController>();
                }

                cameraController.Initialize();
            }

            GameObject effectsObject = new GameObject("Black Hole Effects");
            effectsObject.transform.SetParent(transform, false);
            effects = effectsObject.AddComponent<BlackHoleEffectDirector>();
            effects.Initialize(cameraController);

            CacheGroundColliders();
            CityPropSeeder.Populate();
            RegisterSwallowables();
            CacheAmbientAnimatedObjects();
            CreateActors();
            groundHoleController = GetComponent<GroundHoleController>();
            if (groundHoleController == null)
            {
                groundHoleController = gameObject.AddComponent<GroundHoleController>();
            }

            groundHoleController.Initialize();
            BindUi();

            remainingTime = matchDuration;
            SetState(BlackHoleGameState.Title);
            RefreshRanking(true);
        }

        private void Update()
        {
            if (State != BlackHoleGameState.Playing)
            {
                return;
            }

            remainingTime -= Time.deltaTime;
            TimerChanged?.Invoke(Mathf.Max(0f, remainingTime));

            rankRefreshTimer -= Time.deltaTime;
            if (rankRefreshTimer <= 0f)
            {
                rankRefreshTimer = 0.25f;
                RefreshRanking(false);
            }

            if (remainingTime <= 0f)
            {
                EndGame();
            }
        }

        public void StartGame()
        {
            if (State != BlackHoleGameState.Title && State != BlackHoleGameState.GameOver)
            {
                return;
            }

            Time.timeScale = 1f;
            endedRaised = false;
            totalConsumed = 0;
            bestConsume = 0;
            clearedMass = 0f;
            remainingTime = matchDuration;
            joystickInput = Vector2.zero;

            for (int i = 0; i < actors.Count; i++)
            {
                actors[i].SetVisible(true);
            }

            SetState(BlackHoleGameState.Playing);
            cameraController?.Follow(Player);
            TimerChanged?.Invoke(remainingTime);
            ClearProgressChanged?.Invoke(0f);
            ProgressChanged?.Invoke(Player);
            RefreshRanking(true);
            PlayUiClick();
        }

        public void PauseGame()
        {
            if (State != BlackHoleGameState.Playing)
            {
                return;
            }

            joystickInput = Vector2.zero;
            SetState(BlackHoleGameState.Paused);
            SetWorldPaused(true);
            PlayUiClick();
        }

        public void ResumeGame()
        {
            if (State != BlackHoleGameState.Paused)
            {
                return;
            }

            SetWorldPaused(false);
            SetState(BlackHoleGameState.Playing);
            PlayUiClick();
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }

        public void SetJoystickInput(Vector2 value)
        {
            joystickInput = value.sqrMagnitude > 1f ? value.normalized : value;
        }

        public Vector2 GetPlayerMoveInput()
        {
            if (State != BlackHoleGameState.Playing)
            {
                return Vector2.zero;
            }

            Vector2 keyboard = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical"));
            if (keyboard.sqrMagnitude > 0.01f)
            {
                return keyboard.normalized;
            }

            return joystickInput;
        }

        public float GetMoveSpeed(HoleActor actor)
        {
            if (actor == null)
            {
                return 0f;
            }

            int index = Mathf.Clamp(actor.Level - 1, 0, LevelSpeed.Length - 1);
            return LevelSpeed[index];
        }

        public int GetRequiredXp(int level)
        {
            return RequiredExperience[Mathf.Clamp(level - 1, 0, RequiredExperience.Length - 1)];
        }

        public float GetRadiusForLevel(int level)
        {
            return LevelRadius[Mathf.Clamp(level - 1, 0, LevelRadius.Length - 1)];
        }

        public int GetRankFor(HoleActor actor)
        {
            List<HoleActor> sorted = new List<HoleActor>(actors);
            sorted.Sort(CompareActors);
            return sorted.IndexOf(actor) + 1;
        }

        public void TryConsumeNearby(HoleActor actor)
        {
            if (State != BlackHoleGameState.Playing || actor == null || !actor.IsAlive)
            {
                return;
            }

            Swallowable nearest = null;
            Swallowable lockedNearby = null;
            float nearestDistance = float.MaxValue;
            float lockedDistance = float.MaxValue;
            Vector3 actorPosition = actor.transform.position;

            for (int i = swallowables.Count - 1; i >= 0; i--)
            {
                Swallowable target = swallowables[i];
                if (target == null)
                {
                    swallowables.RemoveAt(i);
                    continue;
                }

                if (!target.IsAvailable)
                {
                    continue;
                }

                Vector3 delta = target.WorldVisualCenter - actorPosition;
                delta.y = 0f;
                float distance = delta.sqrMagnitude;
                bool fullyEligible = actor.CurrentRadius >= target.RequiredRadius;
                if (!fullyEligible)
                {
                    float lockedTrigger = actor.CurrentRadius + target.VisualRadius * 0.55f;
                    if (distance <= lockedTrigger * lockedTrigger && distance < lockedDistance)
                    {
                        lockedNearby = target;
                        lockedDistance = distance;
                    }

                    continue;
                }

                float triggerRadius = fullyEligible
                    ? actor.CurrentRadius * 0.78f
                    : 0f;
                if (distance <= triggerRadius * triggerRadius)
                {
                    if (distance >= nearestDistance)
                    {
                        continue;
                    }

                    nearest = target;
                    nearestDistance = distance;
                }
            }

            if (nearest != null)
            {
                nearest.TryConsume(actor, this);
                return;
            }

            if (actor == Player && lockedNearby != null && Time.unscaledTime >= nextRejectHintTime)
            {
                nextRejectHintTime = Time.unscaledTime + 2.8f;
                ShowToast("目标过大，请先成长");
                effects?.PlayReject(lockedNearby.transform.position);
            }
        }

        private void CacheGroundColliders()
        {
            groundColliders.Clear();
            GameObject groundRoot = GameObject.Find("01 Ground");
            if (groundRoot != null)
            {
                Collider[] colliders = groundRoot.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                {
                    if (colliders[i] != null && !colliders[i].isTrigger)
                    {
                        groundColliders.Add(colliders[i]);
                    }
                }
            }

            if (groundColliders.Count == 0)
            {
                GameObject outerGrass = GameObject.Find("Outer Grass");
                Collider ground = outerGrass != null ? outerGrass.GetComponent<Collider>() : null;
                if (ground != null)
                {
                    groundColliders.Add(ground);
                }
            }
        }

        public Swallowable FindBestTargetFor(HoleActor actor)
        {
            if (actor == null)
            {
                return null;
            }

            Swallowable best = null;
            float bestScore = 0f;
            Vector3 actorPosition = actor.transform.position;
            for (int i = 0; i < swallowables.Count; i++)
            {
                Swallowable target = swallowables[i];
                if (target == null || !target.IsAvailable)
                {
                    continue;
                }

                if (target.RequiredRadius > actor.CurrentRadius)
                {
                    continue;
                }

                Vector3 delta = target.transform.position - actorPosition;
                delta.y = 0f;
                float distance = delta.magnitude;
                if (distance > 115f)
                {
                    continue;
                }

                float score = target.ExperienceReward / (distance + 7f);
                if (score > bestScore)
                {
                    best = target;
                    bestScore = score;
                }
            }

            return best;
        }

        public Vector3 GetRandomRoadPoint(float padding)
        {
            float road = RoadCenters[UnityEngine.Random.Range(0, RoadCenters.Length)];
            bool vertical = UnityEngine.Random.value > 0.5f;
            float along = UnityEngine.Random.Range(-170f, 170f);
            float lane = UnityEngine.Random.value > 0.5f ? 4.2f : -4.2f;
            float limit = worldRadius - padding;
            if (vertical)
            {
                return new Vector3(
                    Mathf.Clamp(road + lane, -limit, limit),
                    0.22f,
                    Mathf.Clamp(along, -limit, limit));
            }

            return new Vector3(
                Mathf.Clamp(along, -limit, limit),
                0.22f,
                Mathf.Clamp(road + lane, -limit, limit));
        }

        public void CommitConsume(HoleActor actor, Swallowable target, Vector3 worldPosition)
        {
            if (actor == null || target == null || State == BlackHoleGameState.GameOver)
            {
                return;
            }

            int reward = Mathf.Max(1, target.ExperienceReward);
            float consumedMass = Mathf.Max(1f, target.MassValue);
            effects?.PlayConsume(target.Category, worldPosition, target.VisualRadius);
            actor.AddMass(consumedMass);
            XpPopupRequested?.Invoke(worldPosition, reward, target.Category);
            actor.AddExperience(reward);
            clearedMass += consumedMass;
            float progress = ClearProgress;
            ClearProgressChanged?.Invoke(progress);

            if (actor == Player)
            {
                totalConsumed++;
                bestConsume = Mathf.Max(bestConsume, reward);
            }

            if (reward >= 1)
            {
                PlayConsumeSound(reward);
            }

            if (progress >= 0.9995f)
            {
                EndGame(true);
            }
        }

        public void NotifyProgressChanged(HoleActor actor)
        {
            ProgressChanged?.Invoke(actor);
            if (actor == Player)
            {
                RefreshRanking(false);
            }
        }

        public void NotifyLevelUp(HoleActor actor, int previousLevel, int newLevel)
        {
            LevelUp?.Invoke(actor, previousLevel, newLevel);
            if (actor != Player)
            {
                effects?.PlayLevelUp(actor.transform.position);
                return;
            }

            effects?.PlayLevelUp(actor.transform.position);
            PlayLevelUpSound();
        }

        public void NotifyRadiusChanged(HoleActor actor)
        {
            if (actor == Player)
            {
                // Radius growth is read directly by the camera each frame.
            }
        }

        public void ShowToast(string message)
        {
            ToastRequested?.Invoke(message);
        }

        public void SetEffectQuality(int level)
        {
            effects?.SetQuality(level);
        }

        public void SetReducedMotion(bool value)
        {
            effects?.SetReducedMotion(value);
            cameraController?.SetShakeMultiplier(value ? 0.3f : 1f);
        }

        public void SetShakeStrength(float normalized)
        {
            cameraController?.SetShakeMultiplier(Mathf.Clamp01(normalized));
        }

        public void SetMasterVolume(float normalized)
        {
            AudioListener.volume = Mathf.Clamp01(normalized);
        }

        public void SetSfxVolume(float normalized)
        {
            if (audioSource != null)
            {
                audioSource.volume = Mathf.Clamp01(normalized);
            }
        }

        public void PlayUiClick()
        {
            if (audioSource != null && uiClickClip != null)
            {
                audioSource.pitch = UnityEngine.Random.Range(0.96f, 1.04f);
                audioSource.PlayOneShot(uiClickClip, 0.68f);
            }
        }

        private void RegisterSwallowables()
        {
            swallowables.Clear();
            initialSwallowableMass = 0f;
            Swallowable[] found = FindObjectsOfType<Swallowable>();
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].IsAvailable)
                {
                    swallowables.Add(found[i]);
                    initialSwallowableMass += Mathf.Max(1f, found[i].MassValue);
                }
            }
        }

        private void CacheAmbientAnimatedObjects()
        {
            cityVehicles = FindObjectsOfType<CityVehicleMover>();
            animatedPedestrians = FindObjectsOfType<CityAnimatedPedestrian>();
            simplePedestrians = FindObjectsOfType<CityPedestrianWalker>();
            birdFlocks = FindObjectsOfType<CityBirdFlock>();
            cityAnimators = FindObjectsOfType<Animator>();
            animatorSpeeds = new float[cityAnimators.Length];
            for (int i = 0; i < cityAnimators.Length; i++)
            {
                animatorSpeeds[i] = cityAnimators[i] != null ? cityAnimators[i].speed : 1f;
            }
        }

        private void SetWorldPaused(bool paused)
        {
            if (worldPaused == paused)
            {
                return;
            }

            worldPaused = paused;
            for (int i = 0; i < cityVehicles.Length; i++)
            {
                if (cityVehicles[i] != null)
                {
                    cityVehicles[i].enabled = !paused;
                }
            }

            for (int i = 0; i < animatedPedestrians.Length; i++)
            {
                if (animatedPedestrians[i] != null)
                {
                    animatedPedestrians[i].enabled = !paused;
                }
            }

            for (int i = 0; i < simplePedestrians.Length; i++)
            {
                if (simplePedestrians[i] != null)
                {
                    simplePedestrians[i].enabled = !paused;
                }
            }

            for (int i = 0; i < birdFlocks.Length; i++)
            {
                if (birdFlocks[i] != null)
                {
                    birdFlocks[i].enabled = !paused;
                }
            }

            for (int i = 0; i < cityAnimators.Length; i++)
            {
                if (cityAnimators[i] != null)
                {
                    cityAnimators[i].speed = paused ? 0f : animatorSpeeds[i];
                }
            }
        }

        private void CreateActors()
        {
            Player = CreateActor("PLAYER", true, new Vector3(0f, 0.22f, -18f), new Color(0.28f, 0.91f, 1f));
            CreateActor("CRIMSON VORTEX", false, new Vector3(-92f, 0.22f, -95f), new Color(1f, 0.28f, 0.5f));
            CreateActor("AMBER ABYSS", false, new Vector3(94f, 0.22f, 91f), new Color(1f, 0.65f, 0.22f));
        }

        private HoleActor CreateActor(string actorName, bool player, Vector3 position, Color color)
        {
            GameObject actorObject = new GameObject(actorName);
            actorObject.transform.SetParent(transform, false);
            actorObject.transform.position = position;
            HoleActor actor = actorObject.AddComponent<HoleActor>();
            actor.Initialize(this, actorName, player, color);
            actor.SetVisible(false);
            actors.Add(actor);
            return actor;
        }

        private void BindUi()
        {
            ui = FindObjectOfType<BlackHoleUIController>();
            if (ui == null)
            {
                Debug.LogError("BlackHoleUIController was not found in the BlackHole scene.");
                return;
            }

            ui.Bind(this);
            ui.ShowTitle(PlayerPrefs.GetInt("BlackHole.BestLevel", 1));
        }

        private void SetState(BlackHoleGameState state)
        {
            if (State == state)
            {
                return;
            }

            State = state;
            StateChanged?.Invoke(state);
        }

        private void EndGame(bool completed = false)
        {
            if (endedRaised)
            {
                return;
            }

            endedRaised = true;
            remainingTime = 0f;
            joystickInput = Vector2.zero;
            SetState(BlackHoleGameState.GameOver);
            Time.timeScale = 1f;
            SetWorldPaused(false);
            RefreshRanking(true);

            PlayerPrefs.SetInt("BlackHole.BestLevel", Mathf.Max(
                PlayerPrefs.GetInt("BlackHole.BestLevel", 1),
                Player.Level));
            PlayerPrefs.SetInt("BlackHole.BestXp", Mathf.Max(
                PlayerPrefs.GetInt("BlackHole.BestXp", 0),
                Player.TotalXp));
            PlayerPrefs.Save();

            GameResult result = new GameResult
            {
                rank = localRank,
                level = Player.Level,
                totalXp = Player.TotalXp,
                consumedCount = totalConsumed,
                bestConsumeXp = bestConsume,
                duration = matchDuration,
                completed = completed
            };
            GameFinished?.Invoke(result);
        }

        private void RefreshRanking(bool force)
        {
            List<HoleActor> sorted = new List<HoleActor>(actors);
            sorted.Sort(CompareActors);
            int previousRank = localRank;
            localRank = sorted.IndexOf(Player) + 1;
            if (force || previousRank != localRank)
            {
                RankChanged?.Invoke(localRank);
            }
        }

        private static int CompareActors(HoleActor left, HoleActor right)
        {
            if (left == null && right == null)
            {
                return 0;
            }

            if (left == null)
            {
                return 1;
            }

            if (right == null)
            {
                return -1;
            }

            int levelComparison = right.Level.CompareTo(left.Level);
            if (levelComparison != 0)
            {
                return levelComparison;
            }

            int xpComparison = right.TotalXp.CompareTo(left.TotalXp);
            if (xpComparison != 0)
            {
                return xpComparison;
            }

            return right.MassScore.CompareTo(left.MassScore);
        }

        private void PlayConsumeSound(int reward)
        {
            if (audioSource == null || consumeClip == null)
            {
                return;
            }

            audioSource.pitch = Mathf.Lerp(0.96f, 1.13f, Mathf.Clamp01(reward / 500f)) +
                                UnityEngine.Random.Range(-0.035f, 0.035f);
            audioSource.PlayOneShot(consumeClip, Mathf.Lerp(0.36f, 0.7f, Mathf.Clamp01(reward / 300f)));
        }

        private void PlayLevelUpSound()
        {
            if (audioSource == null || levelUpClip == null)
            {
                return;
            }

            audioSource.pitch = 1f;
            audioSource.PlayOneShot(levelUpClip, 0.82f);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
