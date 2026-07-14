#nullable enable

using Unity.Cinemachine;
using UnityEngine;

namespace Testing
{
    /// <summary>
    /// TODO: Temporary solution for setting tracking target when GameManager's player is available
    /// </summary>
    public class CinemachineTrackingTargetFromGameManagerSetter : MonoBehaviour
    {
        [SerializeField] private new CinemachineCamera? camera;

        private GameManager? gameManager;
        
        private void Start()
        {
            gameManager = GameManager.Instance;
            impulseSource = impulseSourceObject;
        }

        private void Update()
        {
            if (camera == null || gameManager == null)
            {
                return;
            }
            

            var player = gameManager.player;
            if (player != null)
            {
                camera.Target = new CameraTarget{ TrackingTarget = player.transform };
            }
        }

        [SerializeField] private CinemachineImpulseSource? impulseSourceObject;
        private static CinemachineImpulseSource? impulseSource = null;

        public static void Shake()
        {
            Shake(1f);
        }

        public static void Shake(float force)
        {
            Shake(force, Vector3.down);
        }

        /// <summary>
        /// Kick the camera by <paramref name="force"/> along <paramref name="direction"/>. A zero direction
        /// falls back to straight down (the classic feel). Lets callers vary force by damage and bias the
        /// kick toward the hit direction so hits don't all read identically.
        /// </summary>
        public static void Shake(float force, Vector3 direction)
        {
            if (impulseSource == null)
            {
                return;
            }

            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector3.down;
            }

            impulseSource.GenerateImpulse(direction.normalized * force);
        }
    }
}