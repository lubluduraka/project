using UnityEngine;

namespace MistAndEcho.Player
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class VeilFilm : MonoBehaviour
    {
        public Material film;
        public bool Reading { get; set; }

        void OnEnable() => GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;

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
            if (film && film.shader.isSupported) Graphics.Blit(source, destination, film);
            else Graphics.Blit(source, destination);
        }
    }
}
