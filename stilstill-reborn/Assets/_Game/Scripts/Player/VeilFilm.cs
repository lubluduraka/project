using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Player
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class VeilFilm : MonoBehaviour
    {
        public Material film;
        public bool Reading { get; set; }

        private Material runtimeFilm;
        private float baseRows = 900f;
        private float baseAmount = 0.374f;
        private float baseDusk = 0.84f;
        private float lastEchoBlend;
        private float lastDuskFactor;
        private bool hasBase;

        private Material ActiveFilm
        {
            get
            {
                if (!Application.isPlaying) return film;
                if (!runtimeFilm && film)
                {
                    runtimeFilm = new Material(film);
                    if (!hasBase)
                    {
                        baseRows = runtimeFilm.GetFloat("_Rows");
                        baseAmount = runtimeFilm.GetFloat("_Amount");
                        baseDusk = runtimeFilm.GetFloat("_Dusk");
                        hasBase = true;
                    }
                }
                return runtimeFilm ? runtimeFilm : film;
            }
        }

        public void SetEffects(float echoBlend, float duskFactor)
        {
            lastEchoBlend = echoBlend;
            lastDuskFactor = duskFactor;
            ApplyCurrentFilmSettings();
        }

        private void ApplyCurrentFilmSettings()
        {
            if (!Application.isPlaying) return;
            var mat = ActiveFilm;
            if (!mat) return;
            bool pix = SettingsManager.Current.pixelationEnabled;
            mat.SetFloat("_Rows", pix ? baseRows : 4320f);
            mat.SetFloat("_Amount", pix
                ? Mathf.Lerp(baseAmount, Mathf.Clamp01(baseAmount + 0.34f), lastEchoBlend)
                : Mathf.Lerp(0f, 0.22f, lastEchoBlend));
            mat.SetFloat("_Dusk", Mathf.Lerp(baseDusk, 1f, lastDuskFactor));
        }

        private void HandleSettingsChanged(GameSettingsData _) => ApplyCurrentFilmSettings();
        private void HandlePixelationToggled(bool _) => ApplyCurrentFilmSettings();

        void OnEnable()
        {
            GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
            if (Application.isPlaying)
            {
                SettingsManager.SettingsChanged += HandleSettingsChanged;
                SettingsManager.PixelationToggled += HandlePixelationToggled;
                if (film && !runtimeFilm) _ = ActiveFilm;
                ApplyCurrentFilmSettings();
            }
        }

        void OnDisable()
        {
            if (Application.isPlaying)
            {
                SettingsManager.SettingsChanged -= HandleSettingsChanged;
                SettingsManager.PixelationToggled -= HandlePixelationToggled;
            }
        }

        void OnDestroy()
        {
            if (runtimeFilm) Destroy(runtimeFilm);
        }

        // Интерфейс рисуется после камеры и сохраняет исходное разрешение.
        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Reading)
            {
                var soft = RenderTexture.GetTemporary(Mathf.Max(1, source.width / 9), Mathf.Max(1, source.height / 9), 0, source.format);
                soft.filterMode = FilterMode.Bilinear;
                try
                {
                    Graphics.Blit(source, soft);
                    Graphics.Blit(soft, destination);
                }
                finally { RenderTexture.ReleaseTemporary(soft); }
                return;
            }
            var active = ActiveFilm;
            if (active && active.shader.isSupported) Graphics.Blit(source, destination, active);
            else Graphics.Blit(source, destination);
        }
    }
}
