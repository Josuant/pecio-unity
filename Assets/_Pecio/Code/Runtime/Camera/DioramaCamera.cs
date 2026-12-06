// Pecio — aplica CameraSim a la cámara de Unity: ortográfica, a 120 m del centro del bloque, mirando a él.
using Pecio.Camera.Logic;
using Pecio.World;
using UnityEngine;

namespace Pecio.Camera
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public sealed class DioramaCamera : MonoBehaviour
    {
        UnityEngine.Camera cam;

        public UnityEngine.Camera Camera => cam != null ? cam : cam = GetComponent<UnityEngine.Camera>();

        StudioPost post; bool postLooked;
        /// <summary>El postproceso del estudio, si la cámara lo lleva.</summary>
        public StudioPost Post { get { if (!postLooked) { postLooked = true; TryGetComponent(out post); } return post; } }

        void Awake()
        {
            Camera.orthographic = true;
            Camera.nearClipPlane = (float)CameraSim.Near;
            Camera.farClipPlane = (float)CameraSim.Far;
        }

        public void Apply(CameraSim s)
        {
            transform.position = ProtoSpace.ToUnity(s.Position);
            transform.LookAt(ProtoSpace.ToUnity(s.Target), Vector3.up);
            Camera.orthographicSize = (float)s.HalfHeight(Camera.aspect);
        }
    }
}
