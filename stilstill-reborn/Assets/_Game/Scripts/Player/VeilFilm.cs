using UnityEngine;

namespace MistAndEcho.Player
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class VeilFilm : MonoBehaviour
    {
        public Material film;

        void OnEnable() => GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;

        // Интерфейс рисуется после камеры и сохраняет исходное разрешение.
        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (film && film.shader.isSupported) Graphics.Blit(source, destination, film);
            else Graphics.Blit(source, destination);
        }
    }
}
