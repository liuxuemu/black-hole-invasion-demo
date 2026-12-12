using UnityEngine;

namespace Demo2.BlackHole
{
    public sealed class HoleActor : MonoBehaviour
    {
        private BlackHoleGameManager game;
        private HoleVisual visual;
        private Vector3 wanderTarget;
        private float targetRadius;
        private float scanTimer;
        private float aiThinkTimer;
        private bool visible = true;

        public string DisplayName { get; private set; }
        public bool IsPlayer { get; private set; }
        public int Level { get; private set; } = 1;
        public int CurrentXp { get; private set; }
        public int TotalXp { get; private set; }
        public float MassScore { get; private set; }
        public int ConsumedCount { get; private set; }
        public int BestConsumeXp { get; private set; }
        public float CurrentRadius { get; private set; } = 1f;
        public Color AccentColor { get; private set; }
        public bool IsAlive => visible && gameObject.activeInHierarchy;

        public void Initialize(
            BlackHoleGameManager owner,
            string displayName,
            bool player,
            Color accentColor)
        {
            game = owner;
            DisplayName = displayName;
            IsPlayer = player;
            AccentColor = accentColor;
            CurrentRadius = 1f;
            targetRadius = CurrentRadius;

            GameObject visualObject = new GameObject("Hole Visual");
            visualObject.transform.SetParent(transform, false);
            visual = visualObject.AddComponent<HoleVisual>();
            visual.Initialize(accentColor, player);
            visualObject.transform.localScale = Vector3.one * CurrentRadius;

            visualObject.SetActive(visible);
            wanderTarget = transform.position + new Vector3(10f, 0f, 10f);
        }

        public void SetVisible(bool value)
        {
            visible = value;
            if (visual != null)
            {
                visual.gameObject.SetActive(value);
            }
        }

        public void AddExperience(int amount)
        {
            amount = Mathf.Max(1, amount);
            if (game == null || !game.CanReceiveProgress)
            {
                return;
            }

            TotalXp += amount;
            ConsumedCount++;
            BestConsumeXp = Mathf.Max(BestConsumeXp, amount);
            CurrentXp += amount;

            int previousLevel = Level;
            while (Level < game.MaxLevel &&
                   CurrentXp >= game.GetRequiredXp(Level))
            {
                CurrentXp -= game.GetRequiredXp(Level);
                Level++;
                targetRadius = game.GetRadiusForLevel(Level);
            }

            if (Level >= game.MaxLevel)
            {
                CurrentXp = Mathf.Min(CurrentXp, game.GetRequiredXp(Level));
            }

            game.NotifyProgressChanged(this);
            if (Level > previousLevel)
            {
                game.NotifyLevelUp(this, previousLevel, Level);
            }
        }

        public void AddMass(float amount)
        {
            MassScore += Mathf.Max(0f, amount);
        }

        private void Update()
        {
            if (game == null || game.State != BlackHoleGameState.Playing)
            {
                return;
            }

            float previousRadius = CurrentRadius;
            float radiusBlend = 1f - Mathf.Exp(-6.5f * Time.deltaTime);
            CurrentRadius = Mathf.Lerp(CurrentRadius, targetRadius, radiusBlend);
            if (Mathf.Abs(targetRadius - CurrentRadius) < 0.002f)
            {
                CurrentRadius = targetRadius;
            }
            if (visual != null)
            {
                visual.transform.localScale = Vector3.one * CurrentRadius;
                if (!Mathf.Approximately(previousRadius, CurrentRadius))
                {
                    game.NotifyRadiusChanged(this);
                }
            }

            if (IsPlayer)
            {
                MovePlayer();
            }
            else
            {
                MoveAi();
            }

            scanTimer -= Time.deltaTime;
            if (scanTimer <= 0f)
            {
                scanTimer = 0.1f;
                game.TryConsumeNearby(this);
            }
        }

        private void MovePlayer()
        {
            Vector2 input = game.GetPlayerMoveInput();
            if (input.sqrMagnitude < 0.0025f)
            {
                return;
            }

            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }

            Vector3 direction = new Vector3(input.x, 0f, input.y);
            float speed = game.GetMoveSpeed(this);
            transform.position += direction * (speed * Time.deltaTime);
            ClampToWorld();
        }

        private void MoveAi()
        {
            aiThinkTimer -= Time.deltaTime;
            Swallowable target = null;
            if (aiThinkTimer <= 0f)
            {
                aiThinkTimer = 0.35f;
                target = game.FindBestTargetFor(this);
                if (target == null)
                {
                    wanderTarget = game.GetRandomRoadPoint(CurrentRadius + 2f);
                }
            }

            Vector3 destination = target != null ? target.transform.position : wanderTarget;
            Vector3 delta = destination - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.16f)
            {
                Vector3 direction = delta.normalized;
                transform.position += direction * (game.GetMoveSpeed(this) * 0.92f * Time.deltaTime);
                ClampToWorld();
            }
        }

        private void ClampToWorld()
        {
            float boundary = game.WorldRadius - CurrentRadius;
            Vector3 position = transform.position;
            position.x = Mathf.Clamp(position.x, -boundary, boundary);
            position.z = Mathf.Clamp(position.z, -boundary, boundary);
            transform.position = position;
        }
    }
}
