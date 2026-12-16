using UnityEngine;
using DG.Tweening;

public class DreamBridge : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int requiredTVMode = 2;
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Renderer")]
    [SerializeField] private Renderer targetRenderer;

    private bool _playerInside;
    private Material _mat;
    private Tween _fadeTween;
    private bool? visible;

    private void Awake()
    {
        if (targetRenderer != null)
            _mat = targetRenderer.material;

        SetVisible(false, true);
    }

    private void Update()
    {
        if (!_playerInside || _mat == null)
            return;

        bool shouldShow =
            DreamController.Instance != null &&
            DreamController.Instance.TVMode == requiredTVMode;

        SetVisible(shouldShow, false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            _playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        _playerInside = false;
        SetVisible(false, false);
    }

    // ---------------- VISUAL ----------------

    private void SetVisible(bool state, bool instant)
    {
        if (_mat == null)
            return;

        if(!instant && visible == state) return;
        visible=state;
        _fadeTween?.Kill();

        Color c = _mat.color;

        if (instant)
        {
            c.a = state ? 1f : 0f;
            _mat.color = c;
            return;
        }

        float target = state ? 1f : 0f;

        _fadeTween = DOTween.To(
            () => _mat.color.a,
            x =>
            {
                Color col = _mat.color;
                col.a = x;
                _mat.color = col;
            },
            target,
            fadeDuration
        ).SetEase(Ease.InOutSine);
    }
}