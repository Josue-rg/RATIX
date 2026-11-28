using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RATIX
{
    /// <summary>
    /// Chip de calidad gráfica (BAJO / MEDIO / ALTO / ULTRA). Igual que el selector
    /// de idioma: guarda un valor pendiente y, en Ajustes, se aplica al confirmar.
    /// En el menú de pausa del mapa se aplica al instante.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class QualityChip : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        [Tooltip("Si está activo, cada clic aplica el nivel al momento (menú de pausa).")]
        [SerializeField] private bool applyImmediately;

        /// <summary>Nivel elegido, pendiente de aplicar con APPLY.</summary>
        public GraphicsTier Pending { get; private set; } = GraphicsQuality.DefaultTier;

        public event Action<GraphicsTier> PendingChanged;

        private void Awake()
        {
            if (label == null)
            {
                var t = transform.Find("Label");
                if (t != null) label = t.GetComponent<TMP_Text>();
            }

            // El chip manda sobre el texto: si el label venía con TextLocalizer
            // (fila de Calidad del lobby), se retira para que no lo pise.
            if (label != null)
            {
                var localizer = label.GetComponent<TextLocalizer>();
                if (localizer != null) Destroy(localizer);
            }
        }

        private void Start()
        {
            var button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveListener(Toggle);
                button.onClick.AddListener(Toggle);
            }

            ResetPending();
        }

        private void OnEnable()
        {
            L.LanguageChanged += Refresh;
            ResetPending();
        }

        private void OnDisable()
        {
            L.LanguageChanged -= Refresh;
        }

        /// <summary>Vuelve al nivel aplicado actualmente.</summary>
        public void ResetPending()
        {
            Pending = GraphicsQuality.Current;
            Refresh();
        }

        public void Toggle()
        {
            int count = GraphicsQuality.TierCount;
            Pending = (GraphicsTier)(((int)Pending + 1) % count);
            Refresh();
            PendingChanged?.Invoke(Pending);

            if (applyImmediately) Apply();
        }

        /// <summary>Aplica el valor pendiente (lo llama el APPLY de Ajustes).</summary>
        public void Apply()
        {
            GraphicsQuality.Set(Pending);
            Refresh();
        }

        private void Refresh()
        {
            if (label == null) return;
            label.text = GraphicsQuality.Label(Pending);
        }
    }
}
