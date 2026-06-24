using Mirror;
using UnityEngine;

public class DreamTrigger : MonoBehaviour
{
    public enum TriggerType { Win, Lose }

    [SerializeField] private TriggerType type;

    private void OnTriggerEnter(Collider other)
    {
        if (!NetworkServer.active) return;
        var player = other.GetComponentInParent<PlayerSetup>();
        if (player != null && player.IsDreaming())
        {
            if (type == TriggerType.Win)
                SleepManager.Instance.EndDream(true);
            else
                SleepManager.Instance.EndDream(false);
        }
    }
}