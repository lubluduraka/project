using UnityEngine;

namespace MistAndEcho.Rendering
{
    public sealed class CapeWeather : MonoBehaviour
    {
        [SerializeField] Transform traveller;
        [SerializeField] ParticleSystem drizzle;
        [SerializeField] Light beacon;
        [SerializeField] Renderer beaconMist;
        [SerializeField] Renderer[] sea, pier;
        [SerializeField] float clearDensity;

        MaterialPropertyBlock properties;
        float overcastDensity, rainRate, beaconPower;
        float lastDawn = -1, lastPower = -1;

        void Awake()
        {
            properties = new MaterialPropertyBlock();
            overcastDensity = RenderSettings.fogDensity;
            rainRate = drizzle.emission.rateOverTime.constant;
            beaconPower = beacon.intensity;
        }

        void LateUpdate()
        {
            // Drops already in flight stay in world space when the player turns.
            if (traveller) drizzle.transform.position = traveller.position + new Vector3(1.4f, 9, 0);
            float power = beacon.isActiveAndEnabled ? beacon.intensity : 0;
            if (lastPower != power)
            {
                lastPower = power;
                properties.Clear();
                properties.SetFloat("_Intensity", Mathf.InverseLerp(0, beaconPower, power));
                beaconMist.SetPropertyBlock(properties);
            }

            // Use the same eased transition as the story, including instant mood changes.
            float dawn = Mathf.InverseLerp(overcastDensity, clearDensity, RenderSettings.fogDensity);
            if (lastDawn == dawn) return;
            lastDawn = dawn;
            var emission = drizzle.emission;
            emission.rateOverTime = rainRate * (1 - dawn);
            WetSurfaces(sea, new Color32(72, 82, 91, 255), dawn, 1);
            // Each pier section alternates two plank slots; leave the ironwork alone.
            WetSurfaces(pier, new Color32(79, 74, 69, 255), dawn, 2);
        }

        void WetSurfaces(Renderer[] surfaces, Color clear, float dawn, int slots)
        {
            foreach (var surface in surfaces)
            {
                var material = surface.sharedMaterial;
                properties.Clear();
                properties.SetColor("_BaseColor", Color.Lerp(material.GetColor("_BaseColor"), clear, dawn));
                properties.SetFloat("_Rain", material.GetFloat("_Rain") * (1 - dawn));
                for (int i = 0; i < slots; i++) surface.SetPropertyBlock(dawn > 0 ? properties : null, i);
            }
        }
    }
}
