using Mirror;
using UnityEngine;

public class PlayerAnimationSync : NetworkBehaviour
{
    private Animator _animator;

    [SyncVar(hook = nameof(OnWalkChanged))] private float walkValue;
    [SyncVar(hook = nameof(OnCrouchChanged))] private float crouchValue;
    [SyncVar(hook = nameof(OnFallChanged))] private float fallSpeed;
    [SyncVar(hook = nameof(OnGroundedChanged))] private bool isGrounded;

    public void SetAnimator(Animator animator)
    {
        _animator = animator;

        if (_animator == null) return;

        _animator.SetFloat("WalkSpeed", walkValue);
        _animator.SetFloat("Crouch", crouchValue);
        _animator.SetFloat("FallSpeed", fallSpeed);
        _animator.SetBool("IsGrounded", isGrounded);
    }

    [Command(channel = Channels.Unreliable)]
    public void CmdSendAnimation(float walk, float crouch, float fall, bool grounded)
    {
        walkValue = walk;
        crouchValue = crouch;
        fallSpeed = fall;
        isGrounded = grounded;
    }

    [Command] public void CmdJump() { RpcJump(); }
    [ClientRpc(includeOwner = false)] private void RpcJump() { if (_animator != null) _animator.SetTrigger("Jump"); }
    private void OnWalkChanged(float oldValue, float newValue)
    {
        if (_animator == null || isLocalPlayer) return;
        _animator.SetFloat("WalkSpeed", newValue);
    }

    private void OnCrouchChanged(float oldValue, float newValue)
    {
        if (_animator == null || isLocalPlayer) return;
        _animator.SetFloat("Crouch", newValue);
    }

    private void OnFallChanged(float oldValue, float newValue)
    {
        if (_animator == null || isLocalPlayer) return;
        _animator.SetFloat("FallSpeed", newValue);
    }

    private void OnGroundedChanged(bool oldValue, bool newValue)
    {
        if (_animator == null || isLocalPlayer) return;
        _animator.SetBool("IsGrounded", newValue);
    }
}