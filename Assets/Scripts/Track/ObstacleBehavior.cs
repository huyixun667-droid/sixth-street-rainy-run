using UnityEngine;

namespace ZenlessRunner
{
    /// <summary>
    /// Categories of track obstacles and pickups; Stage 3 swaps visuals inside VisualRoot by kind.
    /// </summary>
    public enum ObstacleKind
    {
        LowBarrier,
        HighGate,
        FullBlocker,
        ParrySentinel,
        Collectible
    }

    /// <summary>
    /// Poolable obstacle/collectible unit with separate root collider and VisualRoot presentation.
    /// </summary>
    public class ObstacleBehavior : MonoBehaviour
    {
        public ObstacleKind kind = ObstacleKind.LowBarrier;
        public int laneIndex;
        public Transform visualRoot;
        public Renderer telegraphRenderer;
        public GameObject telegraphRing;

        public bool IsConsumed { get; private set; }
        public bool IsShattered { get; private set; }

        private Collider cachedCollider;
        private Vector3 defaultVisualLocalPos;
        private Quaternion defaultVisualLocalRot;
        private Vector3 defaultVisualLocalScale = Vector3.one;
        private bool defaultsCaptured;

        private bool isFlyingOut;
        private Vector3 shatterVelocity;
        private Vector3 shatterSpin;
        private float shatterElapsed;
        private float animPhase;
        private bool isHighlighted;

        private void Awake()
        {
            cachedCollider = GetComponent<Collider>();
            CaptureDefaults();
            animPhase = Random.Range(0f, Mathf.PI * 2f);
        }

        public void CaptureDefaults()
        {
            if (defaultsCaptured || visualRoot == null)
            {
                return;
            }

            defaultVisualLocalPos = visualRoot.localPosition;
            defaultVisualLocalRot = visualRoot.localRotation;
            defaultVisualLocalScale = visualRoot.localScale;
            defaultsCaptured = true;
        }

        /// <summary>
        /// Resets pooled state before a track segment recycles forward.
        /// </summary>
        public void ResetObstacle()
        {
            CaptureDefaults();
            IsConsumed = false;
            IsShattered = false;
            isFlyingOut = false;
            shatterElapsed = 0f;
            isHighlighted = false;

            if (cachedCollider == null)
            {
                cachedCollider = GetComponent<Collider>();
            }
            if (cachedCollider != null)
            {
                cachedCollider.enabled = true;
            }

            if (visualRoot != null)
            {
                visualRoot.gameObject.SetActive(true);
                visualRoot.localPosition = defaultVisualLocalPos;
                visualRoot.localRotation = defaultVisualLocalRot;
                visualRoot.localScale = defaultVisualLocalScale;
            }

            if (telegraphRing != null)
            {
                telegraphRing.SetActive(kind == ObstacleKind.ParrySentinel);
                telegraphRing.transform.localScale = Vector3.one;
            }
        }

        public void SetTelegraphHighlight(bool highlighted)
        {
            isHighlighted = highlighted;
            if (telegraphRing != null && !IsConsumed)
            {
                telegraphRing.SetActive(kind == ObstacleKind.ParrySentinel);
            }
        }

        /// <summary>
        /// Launches the visual shell spinning away on parry or impact while disabling collision immediately.
        /// </summary>
        public void Shatter(Vector3 launchVelocity)
        {
            if (IsConsumed)
            {
                return;
            }

            CaptureDefaults();
            IsConsumed = true;
            IsShattered = true;
            isFlyingOut = true;
            shatterVelocity = launchVelocity;
            shatterSpin = new Vector3(
                Random.Range(-540f, 540f),
                Random.Range(-540f, 540f),
                Random.Range(-540f, 540f));
            shatterElapsed = 0f;

            if (cachedCollider != null)
            {
                cachedCollider.enabled = false;
            }
            if (telegraphRing != null)
            {
                telegraphRing.SetActive(false);
            }
        }

        /// <summary>
        /// Collects and hides a pickup cleanly.
        /// </summary>
        public void ConsumeCollectible()
        {
            if (IsConsumed)
            {
                return;
            }

            IsConsumed = true;
            if (cachedCollider != null)
            {
                cachedCollider.enabled = false;
            }
            if (visualRoot != null)
            {
                visualRoot.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (visualRoot == null)
            {
                return;
            }

            if (isFlyingOut)
            {
                float dt = Time.unscaledDeltaTime;
                shatterElapsed += dt;
                shatterVelocity += Vector3.down * (26f * dt);
                visualRoot.position += shatterVelocity * dt;
                visualRoot.Rotate(shatterSpin * dt, Space.Self);
                float shrink = Mathf.Clamp01(1f - shatterElapsed / 0.65f);
                visualRoot.localScale = defaultVisualLocalScale * Mathf.Max(0.05f, shrink);

                if (shatterElapsed >= 0.65f)
                {
                    isFlyingOut = false;
                    visualRoot.gameObject.SetActive(false);
                }
                return;
            }

            if (IsConsumed)
            {
                return;
            }

            if (kind == ObstacleKind.Collectible)
            {
                visualRoot.Rotate(0f, 150f * Time.deltaTime, 0f, Space.Self);
                float bob = Mathf.Sin(Time.time * 4f + animPhase) * 0.14f;
                visualRoot.localPosition = defaultVisualLocalPos + new Vector3(0f, bob, 0f);
            }
            else if (kind == ObstacleKind.ParrySentinel && telegraphRing != null)
            {
                float speed = isHighlighted ? 14f : 5f;
                float baseScale = isHighlighted ? 1.45f : 1.0f;
                float pulse = baseScale + Mathf.Sin(Time.unscaledTime * speed + animPhase) * (isHighlighted ? 0.25f : 0.12f);
                telegraphRing.transform.localScale = new Vector3(pulse, pulse, 1f);
                telegraphRing.transform.Rotate(0f, 0f, (isHighlighted ? 220f : 70f) * Time.unscaledDeltaTime);
            }
        }
    }
}
