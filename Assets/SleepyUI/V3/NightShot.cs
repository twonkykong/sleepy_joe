using UnityEngine;
using DG.Tweening;
public class NightShot : MonoBehaviour
{
    [Range(5,90)] public float fov=19;
    [Range(.2f,3)] public float duration=1;
    public Ease ease=Ease.InOutSine;
    void OnDrawGizmosSelected()
    {
        Gizmos.color=new Color(1,.77f,.35f);
        Gizmos.matrix=transform.localToWorldMatrix;
        Gizmos.DrawFrustum(Vector3.zero,fov,10,.2f,16f/9);
        Gizmos.DrawLine(Vector3.zero,Vector3.forward*10);
        Gizmos.matrix=Matrix4x4.identity;
    }
}
