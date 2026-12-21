using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Interaction
{
    /// <summary>
    /// Snapshot of player references passed into <see cref="IInteractable.Interact(PlayerContext)"/>.
    /// </summary>
    public sealed class PlayerContext
    {
        public GameObject PlayerObject { get; }
        public Transform PlayerTransform { get; }
        public Transform CameraTransform { get; }
        public InteractionSensor Sensor { get; }
        public ThirdPersonMover Mover { get; }

        public PlayerContext(
            GameObject playerObject,
            Transform cameraTransform,
            InteractionSensor sensor,
            ThirdPersonMover mover = null)
        {
            PlayerObject = playerObject;
            PlayerTransform = playerObject != null ? playerObject.transform : null;
            CameraTransform = cameraTransform;
            Sensor = sensor;
            Mover = mover;
        }
    }
}
