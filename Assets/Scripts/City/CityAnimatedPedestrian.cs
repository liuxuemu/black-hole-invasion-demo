using UnityEngine;

namespace Demo2.City
{
    public sealed class CityAnimatedPedestrian : MonoBehaviour
    {
        public Vector3 pointA;
        public Vector3 pointB;
        public float speed = 0.82f;

        [Range(0f, 1f)]
        public float initialProgress;

        public string walkState = "walk";
        public string idleState = "idle";
        public float minIdleTime = 1.2f;
        public float maxIdleTime = 4.5f;
        public bool stationary;

        private Animator animator;
        private bool movingToB = true;
        private bool waiting;
        private float idleTimer;

        private void Start()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
            }

            transform.position = Vector3.Lerp(pointA, pointB, initialProgress);
            movingToB = initialProgress < 0.65f;
            idleTimer = Random.Range(minIdleTime, maxIdleTime);

            if (stationary)
            {
                transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                Play(idleState);
                enabled = false;
                return;
            }

            FaceTarget();
            Play(walkState);
        }

        private void Update()
        {
            if (waiting)
            {
                idleTimer -= Time.deltaTime;
                if (idleTimer <= 0f)
                {
                    waiting = false;
                    movingToB = !movingToB;
                    FaceTarget();
                    Play(walkState);
                }

                return;
            }

            Vector3 target = movingToB ? pointB : pointA;
            transform.position = Vector3.MoveTowards(
                transform.position,
                target,
                speed * Time.deltaTime);

            if ((transform.position - target).sqrMagnitude < 0.03f)
            {
                waiting = true;
                idleTimer = Random.Range(minIdleTime, maxIdleTime);
                Play(idleState);
            }
        }

        private void FaceTarget()
        {
            Vector3 direction = (movingToB ? pointB : pointA) - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            }
        }

        private void Play(string stateName)
        {
            if (animator != null &&
                animator.runtimeAnimatorController != null &&
                !string.IsNullOrEmpty(stateName))
            {
                animator.Play(stateName, 0, 0f);
            }
        }
    }
}
