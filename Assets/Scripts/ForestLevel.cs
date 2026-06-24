using System.Collections;
using UnityEngine;

public class ForestLevel : MonoBehaviour
{
    [SerializeField] private int completionTimer;

    private void OnEnable()
    {
        StartCoroutine(LevelRoutine());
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
