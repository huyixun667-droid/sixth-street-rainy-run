using UnityEngine;

namespace ZenlessRunner
{
    /// <summary>
    /// Pooled particle VFX layer providing ZZZ-inspired hover sparks, peripheral speed lines,
    /// unscaled-time parry shatter bursts, pickup pops, and landing/damage bursts.
    /// </summary>
    public class RunnerVfxController : MonoBehaviour
    {
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform cameraTransform;

        private ParticleSystem hoverTrailSystem;
        private ParticleSystem speedLinesSystem;
        private ParticleSystem parryBurstSystem;
        private ParticleSystem pickupBurstSystem;
        private ParticleSystem impactBurstSystem;

        private Material particleMaterial;
        private Texture2D softGlowTexture;

        private static readonly Color CyanNeon = new Color(0f, 0.94f, 1f, 1f);
        private static readonly Color AcidYellow = new Color(0.85f, 1f, 0f, 1f);
        private static readonly Color ParryGold = new Color(1f, 0.90f, 0.05f, 1f);
        private static readonly Color MagentaNeon = new Color(1f, 0.165f, 0.427f, 1f);

        public int SystemCount => 5;

        public int ActiveParticleCount
        {
            get
            {
                int total = 0;
                if (hoverTrailSystem != null) total += hoverTrailSystem.particleCount;
                if (speedLinesSystem != null) total += speedLinesSystem.particleCount;
                if (parryBurstSystem != null) total += parryBurstSystem.particleCount;
                if (pickupBurstSystem != null) total += pickupBurstSystem.particleCount;
                if (impactBurstSystem != null) total += impactBurstSystem.particleCount;
                return total;
            }
        }

        public void ConfigureReferences(Transform player, Transform cam)
        {
            playerTransform = player;
            cameraTransform = cam;
        }

        private void Awake()
        {
            if (playerTransform == null)
            {
                var p = FindAnyObjectByType<PlayerRunnerController>();
                if (p != null) playerTransform = p.transform;
            }

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            CreateParticleMaterial();
            BuildPooledSystems();
        }

        private void OnDestroy()
        {
            if (particleMaterial != null) Destroy(particleMaterial);
            if (softGlowTexture != null) Destroy(softGlowTexture);
        }

        private void Update()
        {
            var gm = GameLoopManager.Instance;
            bool running = gm != null && gm.State == RunState.Running;

            if (hoverTrailSystem != null)
            {
                var em = hoverTrailSystem.emission;
                em.enabled = running;
                if (running)
                {
                    float speedRatio = Mathf.InverseLerp(16f, 36f, gm.CurrentSpeed);
                    em.rateOverTime = Mathf.Lerp(26f, 55f, speedRatio);
                }
            }

            if (speedLinesSystem != null)
            {
                var em = speedLinesSystem.emission;
                em.enabled = running;
                if (running)
                {
                    float speedRatio = Mathf.InverseLerp(16f, 36f, gm.CurrentSpeed);
                    em.rateOverTime = Mathf.Lerp(18f, 75f, speedRatio);
                }
            }
        }

        public void PlayParryBurst(Vector3 worldPos)
        {
            if (parryBurstSystem == null) return;
            parryBurstSystem.transform.position = worldPos + Vector3.up * 0.9f;
            parryBurstSystem.Emit(42);
        }

        public void PlayPickupBurst(Vector3 worldPos)
        {
            if (pickupBurstSystem == null) return;
            pickupBurstSystem.transform.position = worldPos + Vector3.up * 0.9f;
            pickupBurstSystem.Emit(12);
        }

        public void PlayLandingPuff(Vector3 worldPos)
        {
            if (impactBurstSystem == null) return;
            impactBurstSystem.transform.position = worldPos + Vector3.up * 0.15f;
            var main = impactBurstSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(CyanNeon, Color.white);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            impactBurstSystem.Emit(8);
        }

        public void PlayDamageBurst(Vector3 worldPos)
        {
            if (impactBurstSystem == null) return;
            impactBurstSystem.transform.position = worldPos + Vector3.up * 0.9f;
            var main = impactBurstSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(MagentaNeon, new Color(1f, 0.42f, 0.1f, 1f));
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 11f);
            impactBurstSystem.Emit(24);
        }

        public void PulseSpeedLines()
        {
            if (speedLinesSystem == null) return;
            speedLinesSystem.Emit(26);
        }

        private void CreateParticleMaterial()
        {
            softGlowTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 15.5f) / 15.5f;
                    float dy = (y - 15.5f) / 15.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha *= alpha;
                    softGlowTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            softGlowTexture.Apply();

            Shader spriteShader = Shader.Find("Sprites/Default");
            particleMaterial = new Material(spriteShader);
            particleMaterial.mainTexture = softGlowTexture;
        }

        private void BuildPooledSystems()
        {
            hoverTrailSystem = CreateHoverTrail();
            speedLinesSystem = CreateSpeedLines();
            parryBurstSystem = CreateBurstSystem("VFX_ParryBurst", ParryGold, CyanNeon, 0.48f, 0.28f, 13f, true);
            pickupBurstSystem = CreateBurstSystem("VFX_PickupBurst", CyanNeon, AcidYellow, 0.35f, 0.20f, 5f, false);
            impactBurstSystem = CreateBurstSystem("VFX_ImpactBurst", MagentaNeon, AcidYellow, 0.42f, 0.24f, 8f, true);
        }

        private ParticleSystem CreateHoverTrail()
        {
            var go = new GameObject("VFX_HoverTrail");
            if (playerTransform != null)
            {
                go.transform.SetParent(playerTransform, false);
                go.transform.localPosition = new Vector3(0f, 0.14f, -0.52f);
            }
            else
            {
                go.transform.SetParent(transform, false);
            }

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.startColor = new ParticleSystem.MinMaxGradient(CyanNeon, AcidYellow);
            main.maxParticles = 120;

            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = 28f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.45f, 0.08f, 0.15f);

            ApplyShrinkAndFade(ps);
            ConfigureRenderer(ps, ParticleSystemRenderMode.Billboard, 1f);
            return ps;
        }

        private ParticleSystem CreateSpeedLines()
        {
            var go = new GameObject("VFX_SpeedLines");
            Transform parent = cameraTransform != null ? cameraTransform : transform;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, 16f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.startLifetime = 0.34f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(34f, 46f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0f, 0.94f, 1f, 0.65f),
                new Color(0.85f, 1f, 0f, 0.55f));
            main.maxParticles = 160;

            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = 24f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Donut;
            shape.radius = 6.5f;
            shape.donutRadius = 1.4f;

            ApplyShrinkAndFade(ps);
            ConfigureRenderer(ps, ParticleSystemRenderMode.Stretch, 6.5f);
            return ps;
        }

        private ParticleSystem CreateBurstSystem(
            string name,
            Color colorA,
            Color colorB,
            float lifetime,
            float size,
            float speed,
            bool unscaled)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.useUnscaledTime = unscaled;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.gravityModifier = 0.85f;
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.maxParticles = 128;

            var em = ps.emission;
            em.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            ApplyShrinkAndFade(ps);
            ConfigureRenderer(ps, ParticleSystemRenderMode.Stretch, 2.2f);
            return ps;
        }

        private static void ApplyShrinkAndFade(ParticleSystem ps)
        {
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
        }

        private void ConfigureRenderer(ParticleSystem ps, ParticleSystemRenderMode mode, float lengthScale)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMaterial;
            r.renderMode = mode;
            r.lengthScale = lengthScale;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
