using UnityEngine;
using UnityEngine.AI;
using DG.Tweening;

public class SpiderAI : MonoBehaviour
{
    [Header("AI")]
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private float aggroRadius = 10f;
    [SerializeField] private float targetRefreshRate = 0.2f;

    [Header("Visual")]
    [SerializeField] private Transform body;
    [SerializeField] private Vector3 forwardOffsetEuler;

    [Header("Idle")]
    [SerializeField] private float idleBreatheScale = 0.05f;
    [SerializeField] private float breatheSpeed = 2f;
    [SerializeField] private float turnSpeed = 6f;

    private Transform[] _targets;
    private Transform _currentTarget;

    private Quaternion _forwardOffset;

    private float _nextUpdateTime;
    private bool _active;

    private Tween _breatheTween;

    private void Awake()
    {
        _forwardOffset = Quaternion.Euler(forwardOffsetEuler);
    }

    private void OnEnable()
    {
        _active = true;

        FindPlayers();

        StartIdleAnimation();

        SafeAgentReset();
    }

    private void OnDisable()
    {
        _active = false;

        StopIdleAnimation();

        SafeAgentStop();
    }

    private void Update()
    {
        if (!_active)
            return;

        if (Time.time >= _nextUpdateTime)
        {
            _nextUpdateTime = Time.time + targetRefreshRate;
            FindPlayers();
            UpdateTarget();
        }

        if (_currentTarget != null)
        {
            if (SafeAgentReady())
                agent.SetDestination(_currentTarget.position);

            RotateBody();
        }
        else
        {
            SafeAgentReset();
            IdleRotation();
        }
    }

    // ---------------- TARGETS ----------------

    private void FindPlayers()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        _targets = new Transform[players.Length];

        for (int i = 0; i < players.Length; i++)
            _targets[i] = players[i].transform;
    }

    private void UpdateTarget()
    {
        if (_targets == null || _targets.Length == 0)
            return;

        Transform best = null;
        float bestDist = float.MaxValue;

        Vector3 myPos = transform.position;

        foreach (var t in _targets)
        {
            if (!t) continue;

            float d = (myPos - t.position).sqrMagnitude;

            if (d > aggroRadius * aggroRadius)
                continue;

            if (d < bestDist)
            {
                bestDist = d;
                best = t;
            }
        }

        _currentTarget = best;
    }

    // ---------------- VISUAL ----------------

    private void RotateBody()
    {
        if (!SafeAgentReady())
            return;

        Vector3 vel = agent.velocity;
        vel.y = 0f;

        if (vel.sqrMagnitude < 0.05f)
            return;

        Quaternion targetRot =
            Quaternion.LookRotation(vel.normalized);

        body.rotation = Quaternion.Slerp(
            body.rotation,
            targetRot * _forwardOffset,
            Time.deltaTime * turnSpeed
        );
    }

    private void IdleRotation()
    {
        if (body == null)
            return;

        body.localRotation = Quaternion.Slerp(
            body.localRotation,
            Quaternion.identity,
            Time.deltaTime * 2f
        );
    }

    // ---------------- SAFE NAVMESH ----------------

    private bool SafeAgentReady()
    {
        return agent != null && agent.enabled && agent.isOnNavMesh;
    }

    private void SafeAgentReset()
    {
        if (!SafeAgentReady())
            return;

        agent.ResetPath();
        agent.velocity = Vector3.zero;
    }

    private void SafeAgentStop()
    {
        if (!SafeAgentReady())
            return;

        agent.ResetPath();
        agent.velocity = Vector3.zero;
    }

    // ---------------- IDLE ANIMATION ----------------

    private void StartIdleAnimation()
    {
        StopIdleAnimation();

        if (body == null)
            return;

        _breatheTween = body.DOScale(
            body.localScale + Vector3.one * idleBreatheScale,
            1f / breatheSpeed
        )
        .SetLoops(-1, LoopType.Yoyo)
        .SetEase(Ease.InOutSine);
    }

    private void StopIdleAnimation()
    {
        _breatheTween?.Kill();
        _breatheTween = null;
    }
}