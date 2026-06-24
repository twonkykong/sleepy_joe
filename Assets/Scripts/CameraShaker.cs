using UnityEngine;
using DG.Tweening;

public class CameraShaker : MonoBehaviour
{
    private Vector3 _initialLocalPos;
    private Tween _shakeTween;

    [Header("Shake Settings")]
    [SerializeField] private float duration = 0.2f;
    [SerializeField] private float strength = 0.2f;
    [SerializeField] private int vibrato = 10;
    [SerializeField] private float randomness = 90f;

    private void Awake()
    {
        _initialLocalPos = transform.localPosition;
    }

    public void Shake()
    {
        // 🔥 убиваем предыдущую тряску, чтобы не накапливалась
        _shakeTween?.Kill();

        transform.localPosition = _initialLocalPos;

        _shakeTween = transform
            .DOShakePosition(duration, strength, vibrato, randomness, false, true)
            .OnKill(() =>
            {
                transform.localPosition = _initialLocalPos;
            })
            .OnComplete(() =>
            {
                transform.localPosition = _initialLocalPos;
            });
    }
}