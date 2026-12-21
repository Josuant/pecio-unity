// Pecio — la luz del estudio según la hora (main.js: applyDay): la lámpara principal cambia de color y fuerza, la luz
// ambiente sigue al cielo, el fondo se oscurece de noche y el farol de la barca se enciende. Lee DayClock.Light.
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.World
{
    public sealed class DayLightView : MonoBehaviour
    {
        [SerializeField] Light sun;
        [Tooltip("El farol de la barca: se enciende de noche.")]
        [SerializeField] Light lantern;
        [SerializeField] float lanternMax = 3f;
        [SerializeField] UnityEngine.Camera backgroundCamera;

        // lo que hay en la escena a la hora de empezar (0,36): de ahí se escala
        float sunBase; Color skyBase, equatorBase, groundBase, backgroundBase;
        double keyRef, skyRef;
        bool ready;

        void Start()
        {
            if (sun != null) sunBase = sun.intensity;
            skyBase = RenderSettings.ambientSkyColor; equatorBase = RenderSettings.ambientEquatorColor; groundBase = RenderSettings.ambientGroundColor;
            if (backgroundCamera != null) backgroundBase = backgroundCamera.backgroundColor;
            var start = DayClock.Sample(DayClock.StartClock);
            keyRef = start.KeyIntensity; skyRef = start.SkyIntensity;
            ready = true;
        }

        public void Apply(DayLight d)
        {
            if (!ready) return;
            if (sun != null)
            {
                sun.color = new Color((float)d.KeyR, (float)d.KeyG, (float)d.KeyB);
                sun.intensity = sunBase * (float)(d.KeyIntensity / keyRef);
            }
            float f = (float)(d.SkyIntensity / skyRef);
            var sky = new Color((float)d.SkyR, (float)d.SkyG, (float)d.SkyB);
            RenderSettings.ambientSkyColor = Color.Lerp(skyBase, sky * skyBase.maxColorComponent, 0.6f) * f;
            RenderSettings.ambientEquatorColor = equatorBase * f;
            RenderSettings.ambientGroundColor = groundBase * f;
            if (backgroundCamera != null) backgroundCamera.backgroundColor = backgroundBase * (float)d.Bright;
            if (lantern != null)
            {
                lantern.intensity = lanternMax * (float)d.Night;
                lantern.enabled = d.Night > 0.01;
            }
        }
    }
}
