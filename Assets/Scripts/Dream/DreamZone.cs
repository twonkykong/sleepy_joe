using UnityEngine;

public class DreamZone : MonoBehaviour
{
    public PlayerRole requiredRole;
    public string levelName;
    [SerializeField] private Transform spawnPoint;




    public Vector3 SpawnPoint => spawnPoint.position;
}