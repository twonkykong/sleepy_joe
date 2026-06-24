using UnityEngine;

public class DreamZone : MonoBehaviour
{
    public PlayerRole requiredRole;
    public string levelName;
    [SerializeField] private Transform spawnPoint;


    private void Start()
    {
        Invoke("Hide", 0.1f);
    }

    public Vector3 SpawnPoint => spawnPoint.position;
}