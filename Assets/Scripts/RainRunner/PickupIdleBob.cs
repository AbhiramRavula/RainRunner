using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// Adds a gentle floating bob and subtle scale pulse to water/inlet pickups
    /// so they stand out cleanly against both wet and dry riverbeds.
    /// </summary>
    public class PickupIdleBob : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobSpeed = 3.2f;
        [SerializeField] private float pulseAmplitude = 0.08f;

        private Vector3 _basePos;
        private Vector3 _baseScale;
        private float _phase;

        private void Start()
        {
            _basePos = transform.position;
            _baseScale = transform.localScale;
            _phase = (transform.position.x * 1.7f + transform.position.y * 0.9f);
        }

        private void Update()
        {
            float s = Mathf.Sin(Time.time * bobSpeed + _phase);
            transform.position = new Vector3(_basePos.x, _basePos.y + s * bobAmplitude, _basePos.z);
            float scaleMult = 1f + s * pulseAmplitude;
            transform.localScale = _baseScale * scaleMult;
        }
    }
}
