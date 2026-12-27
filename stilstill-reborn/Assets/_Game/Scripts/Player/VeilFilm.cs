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
        private float echoStart;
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
            if (echoBlend > 0f && lastEchoBlend <= 0f) echoStart = Time.time;
            lastEchoBlend = Mathf.Clamp01(echoBlend);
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
            mat.SetFloat("_Amount", lastEchoBlend * (pix ? Mathf.Min(.56f, baseAmount) : .22f));
            mat.SetFloat("_Dusk", Mathf.Max(0, Mathf.LerpUnclamped(baseDusk * .57f, .72f, lastDuskFactor)));
            mat.SetFloat("_Echo", lastEchoBlend);
            mat.SetFloat("_EchoStart", echoStart);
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

        // Halve and double back in bilinear steps: a soft lens instead of big square pixels.
        static void Soften(RenderTexture source, RenderTexture destination, int steps)
        {
            var chain = new RenderTexture[steps];
            RenderTexture from = source;
            for (int i = 0; i < steps; i++)
            {
                chain[i] = RenderTexture.GetTemporary(Mathf.Max(1, from.width / 2), Mathf.Max(1, from.height / 2), 0, source.format);
                chain[i].filterMode = FilterMode.Bilinear;
                chain[i].wrapMode = TextureWrapMode.Clamp;
                Graphics.Blit(from, chain[i]);
                from = chain[i];
            }
            for (int i = steps - 2; i >= 0; i--) Graphics.Blit(chain[i + 1], chain[i]);
            Graphics.Blit(chain[0], destination);
            foreach (var step in chain) RenderTexture.ReleaseTemporary(step);
        }

        // Интерфейс рисуется после камеры и сохраняет исходное разрешение.
        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Reading || (Application.isPlaying && MainMenuSession.IsMenuBlockingGameplay))
            {
                Soften(source, destination, Reading ? 4 : 2);
                return;
            }
            var active = ActiveFilm;
            if (active && active.shader.isSupported) Graphics.Blit(source, destination, active);
            else Graphics.Blit(source, destination);
        }
    }
}
