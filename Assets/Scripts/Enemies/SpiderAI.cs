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

    private SphereCollider attackBody;
    private bool contactSent;
    private Vector3 startPosition;

    private void Awake()
    {
        attackBody = GetComponent<SphereCollider>();
        startPosition = transform.localPosition;
        _forwardOffset = Quaternion.Euler(forwardOffsetEuler);
    }

    private void OnEnable()
    {
        contactSent = false;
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
        if (!gameObject.activeInHierarchy) transform.localPosition=startPosition;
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

    private void OnCollisionEnter(Collision hit)
    {
        TryContact(hit.collider);
    }

    private void OnTriggerEnter(Collider hit)
    {
        TryContact(hit);
    }

    private void FixedUpdate() => TryContact(null);

    private void TryContact(Collider hit)
    {
        if (!_active || contactSent) return;
        var sleep = SleepManager.Instance;
        var player = sleep != null ? sleep.SleepingPlayer : null;
        if (player == null || !player.InDream || !sleep.IsPlayerDreaming(player)) return;
        if (!Mirror.NetworkServer.active && !player.isLocalPlayer) return;

        if (hit != null)
        {
            if (hit.GetComponentInParent<PlayerSetup>() != player) return;
        }
        else
        {
            // Remote rigidbodies are kinematic. Check contact even without collision callbacks.
            var body = player.BodyCollider;
            if (!body || !body.enabled || !attackBody || !attackBody.enabled) return;
            Vector3 center = transform.TransformPoint(attackBody.center);
            float reach = attackBody.bounds.extents.x + attackBody.contactOffset + body.contactOffset;
            if ((body.ClosestPoint(center)-center).sqrMagnitude > reach*reach) return;
        }

        contactSent = true;
        // Client spiders simulate independently. Only the sleeper can request their own wake-up.
        if (Mirror.NetworkServer.active) sleep.EndDream(false);
        else player.GetComponent<PauseManager>().SpiderContact();
    }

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