using Mirror;
using System.Collections;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private AudioPlayer audioPlayer;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float crouchMultiplier;
    [SerializeField] private float rotationSpeed = 10f;

    [Header("Movement Smoothing")]
    [SerializeField] private float moveSmoothTime = 8f;

    [Header("Slide")]
    [SerializeField] private float slideStartSmooth = 20f;
    [SerializeField] private float slideEndSmooth = 1f;
    [SerializeField] private float slideDecaySpeed = 8f;
    [SerializeField] private float slideSpeedMultiplier = 1.5f;
    private float _currentSlideSmooth = 1f;

    [Header("TPS")]
    [SerializeField] private Transform tpsCameraTransform;

    [Header("Jump & Gravity")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundDistance = 0.2f;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float jumpForce;

    [Header("Components")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private PlayerAnimationSync playerAnimationSync;

    public bool IsInRoom = true;

    private Animator _currentAnimator;
    private Transform _thisObjectTransform;

    private Vector3 _moveDirection;
    private Vector3 _smoothedMoveDirection;

    private bool _isSliding;

    private float _crouchValue;
    private float _walkValue;
    private float _fallSpeed;

    private bool _isGrounded;

    private void Awake()
    {
        _thisObjectTransform = transform;
    }

    public void SetAnimator(Animator animator)
    {
        _currentAnimator = animator;
    }

    public override void OnStartClient()
    {
        if (!isLocalPlayer)
        {
            enabled = false;
        }
    }

    private void Update()
    {
        if (!isLocalPlayer) return;

        jumpRequested |= !inputBlocked && Input.GetKeyDown(KeyCode.Space);
        UpdateAnimatorValues();
        SendAnimationData();
    }

    private bool jumpRequested, inputBlocked;
    private void FixedUpdate() { if (!isLocalPlayer || rb.isKinematic) return; HandleMovement(); HandleRotation(); HandleJump(); jumpRequested=false; }
    private void OnDisable() => ClearMotion();
    private void ClearMotion()
    {
        jumpRequested = false;
        _moveDirection = _smoothedMoveDirection = Vector3.zero;
        _walkValue = _crouchValue = 0f;
        StopHorizontal();
    }

    private void StopHorizontal()
    {
        if (isLocalPlayer && rb != null && !rb.isKinematic)
            rb.velocity = Vector3.up * rb.velocity.y;
    }

    public void SetInputBlocked(bool blocked)
    {
        inputBlocked = blocked;
        if (blocked) ClearMotion();
    }

    public void SetSliding(bool state)
    {
        _isSliding = state;

        if (_isSliding)
        {
            _currentSlideSmooth = slideStartSmooth;
        }
        else
        {
            _currentSlideSmooth = slideEndSmooth;
        }
    }

    // ---------------- MOVEMENT ----------------

    private void HandleMovement()
    {
        Vector2 input = inputBlocked ? Vector2.zero : new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        float currentMoveSpeed = moveSpeed;

        if (!inputBlocked && Input.GetKey(KeyCode.LeftShift))
        {
            currentMoveSpeed *= crouchMultiplier;
        }

        // ---------------- RAW MOVE DIRECTION ----------------

        if (IsInRoom)
        {
            _moveDirection = new Vector3(
                input.x,
                0f,
                input.y
            ).normalized;
        }
        else
        {
            Vector3 cameraForward = tpsCameraTransform.forward;
            Vector3 cameraRight = tpsCameraTransform.right;

            cameraForward.y = 0f;
            cameraRight.y = 0f;

            cameraForward.Normalize();
            cameraRight.Normalize();

            _moveDirection =
                cameraForward * input.y +
                cameraRight * input.x;

            _moveDirection.Normalize();
        }

        // ---------------- SLIDE LOGIC ----------------

        if (_isSliding)
        {
            // инерция
            _currentSlideSmooth = Mathf.Lerp(
    _currentSlideSmooth,
    slideEndSmooth,
    Time.deltaTime * slideDecaySpeed
);

            _smoothedMoveDirection = Vector3.Lerp(
                _smoothedMoveDirection,
                _moveDirection,
                Time.deltaTime * _currentSlideSmooth
            );

            rb.velocity = new Vector3(
                _smoothedMoveDirection.x * currentMoveSpeed * slideSpeedMultiplier,
                rb.velocity.y,
                _smoothedMoveDirection.z * currentMoveSpeed * slideSpeedMultiplier
            );
        }
        else
        {
            // МГНОВЕННОЕ УПРАВЛЕНИЕ
            _smoothedMoveDirection = _moveDirection;

            rb.velocity = new Vector3(
                _moveDirection.x * currentMoveSpeed,
                rb.velocity.y,
                _moveDirection.z * currentMoveSpeed
            );
        }

        // ---------------- OTHER ----------------

        _isGrounded = IsGrounded();

        float targetFallSpeed = Mathf.InverseLerp(
            0,
            25f,
            -rb.velocity.y
        );

        _fallSpeed = Mathf.Lerp(
            _fallSpeed,
            targetFallSpeed,
            Time.deltaTime * 8f
        );

        float crouchTarget =
            !inputBlocked && Input.GetKey(KeyCode.LeftShift)
            ? 1f
            : 0f;

        float walkTarget =
            input.magnitude > 0
            ? 1f
            : 0f;

        _crouchValue = Mathf.Lerp(
            _crouchValue,
            crouchTarget,
            Time.deltaTime * 10f
        );

        _walkValue = Mathf.Lerp(
            _walkValue,
            walkTarget,
            Time.deltaTime * 20f
        );
    }
    // ---------------- ROTATION ----------------

    private void HandleRotation()
    {
        if (_smoothedMoveDirection == Vector3.zero)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(_smoothedMoveDirection);

        _thisObjectTransform.rotation =
            Quaternion.Slerp(
                _thisObjectTransform.rotation,
                targetRotation,
                Time.deltaTime * rotationSpeed
            );
    }

    // ---------------- JUMP ----------------

    private void HandleJump()
    {
        if (jumpRequested && _isGrounded)
        {
            audioPlayer.CMDPlayJump();
            StopAllCoroutines();
            StartCoroutine(FallingTransitionRoutine());

            _currentAnimator?.SetTrigger("Jump");
            playerAnimationSync?.CmdJump();

            rb.velocity = new Vector3(
                rb.velocity.x,
                jumpForce,
                rb.velocity.z
            );
        }
    }

    // ---------------- ANIMATION ----------------

    private void UpdateAnimatorValues()
    {
        if (_currentAnimator == null) return;

        _currentAnimator.SetFloat("WalkSpeed", _walkValue);
        _currentAnimator.SetFloat("Crouch", _crouchValue);
        _currentAnimator.SetFloat("FallSpeed", _fallSpeed);
        _currentAnimator.SetBool("IsGrounded", _isGrounded);
    }

    private float nextAnimationSend;
    private void SendAnimationData()
    {
        if (playerAnimationSync == null || Time.unscaledTime < nextAnimationSend) return;
        nextAnimationSend = Time.unscaledTime + 0.05f;

        playerAnimationSync.CmdSendAnimation(
            _walkValue,
            _crouchValue,
            _fallSpeed,
            _isGrounded
        );
    }

    private IEnumerator FallingTransitionRoutine()
    {
        if (_currentAnimator == null) yield break;

        _currentAnimator.SetBool("CanFallingTransition", false);
        yield return new WaitForSeconds(0.2f);
        _currentAnimator.SetBool("CanFallingTransition", true);
    }

    // ---------------- GROUND CHECK ----------------

    private bool IsGrounded()
    {
        return Physics.SphereCast(
            groundCheck.position,
            0.25f,
            Vector3.down,
            out RaycastHit hit,
            groundDistance,
            groundMask,
            QueryTriggerInteraction.Ignore
        );
    }
}