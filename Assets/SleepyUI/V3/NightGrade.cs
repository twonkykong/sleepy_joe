using UnityEngine;
[RequireComponent(typeof(Camera))]
public sealed class NightGrade : MonoBehaviour
{
    public Material look;
    public Transform lamp;
    Camera lens;
    void Awake(){lens=GetComponent<Camera>();}
    void OnRenderImage(RenderTexture src, RenderTexture dest)
    {
        if(look){
            if(lamp){
                Vector3 p=lens.WorldToViewportPoint(lamp.position);
                look.SetVector("_Lamp",new Vector4(p.x,p.y,lens.aspect,p.z>0?1:0));
            }
            Graphics.Blit(src,dest,look);
        }
        else Graphics.Blit(src,dest);
    }
}
