using UnityEngine;

namespace RpgInventory.Demo
{
    [DisallowMultipleComponent]
    public sealed class TopDownCamera : MonoBehaviour
    {
        #region Inspector

        [Header("Follow")]
        [SerializeField, Tooltip("Transform the camera follows.")]
        internal Transform target;

        [SerializeField, Tooltip("Camera position relative to the target.")]
        internal Vector3 offset = new Vector3(0f, 17f, -11f);

        [SerializeField, Min(0f), Tooltip("Seconds the camera takes to catch up with the target.")]
        internal float smoothTime = 0.18f;

        [SerializeField, Range(0f, 1f), Tooltip("How much of the target's movement the camera follows. Lower keeps the room centered.")]
        internal float followAmount = 0.55f;

        #endregion

        #region State

        private Vector3 followPosition;
        private Vector3 velocity;

        #endregion

        #region Unity Callbacks

        private void Start()
        {
            if (target == null)
            {
                return;
            }

            followPosition = Goal();
            transform.position = followPosition;
            transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            followPosition = Vector3.SmoothDamp(followPosition, Goal(), ref velocity, smoothTime);
            transform.position = followPosition;
        }

        #endregion

        #region Private Methods

        private Vector3 Goal()
        {
            Vector3 focus = target.position * followAmount;
            focus.y = 0f;
            return focus + offset;
        }

        #endregion
    }
}
