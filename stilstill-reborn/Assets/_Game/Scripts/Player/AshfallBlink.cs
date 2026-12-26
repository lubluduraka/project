using UnityEngine;

namespace MistAndEcho.Player
{
    // The eyelids share Daniel's atlas and UVs. No runtime mesh or material duplication.
    [DisallowMultipleComponent]
    public sealed class AshfallBlink : MonoBehaviour
    {
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        SkinnedMeshRenderer skin;
        MaterialPropertyBlock properties;
        Texture openEyes, closedEyes;
        float next;
        bool closed;

        void Awake()
        {
            foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mat = renderer.sharedMaterial;
                if (!mat || !mat.mainTexture || mat.mainTexture.name != "Ashfall") continue;
                skin = renderer;
                openEyes = mat.mainTexture;
                break;
            }
            closedEyes = Resources.Load<Texture2D>("Daniel/Blink");
            if (!skin || !closedEyes) { enabled = false; return; }
            properties = new MaterialPropertyBlock();
            next = Time.time + 2.8f;
        }

        void LateUpdate()
        {
            if (Time.time < next || Time.timeScale == 0) return;
            SetLids(!closed);
            next = Time.time + (closed ? .125f : Random.Range(2.7f, 6.1f));
        }

        void OnDisable()
        {
            if (closed && skin) SetLids(false);
        }

        void SetLids(bool shut)
        {
            skin.GetPropertyBlock(properties);
            properties.SetTexture(MainTex, shut ? closedEyes : openEyes);
            skin.SetPropertyBlock(properties);
            closed = shut;
        }
    }
}
