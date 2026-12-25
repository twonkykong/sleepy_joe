using System.Collections;
using Mirror;
using UnityEngine;

public class DreamPlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 2;
    private int _currentHealth;

    [Header("Knockback")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private float knockbackForce = 5f;
    [SerializeField] private float upwardForce = 3f;

    [Header("Invincibility")]
    [SerializeField] private float invincibilityTime = 1.5f;


    private bool _isInvincible;
    private Renderer[] _renderers;

    private void Awake()
    {
        _currentHealth = maxHealth;

        _renderers = GetComponentsInChildren<Renderer>(true);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.collider.CompareTag("Enemy") || collision.collider.GetComponentInParent<SpiderAI>() != null)
            return;

        TakeDamage(1, collision.transform);
    }

    public void TakeDamage(int damage, Transform enemy)
    {
        if (!NetworkServer.active || SleepManager.Instance == null || SleepManager.Instance.SleepingPlayer != GetComponentInParent<PlayerSetup>() || !SleepManager.Instance.IsPlayerDreaming(GetComponentInParent<PlayerSetup>())) return;
        if (_isInvincible)
            return;

        _currentHealth -= damage;

        Vector3 dir = (transform.position - enemy.position).normalized;

        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.AddForce(dir * knockbackForce + Vector3.up * upwardForce, ForceMode.Impulse);
        }

        if (_currentHealth <= 0)
        {
            SleepManager.Instance.EndDream(false);
            _currentHealth = maxHealth;
            return;
        }

        StartCoroutine(InvincibilityRoutine());
    }

    private IEnumerator InvincibilityRoutine()
    {
        _isInvincible = true;

        float elapsed = 0f;
        float blinkRate = 0.1f;

        while (elapsed < invincibilityTime)
        {
            SetRenderersEnabled(false);
            yield return new WaitForSeconds(blinkRate);

            SetRenderersEnabled(true);
            yield return new WaitForSeconds(blinkRate);

            elapsed += blinkRate * 2f;
        }

        SetRenderersEnabled(true);
        _isInvincible = false;
    }

    private void SetRenderersEnabled(bool state)
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
                _renderers[i].enabled = state;
        }
    }
}