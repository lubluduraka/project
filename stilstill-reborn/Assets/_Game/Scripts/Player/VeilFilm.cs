using UnityEngine;

namespace MistAndEcho.Player
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class VeilFilm : MonoBehaviour
    {
        public Material film;
        public bool Reading { get; set; }

        private Material runtimeFilm;
        private float baseAmount = 0.374f;
        private float baseDusk = 0.84f;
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
            if (!Application.isPlaying) return;
            var mat = ActiveFilm;
            if (!mat) return;
            mat.SetFloat("_Amount", Mathf.Lerp(baseAmount, Mathf.Clamp01(baseAmount + 0.34f), echoBlend));
            mat.SetFloat("_Dusk", Mathf.Lerp(baseDusk, 1f, duskFactor));
        }

        void OnEnable()
        {
            GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
            if (Application.isPlaying && film && !runtimeFilm) _ = ActiveFilm;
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
