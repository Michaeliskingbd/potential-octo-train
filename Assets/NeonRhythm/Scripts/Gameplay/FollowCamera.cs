using UnityEngine;

namespace NeonRhythm
{
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [SerializeField] private RhythmConductor conductor;
        [SerializeField] private Camera targetCamera;

        [Header("Framing")]
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 6.2f, -7.8f);
        [SerializeField] private float lookAheadZ = 9.5f;
        [SerializeField] private float baseFov = 56f;

        private float _boostFovBonus;
        private float _shakeTimeLeft;
        private float _shakeMagnitude;

        public void Configure(BallController ballController, RhythmConductor rhythmConductor, Camera cam)
        {
            ball = ballController;
            conductor = rhythmConductor;
            targetCamera = cam;
        }

        private void Awake()
        {
            if (ball == null) ball = FindAnyObjectByType<BallController>();
            if (conductor == null) conductor = FindAnyObjectByType<RhythmConductor>();
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
        }

        public void SnapToBall()
        {
            if (ball == null)
            {
                return;
            }

            Vector3 desired = new Vector3(ball.CurrentX * 0.25f, followOffset.y, ball.CurrentZ + followOffset.z);
            transform.position = desired;
            transform.LookAt(new Vector3(ball.CurrentX * 0.2f, 0.5f, ball.CurrentZ + lookAheadZ));
        }

        public void TriggerBoostFovPulse()
        {
            _boostFovBonus = 4.5f;
        }

        public void TriggerShake(float duration, float magnitude)
        {
            _shakeTimeLeft = duration;
            _shakeMagnitude = magnitude;
        }

        private void LateUpdate()
        {
            if (ball == null)
            {
                return;
            }

            float targetX = ball.CurrentX * 0.28f;
            float targetZ = ball.CurrentZ + followOffset.z;
            Vector3 desiredPos = new Vector3(targetX, followOffset.y, targetZ);

            if (_shakeTimeLeft > 0f)
            {
                _shakeTimeLeft -= Time.deltaTime;
                desiredPos.x += Random.Range(-_shakeMagnitude, _shakeMagnitude);
                desiredPos.y += Random.Range(-_shakeMagnitude * 0.6f, _shakeMagnitude * 0.6f);
            }

            float smoothX = Mathf.Lerp(transform.position.x, desiredPos.x, Time.deltaTime * 8f);
            transform.position = new Vector3(smoothX, desiredPos.y, desiredPos.z);

            Vector3 lookTarget = new Vector3(smoothX * 0.6f, 0.55f, ball.CurrentZ + lookAheadZ);
            transform.LookAt(lookTarget);

            if (targetCamera != null)
            {
                float pulse = conductor != null ? conductor.BeatPulse * 1.1f : 0f;
                _boostFovBonus = Mathf.MoveTowards(_boostFovBonus, 0f, Time.deltaTime * 5.5f);
                targetCamera.fieldOfView = baseFov + pulse + _boostFovBonus;
            }
        }
    }
}
