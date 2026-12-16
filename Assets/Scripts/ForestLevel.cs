using System.Collections;
using UnityEngine;
using Mirror;

public class ForestLevel : MonoBehaviour
{
    [SerializeField] private int completionTimer;

    private void OnEnable()
    {
        // StoryCampaign controls completion through the gate.
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator LevelRoutine()
    {
        yield return new WaitForSeconds(completionTimer);
        if (StoryCampaign.Instance == null) SleepManager.Instance.EndDream(true);
    }
}
