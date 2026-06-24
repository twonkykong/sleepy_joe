using System.Collections.Generic;
using UnityEngine;

public class EarthquakeReceiver : MonoBehaviour
{
    private List<Rigidbody> _rigidbodies = new List<Rigidbody>();
    private List<TransformData> _cachedTransforms = new List<TransformData>();

    private bool _isActive;

    [Header("Player Check")]
    [SerializeField] private Collider checkArea;

    private bool _playerInRange;

    private struct TransformData
    {
        public Transform t;
        public Vector3 pos;
        public Quaternion rot;
    }

    private void Awake()
    {
        CacheChildren();
    }

    private void Start()
    {
        DreamController.Instance.OnEarthquake += EnablePhysics;
    }

    private void OnDestroy()
    {
        if (DreamController.Instance != null)
            DreamController.Instance.OnEarthquake -= EnablePhysics;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            _playerInRange = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            _playerInRange = false;
    }

    private void CacheChildren()
    {
        _rigidbodies.Clear();
        _cachedTransforms.Clear();

        foreach (var rb in GetComponentsInChildren<Rigidbody>())
        {
            _rigidbodies.Add(rb);

            _cachedTransforms.Add(new TransformData
            {
                t = rb.transform,
                pos = rb.transform.localPosition,
                rot = rb.transform.localRotation
            });

            rb.isKinematic = true;
        }
    }

    private void EnablePhysics()
    {
        if (_isActive) return;

        // 🚨 главное условие
        if (!_playerInRange)
            return;

        _isActive = true;

        foreach (var rb in _rigidbodies)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }
    }

    private void DisablePhysics()
    {
        if (!_isActive) return;

        _isActive = false;

        foreach (var rb in _rigidbodies)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        ResetTransforms();
    }

    private void ResetTransforms()
    {
        foreach (var data in _cachedTransforms)
        {
            if (data.t == null) continue;

            data.t.localPosition = data.pos;
            data.t.localRotation = data.rot;
        }
    }

    private void OnDisable()
    {
        DisablePhysics();
    }
}