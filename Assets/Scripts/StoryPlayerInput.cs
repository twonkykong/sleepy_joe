using Mirror;
using UnityEngine;
public class StoryPlayerInput : NetworkBehaviour
{
    public void Request(string id){if(isLocalPlayer)CmdStory(id);}
    [Command] private void CmdStory(string id){if(StoryCampaign.Instance!=null)StoryCampaign.Instance.Interact(GetComponent<PlayerSetup>(),id);}
}