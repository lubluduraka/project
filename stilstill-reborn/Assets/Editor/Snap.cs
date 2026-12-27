using System.IO;
using UnityEditor;
using UnityEngine;

// Кадр из произвольной точки без входа в Play Mode. Нужен сборщикам, чтобы смотреть на свою работу.
public static class Snap
{
    public static string At(string name, Vector3 eye, Vector3 at, float fov = 55, bool film = false, int w = 1280, int h = 720)
    {
        var owner = new GameObject("Snap") { hideFlags = HideFlags.HideAndDontSave };
        var camera = owner.AddComponent<Camera>();
        try
        {
            if (Camera.main) camera.CopyFrom(Camera.main);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            camera.fieldOfView = fov;
            camera.nearClipPlane = .03f;
            var rt = RenderTexture.GetTemporary(w, h, 24);
            camera.targetTexture = rt;
            camera.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = old;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Directory.CreateDirectory("Logs/Director/snap");
            string path = "Logs/Director/snap/" + name + ".png";
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            return path;
        }
        finally { Object.DestroyImmediate(owner); }
    }
}
