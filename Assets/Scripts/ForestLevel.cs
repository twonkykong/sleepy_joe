using System.Collections;
using UnityEngine;
using Mirror;

public class ForestLevel : MonoBehaviour
{
    [SerializeField] private int completionTimer;

    private void OnEnable()
    {
        if (NetworkServer.active) StartCoroutine(LevelRoutine());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator LevelRoutine()
    {
        yield return new WaitForSeconds(completionTimer);
        SleepManager.Instance.EndDream(true);
    }
}
