using UnityEngine;
using UnityEngine.UI;
[RequireComponent(typeof(CanvasScaler))]
public class NightFrame : MonoBehaviour
{
    public RectTransform safe;
    public GameObject readyLabel, readyPlate;
    void LateUpdate()
    {
        if(readyLabel && readyPlate.activeSelf!=readyLabel.activeSelf)
            readyPlate.SetActive(readyLabel.activeSelf);
    }
    CanvasScaler scaler;
    Rect last;
    Vector2 size;
    void OnEnable(){scaler=GetComponent<CanvasScaler>();Fit();}
    void Update(){if(size.x!=Screen.width||size.y!=Screen.height||last!=Screen.safeArea)Fit();}
    void Fit()
    {
        size=new Vector2(Screen.width,Screen.height);
        last=Screen.safeArea;
        if(size.x<1||size.y<1)return;
        scaler.matchWidthOrHeight=size.x/size.y>1.78f?1:.5f;
        if(!safe||last.width<1)return;
        safe.anchorMin=last.min/size;safe.anchorMax=last.max/size;
        safe.offsetMin=safe.offsetMax=Vector2.zero;
    }
}
