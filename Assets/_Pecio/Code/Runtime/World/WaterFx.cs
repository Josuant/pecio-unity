// Pecio — los valores que comparten los sombreadores del agua (fx.js: U, setClip, applyDay): el tiempo de las olas,
// la luz del día (cáusticas, noche, brillo, color de lo hondo y del sol), el corte de la vitrina y la textura de
// alturas del fondo, todo como valores globales que leen Pecio/Ground, Pecio/Water y Pecio/WaterWall.
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.World
{
    public static class WaterFx
    {
        static readonly int ClipId = Shader.PropertyToID("_PecioClip"), TimeId = Shader.PropertyToID("_PecioTime"),
            CausId = Shader.PropertyToID("_PecioCaus"), NightId = Shader.PropertyToID("_PecioNight"),
            BrightId = Shader.PropertyToID("_PecioBright"), DeepId = Shader.PropertyToID("_PecioDeep"),
            SunId = Shader.PropertyToID("_PecioSunCol"), HeightId = Shader.PropertyToID("_PecioHeight"),
            WakeId = Shader.PropertyToID("_PecioWake");

        static readonly Vector4[] wake = new Vector4[Wake.Count];

        /// <summary>DEEP_BASE de fx.js (lineal): el color de lo hondo a pleno día.</summary>
        public static readonly Color DeepBase = new Color(0.002f, 0.045f, 0.06f); // más verde azulado que el de fx.js (las referencias)

        /// <summary>Cuánto se ve de lado a lado: la mitad del bloque del diorama.</summary>
        public const float Half = Geography.Half;

        /// <summary>La textura de alturas del fondo (241×241, un píxel por metro), para la espuma y lo hondo del agua.</summary>
        public static void SetHeight(Texture tex) => Shader.SetGlobalTexture(HeightId, tex);

        /// <summary>Cada fotograma: tiempo de las olas, luz del día y centro de la vitrina (coordenadas del prototipo).</summary>
        public static void Apply(double t, DayLight d, double cenX, double cenZ, bool clip)
        {
            Shader.SetGlobalFloat(TimeId, (float)t);
            Shader.SetGlobalFloat(CausId, (float)d.Caustics);
            Shader.SetGlobalFloat(NightId, (float)d.Night);
            Shader.SetGlobalFloat(BrightId, (float)d.Bright);
            Shader.SetGlobalVector(DeepId, DeepBase * (float)d.Bright);
            Shader.SetGlobalVector(SunId, new Color((float)d.KeyR, (float)d.KeyG, (float)d.KeyB).linear);
            var c = ProtoSpace.ToUnity(cenX, 0, cenZ);
            Shader.SetGlobalVector(ClipId, new Vector4(c.x, c.z, Half, clip ? 1 : 0));
        }
    
        /// <summary>Cada fotograma: las ondas de la barca (x, z del prototipo, cuándo nacieron y su fuerza) para Pecio/Water.</summary>
        public static void SetWake(Wake w)
        {
            for (int i = 0; i < Wake.Count; i++) wake[i] = new Vector4((float)w.X[i], (float)w.Z[i], (float)w.Born[i], (float)w.Power[i]);
            Shader.SetGlobalVectorArray(WakeId, wake);
        }
    }
}
