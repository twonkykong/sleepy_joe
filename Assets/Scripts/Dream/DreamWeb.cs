using System.Collections;
using UnityEngine;

public class DreamWeb : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform webVisual;

    [Header("Settings")]
    [SerializeField] private float blowSpeed = 1.5f;
    [SerializeField] private float restoreSpeed = 1f;
    [SerializeField] private float minScale = 0.05f;
    [SerializeField] private float breakDelay = 2f;

    private Vector3 _initialScale;
    private bool _isBlowing;
    private bool _isBroken;
    private Coroutine _breakRoutine;

    private void Start()
    {
        _initialScale = webVisual.localScale;
    }

    private void Update()
    {
        if (_isBroken)
            return;

        bool shouldBlow =
            IsPlayerInside() &&
            DreamController.Instance != null &&
            DreamController.Instance.IsFanOn;

        if (shouldBlow)
        {
            StopCoroutineIfNeeded();
            _isBlowing = true;

            BlowWeb();
        }
        else
        {
            _isBlowing = false;

            RestoreWeb();
        }
    }

    private void BlowWeb()
    {
        Vector3 targetScale = new Vector3(
            _initialScale.x,
            _initialScale.y,
            Mathf.Lerp(webVisual.localScale.z, minScale, Time.deltaTime * blowSpeed)
        );

        webVisual.localScale = targetScale;

        if (webVisual.localScale.z <= minScale + 0.01f)
        {
            if (_breakRoutine == null)
                _breakRoutine = StartCoroutine(BreakRoutine());
        }
    }

    private void RestoreWeb()
    {
        if (_breakRoutine != null || _isBroken)
            return;

        Vector3 targetScale = Vector3.Lerp(
            webVisual.localScale,
            _initialScale,
            Time.deltaTime * restoreSpeed
        );

        webVisual.localScale = targetScale;
    }

    private IEnumerator BreakRoutine()
    {
        _isBroken = true;

        yield return new WaitForSeconds(breakDelay);

        // восстановление
        webVisual.localScale = _initialScale;

        _isBroken = false;
        _breakRoutine = null;
    }

    private bool IsPlayerInside()
    {
        // упрощЄнно Ч если ты уже используешь OnTriggerStay
        return true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            StopCoroutineIfNeeded();
        }
    }

    private void StopCoroutineIfNeeded()
    {
        if (_breakRoutine != null)
        {
            StopCoroutine(_breakRoutine);
            _breakRoutine = null;
        }
    }
}