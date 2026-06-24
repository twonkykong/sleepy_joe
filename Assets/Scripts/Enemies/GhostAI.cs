using UnityEngine;
using DG.Tweening;

public class GhostAI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform body;
    [SerializeField] private Renderer visualRenderer;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float startMoveDistance = 12f;

    [Header("Visual")]
    [SerializeField] private float showDistance = 3f;
    [SerializeField] private float fadeDuration = 0.4f;

    [Header("Avoidance")]
    [SerializeField] private float avoidRadius = 4f;

    [Header("Rotation")]
    [SerializeField] private Vector3 forwardOffsetEuler;
    [SerializeField] private float turnSpeed = 6f;

    [Header("Refresh")]
    [SerializeField] private float playerRefreshRate = 0.5f;

    private Transform _currentPlayer;

    private bool _globalEnabled;
    private bool _scareEnabled;
    private bool _visible;

    private Vector3 _startPos;
    private Quaternion _startRot;
    private Quaternion _offset;

    private Material _mat;
    private Tween _fadeTween;

    private float _nextRefreshTime;

    private void Awake()
    {
        _startPos = transform.position;
        _startRot = transform.rotation;

        _offset =
            Quaternion.Euler(forwardOffsetEuler);

        if (visualRenderer != null)
        {
            visualRenderer.material =
                new Material(visualRenderer.material);

            _mat = visualRenderer.material;

            SetAlpha(0f);
        }
    }

    private void Start()
    {
        FindClosestPlayer();

        DreamController.Instance.EnableGhosts += OnEnableGhosts;
        DreamController.Instance.DisableGhosts += OnDisableGhosts;

        DreamController.Instance.EnableScaringGhosts += OnEnableScare;
        DreamController.Instance.DisableScaringGhosts += OnDisableScare;
    }

    private void Update()
    {
        if (Time.time >= _nextRefreshTime)
        {
            _nextRefreshTime =
                Time.time + playerRefreshRate;

            FindClosestPlayer();
        }

        if (_currentPlayer == null)
        {
            HandleVisual(float.MaxValue);
            return;
        }

        float dist =
            Vector3.Distance(
                transform.position,
                _currentPlayer.position
            );

        HandleMovement(dist);
        HandleVisual(dist);
        RotateBody();
    }

    private void OnDisable()
    {
        ResetGhost();
    }

    private void OnDestroy()
    {
        if (DreamController.Instance == null)
            return;

        DreamController.Instance.EnableGhosts -= OnEnableGhosts;
        DreamController.Instance.DisableGhosts -= OnDisableGhosts;

        DreamController.Instance.EnableScaringGhosts -= OnEnableScare;
        DreamController.Instance.DisableScaringGhosts -= OnDisableScare;
    }

    // ---------------- EVENTS ----------------

    private void OnEnableGhosts()
    {
        _globalEnabled = true;
        HandleVisual(0f);
    }

    private void OnDisableGhosts()
    {
        _globalEnabled = false;
    }

    private void OnEnableScare()
    {
        _scareEnabled = true;
    }

    private void OnDisableScare()
    {
        _scareEnabled = false;
    }

    // ---------------- RESET ----------------

    private void ResetGhost()
    {
        transform.position = _startPos;
        transform.rotation = _startRot;

        _visible = false;

        _fadeTween?.Kill();

        SetAlpha(0f);
    }

    // ---------------- PLAYERS ----------------

    private void FindClosestPlayer()
    {
        GameObject[] players =
            GameObject.FindGameObjectsWithTag("Player");

        float bestDist = float.MaxValue;

        Transform best = null;

        Vector3 myPos = transform.position;

        foreach (GameObject p in players)
        {
            if (p == null)
                continue;

            float dist =
                (myPos - p.transform.position).sqrMagnitude;

            if (dist < bestDist)
            {
                bestDist = dist;
                best = p.transform;
            }
        }

        _currentPlayer = best;
    }

    // ---------------- MOVEMENT ----------------

    private void HandleMovement(float dist)
    {
        if (dist > startMoveDistance)
            return;

        Vector3 dir;

        if (_scareEnabled && dist <= avoidRadius)
        {
            dir =
                (transform.position - _currentPlayer.position)
                .normalized;
        }
        else
        {
            dir =
                (_currentPlayer.position - transform.position)
                .normalized;
        }

        transform.position +=
            dir * moveSpeed * Time.deltaTime;
    }

    // ---------------- VISUAL ----------------

    private void HandleVisual(float dist)
    {
        bool shouldShow =
            _globalEnabled ||
            dist <= showDistance;

        if (shouldShow == _visible)
            return;

        _visible = shouldShow;

        FadeTo(_visible ? 1f : 0f);
    }

    private void FadeTo(float targetAlpha)
    {
        if (_mat == null)
            return;

        _fadeTween?.Kill();

        _fadeTween =
            DOTween.To(
                () => _mat.color.a,
                x =>
                {
                    Color c = _mat.color;
                    c.a = x;
                    _mat.color = c;
                },
                targetAlpha,
                fadeDuration
            )
            .SetEase(Ease.InOutSine);
    }

    private void SetAlpha(float alpha)
    {
        if (_mat == null)
            return;

        Color c = _mat.color;
        c.a = alpha;
        _mat.color = c;
    }

    // ---------------- ROTATION ----------------

    private void RotateBody()
    {
        if (body == null || _currentPlayer == null)
            return;

        Vector3 dir =
            _currentPlayer.position - transform.position;

        dir.y = 0f;

        if (dir.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRot =
            Quaternion.LookRotation(dir.normalized)
            * _offset;

        body.rotation =
            Quaternion.Slerp(
                body.rotation,
                targetRot,
                Time.deltaTime * turnSpeed
            );
    }
}