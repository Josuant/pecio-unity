// Pecio — los valores del postproceso del estudio para esta cámara (main.js: post.blur y post.fin). Sin este
// componente, StudioPostFeature no toca la cámara (la Lonja y el editor quedan como estaban).
using Pecio.Camera.Logic;
using UnityEngine;

namespace Pecio.Camera
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public sealed class StudioPost : MonoBehaviour
    {
        public const string ShaderName = "Hidden/Pecio/StudioPost";

        [Tooltip("Centro de la franja nítida (0 abajo, 1 arriba).")]
        [Range(0, 1)] public float focus = 0.5f;
        [Tooltip("Media altura de la franja nítida, en fracción de la pantalla.")]
        public float band = 0.13f;
        [Tooltip("Radio máximo del desenfoque, en píxeles a densidad 1.")]
        public float maxBlur = 7f;
        public float exposure = 1f;
        public float vignette = 0.9f;
        public float grain = 0.022f;
        [Tooltip("Fuerza de la gradación de color del estilo anime (verde hacia turquesa, sombras azules). 0 = la del prototipo.")]
        [Range(0, 1)] public float grade = 1f;

        static readonly int TiltId = Shader.PropertyToID("_PecioTilt");
        static readonly int FinalId = Shader.PropertyToID("_PecioFinal");
        static readonly int GradeId = Shader.PropertyToID("_PecioGrade");

        /// <summary>La densidad de píxeles del navegador (devicePixelRatio, que el prototipo corta en 1,75).</summary>
        public static float PixelRatio => Screen.dpi > 0 ? Mathf.Clamp(Screen.dpi / 96f, 1f, 1.75f) : 1f;

        /// <summary>Cada fotograma: el desenfoque sigue a la elevación (y al modo foto) y la exposición a la hora.</summary>
        public void Apply(CameraSim cam, double bright)
        {
            maxBlur = (float)cam.TiltBlur;
            band = (float)cam.TiltBand;
            exposure = (float)CameraSim.Exposure(bright);
        }

        internal void Write(Material m)
        {
            m.SetVector(TiltId, new Vector4(focus, band, maxBlur * PixelRatio, 0));
            m.SetVector(FinalId, new Vector4(exposure, vignette, grain, Time.unscaledTime));
            m.SetVector(GradeId, new Vector4(grade, 0, 0, 0));
        }
    }
}
