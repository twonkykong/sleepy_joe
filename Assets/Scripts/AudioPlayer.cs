using UnityEngine;
using Mirror;

public class AudioPlayer : NetworkBehaviour
{
    [SerializeField] private AudioSource audioSoure;
    
    [SerializeField] private AudioClip useClip;
    [SerializeField] private AudioClip screamClip;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip awayClip;
    [SerializeField] private AudioClip thinkClip;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip bigTextClip;
    [SerializeField] private AudioClip warningClip;
    [SerializeField] private AudioClip levelInfoClip;

    [Command]
    public void CMDPlayJump()
    {
        PlayJump();
    }

    [ClientRpc]
    public void PlayJump()
    {
        audioSoure.PlayOneShot(jumpClip);
    }

    [Command]
    public void CMDPlayScream()
    {
        PlayScream();
    }

    [ClientRpc]
    public void PlayScream()
    {
        audioSoure.PlayOneShot(screamClip);
    }

    public void PlayLevelInfo()
    {
        audioSoure.PlayOneShot(levelInfoClip);
    }

    public void PlayBigText()
    {
        audioSoure.PlayOneShot(bigTextClip);
    }

    public void PlayWarning()
    {
        audioSoure.PlayOneShot(warningClip);
    }

    public void PlayThink()
    {
        audioSoure.PlayOneShot(thinkClip);
    }

    public void PlayHit()
    {
        audioSoure.PlayOneShot(hitClip);
    }

    public void PlayUse()
    {
        audioSoure.PlayOneShot(useClip);
    }

    public void PlayAway()
    {
        audioSoure.PlayOneShot(awayClip);
    }
}
