using Mirror;
using UnityEngine;
using System.Collections;
public class InteractableMusicBox : InteractableObject
{
    [SerializeField] private AudioSource roomAudioPlayer, levelAudioPlayer;
    private Coroutine playback;
    public override void ServerInteract(NetworkIdentity player)
    {
        if(StoryCampaign.Instance!=null && !StoryCampaign.Instance.TryMusic()){player.GetComponent<PlayerSetup>()?.TargetShowMessage("Шкатулка ещё заводится");return;}
        RpcPlayMusic();
    }
    [ClientRpc] private void RpcPlayMusic()
    {
        if(playback!=null)StopCoroutine(playback);
        playback=StartCoroutine(Play());
    }
    private IEnumerator Play()
    {
        if(roomAudioPlayer!=null)roomAudioPlayer.Play();
        if(levelAudioPlayer!=null){if(StoryCampaign.Instance!=null && StoryCampaign.Instance.Maze) levelAudioPlayer.transform.position=StoryCampaign.Instance.MusicPosition;levelAudioPlayer.spatialBlend=1;levelAudioPlayer.Play();}
        var music=FindObjectsOfType<AudioSource>();var volumes=new float[music.Length];
        for(int i=0;i<music.Length;i++){volumes[i]=music[i].volume;if(music[i]!=roomAudioPlayer&&music[i]!=levelAudioPlayer&&music[i].loop&&music[i].isPlaying)music[i].volume*=.25f;}
        float until=Time.time+6;
        while(Time.time<until){if(levelAudioPlayer!=null&&StoryCampaign.Instance!=null)levelAudioPlayer.volume=Mathf.Lerp(1,.2f,StoryCampaign.Instance.Dust);yield return null;}
        for(int i=0;i<music.Length;i++)if(music[i]!=null)music[i].volume=volumes[i];
        if(roomAudioPlayer!=null)roomAudioPlayer.Stop();if(levelAudioPlayer!=null)levelAudioPlayer.Stop();playback=null;
    }
}