using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RATIX
{
    /// <summary>Nivel de calidad gráfica del juego.</summary>
    public enum GraphicsTier
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    /// <summary>
    /// Calidad gráfica global (Bajo / Medio / Alto / Ultra). Guarda la elección en
    /// PlayerPrefs y la aplica al pipeline URP, a QualitySettings y a los grupos de
    /// detalle de cada mapa. El valor por defecto es <see cref="GraphicsTier.Low"/>.
    ///
    /// Todo se puede tocar desde el Inspector: los ajustes de cada nivel viven en
    /// <see cref="TierSettings"/> y no hay valores escritos en mitad de la lógica.
    /// </summary>
    public static class GraphicsQuality
    {
        public const string PrefKey = "ratix.graphics.quality";
        public const GraphicsTier DefaultTier = GraphicsTier.Low;

        /// <summary>Ajustes de un nivel. Se aplican al URP asset y a QualitySettings.</summary>
        [Serializable]
        public struct TierSettings
        {
            public float renderScale;
            public int msaa;
            public bool hdr;
            public float shadowDistance;
            public int shadowCascades;
            public int mainLightShadowResolution;
            public bool softShadows;
            public bool additionalLightShadows;
            public int additionalLightsPerObject;
            public LightRenderingMode additionalLightsMode;
            public int pixelLightCount;
            public int antiAliasing;
            public float lodBias;
            public int textureMipmapLimit;
            public int anisotropicTextures;
            public int reflectionProbes;
            public float shadowDepthBias;
            public float shadowNormalBias;
        }

        private static readonly TierSettings[] Tiers =
        {
            // Low: pensado para que corra en cualquier portátil y en WebGL.
            new TierSettings
            {
                renderScale = 0.8f,
                msaa = 1,
                hdr = false,
                shadowDistance = 25f,
                shadowCascades = 1,
                mainLightShadowResolution = 512,
                softShadows = false,
                additionalLightShadows = false,
                additionalLightsPerObject = 0,
                additionalLightsMode = LightRenderingMode.PerVertex,
                pixelLightCount = 1,
                antiAliasing = 0,
                lodBias = 0.8f,
                textureMipmapLimit = 1,
                anisotropicTextures = 0,
                reflectionProbes = 0,
                shadowDepthBias = 0.2f,
                shadowNormalBias = 0.7f
            },
            // Medium.
            new TierSettings
            {
                renderScale = 1f,
                msaa = 2,
                hdr = true,
                shadowDistance = 42f,
                shadowCascades = 2,
                mainLightShadowResolution = 1024,
                softShadows = true,
                additionalLightShadows = false,
                additionalLightsPerObject = 2,
                additionalLightsMode = LightRenderingMode.PerPixel,
                pixelLightCount = 2,
                antiAliasing = 2,
                lodBias = 1.2f,
                textureMipmapLimit = 0,
                anisotropicTextures = 1,
                reflectionProbes = 1,
                shadowDepthBias = 0.15f,
                shadowNormalBias = 0.6f
            },
            // High.
            new TierSettings
            {
                renderScale = 1f,
                msaa = 4,
                hdr = true,
                shadowDistance = 65f,
                shadowCascades = 4,
                mainLightShadowResolution = 2048,
                softShadows = true,
                additionalLightShadows = true,
                additionalLightsPerObject = 4,
                additionalLightsMode = LightRenderingMode.PerPixel,
                pixelLightCount = 3,
                antiAliasing = 4,
                lodBias = 1.8f,
                textureMipmapLimit = 0,
                anisotropicTextures = 2,
                reflectionProbes = 1,
                shadowDepthBias = 0.12f,
                shadowNormalBias = 0.5f
            },
            // Ultra.
            new TierSettings
            {
                renderScale = 1f,
                msaa = 8,
                hdr = true,
                shadowDistance = 95f,
                shadowCascades = 4,
                mainLightShadowResolution = 4096,
                softShadows = true,
                additionalLightShadows = true,
                additionalLightsPerObject = 6,
                additionalLightsMode = LightRenderingMode.PerPixel,
                pixelLightCount = 4,
                antiAliasing = 8,
                lodBias = 2.5f,
                textureMipmapLimit = 0,
                anisotropicTextures = 2,
                reflectionProbes = 1,
                shadowDepthBias = 0.1f,
                shadowNormalBias = 0.45f
            }
        };

        private static readonly List<QualityDetail> Details = new List<QualityDetail>();
        private static bool ready;

        public static GraphicsTier Current { get; private set; } = DefaultTier;
        public static int TierCount => Tiers.Length;

        /// <summary>Se dispara al cambiar de nivel (después de aplicar los ajustes).</summary>
        public static event Action<GraphicsTier> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (ready) return;

            int saved = PlayerPrefs.GetInt(PrefKey, (int)DefaultTier);
            if (saved < 0 || saved >= Tiers.Length) saved = (int)DefaultTier;

            Current = (GraphicsTier)saved;
            ready = true;
            Apply();
        }

        /// <summary>Cambia y guarda el nivel. Si es el mismo, no hace nada.</summary>
        public static void Set(GraphicsTier tier)
        {
            if (!ready) Boot();
            if (tier == Current)
            {
                Apply();
                return;
            }

            Current = tier;
            PlayerPrefs.SetInt(PrefKey, (int)tier);
            PlayerPrefs.Save();
            Apply();
            Changed?.Invoke(tier);
        }

        /// <summary>Texto localizado del nivel (LOW / BAJO…).</summary>
        public static string Label(GraphicsTier tier)
        {
            string key = "quality." + tier.ToString().ToLowerInvariant();
            return L.Get(key, tier.ToString());
        }

        /// <summary>Aplica el nivel actual al pipeline, a Unity y a los mapas.</summary>
        public static void Apply()
        {
            var settings = Tiers[Mathf.Clamp((int)Current, 0, Tiers.Length - 1)];
            ApplyPipeline(settings);
            ApplyUnityQuality(settings);
            ApplySceneDetail(Current);
        }

        private static void ApplyPipeline(TierSettings settings)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;

            urp.renderScale = settings.renderScale;
            urp.msaaSampleCount = settings.msaa;
            urp.supportsHDR = settings.hdr;
            urp.shadowDistance = settings.shadowDistance;
            urp.shadowCascadeCount = settings.shadowCascades;
            urp.mainLightShadowmapResolution = settings.mainLightShadowResolution;
            urp.maxAdditionalLightsCount = settings.additionalLightsPerObject;
            urp.shadowDepthBias = settings.shadowDepthBias;
            urp.shadowNormalBias = settings.shadowNormalBias;
            urp.useSRPBatcher = true;
        }

        private static void ApplyUnityQuality(TierSettings settings)
        {
            QualitySettings.pixelLightCount = settings.pixelLightCount;
            QualitySettings.antiAliasing = settings.antiAliasing;
            QualitySettings.shadowDistance = settings.shadowDistance;
            QualitySettings.shadowCascades = settings.shadowCascades;
            QualitySettings.lodBias = settings.lodBias;

            // Sombras: Bajo solo duras; de Medio en adelante, suaves.
            QualitySettings.shadows = Current == GraphicsTier.Low ? UnityEngine.ShadowQuality.HardOnly : UnityEngine.ShadowQuality.All;
            QualitySettings.shadowResolution = Current == GraphicsTier.Low
                ? UnityEngine.ShadowResolution.Low
                : Current == GraphicsTier.Medium
                    ? UnityEngine.ShadowResolution.Medium
                    : Current == GraphicsTier.High
                        ? UnityEngine.ShadowResolution.High
                        : UnityEngine.ShadowResolution.VeryHigh;

            QualitySettings.globalTextureMipmapLimit = settings.textureMipmapLimit;
            QualitySettings.anisotropicFiltering = settings.anisotropicTextures <= 0
                ? AnisotropicFiltering.Disable
                : settings.anisotropicTextures == 1
                    ? AnisotropicFiltering.Enable
                    : AnisotropicFiltering.ForceEnable;
            QualitySettings.realtimeReflectionProbes = settings.reflectionProbes > 0;

            // Evita que el juego se coma la batería en el lobby: 60 fps por defecto.
            Application.targetFrameRate = Current == GraphicsTier.Low ? 60 : 120;
        }

        private static void ApplySceneDetail(GraphicsTier tier)
        {
            for (int i = Details.Count - 1; i >= 0; i--)
            {
                var detail = Details[i];
                if (detail == null)
                {
                    Details.RemoveAt(i);
                    continue;
                }

                detail.Apply(tier);
            }
        }

        internal static void Register(QualityDetail detail)
        {
            if (detail == null || Details.Contains(detail)) return;
            Details.Add(detail);
            detail.Apply(Current);
        }

        internal static void Unregister(QualityDetail detail)
        {
            Details.Remove(detail);
        }
    }

    /// <summary>
    /// Marca un grupo de detalle del mapa y lo enciende o apaga según el nivel.
    /// El componente se queda en un objeto siempre activo: lo que apaga son sus
    /// renderers, colliders, luces y partículas, no el propio GameObject, para no
    /// perder el registro al cambiar de nivel.
    /// </summary>
    [DisallowMultipleComponent]
    public class QualityDetail : MonoBehaviour
    {
        [Tooltip("Nivel mínimo en el que este detalle se ve.")]
        [SerializeField] private GraphicsTier minimum = GraphicsTier.High;

        [Tooltip("Detalles que cuestan poco pueden quedar activos también en Bajo.")]
        [SerializeField] private bool hideBelowMinimum = true;

        private Renderer[] renderers;
        private Collider[] colliders;
        private Light[] lights;
        private ParticleSystem[] particles;
        private bool cached;

        public GraphicsTier Minimum => minimum;

        /// <summary>Lo usa la herramienta de editor al montar el mapa.</summary>
        public void Configure(GraphicsTier minimumTier)
        {
            minimum = minimumTier;
        }

        private void Awake()
        {
            Cache();
            GraphicsQuality.Register(this);
        }

        private void OnEnable()
        {
            GraphicsQuality.Register(this);
        }

        private void OnDisable()
        {
            GraphicsQuality.Unregister(this);
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            lights = GetComponentsInChildren<Light>(true);
            particles = GetComponentsInChildren<ParticleSystem>(true);
        }

        public void Apply(GraphicsTier tier)
        {
            Cache();

            bool on = !hideBelowMinimum || (int)tier >= (int)minimum;

            foreach (var renderer in renderers)
                if (renderer != null) renderer.enabled = on;

            foreach (var collider in colliders)
                if (collider != null) collider.enabled = on;

            foreach (var light in lights)
                if (light != null) light.enabled = on;

            foreach (var system in particles)
            {
                if (system == null) continue;
                if (on && !system.isPlaying) system.Play();
                else if (!on && system.isPlaying) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
