using Mirror;
using UnityEngine;

public class InteractableMusicBox : InteractableObject
{
    [SerializeField] private AudioSource roomAudioPlayer;
    [SerializeField] private AudioSource levelAudioPlayer;

    public override void ServerInteract(NetworkIdentity player)
    {
        RpcPlayMusic();
    }

    [ClientRpc]
    private void RpcPlayMusic()
    {
        if (!roomAudioPlayer.isPlaying)
        {
            roomAudioPlayer.Play();
            levelAudioPlayer.Play();
        }
    }
}
