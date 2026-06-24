using UnityEngine;

public class RoomCamera : MonoBehaviour
{
    [SerializeField] private Transform mainTarget;
    [SerializeField] private Vector3 offset;
    [SerializeField] private float t;

    private Transform _currentTarget;
    public Transform Target
    {
        get => _currentTarget;
        set
        {
            if (value == null) _currentTarget = mainTarget;
            else _currentTarget = value;
        }
    }

    private Transform _thisObjectTransform;

    private Quaternion _startRot;

    private void Awake()
    {
        _currentTarget = mainTarget;
        _thisObjectTransform = transform;
        _startRot = _thisObjectTransform.rotation;
    }

    private void FixedUpdate()
    {
        Vector3 targetPos = _currentTarget.position + offset;
        Vector3 nextPos = Vector3.Slerp(_thisObjectTransform.position, targetPos, t);
        _thisObjectTransform.position = nextPos;

        _thisObjectTransform.rotation = _startRot;
    }
}
