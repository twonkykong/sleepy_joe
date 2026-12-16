using UnityEngine;

public class DreamWeb : MonoBehaviour
{
    [SerializeField] private Transform webVisual;
    [SerializeField] private float blowSpeed = 1.5f;
    [SerializeField] private float restoreSpeed = 1f;
    [SerializeField] private float minScale = .05f;
    [SerializeField] private float breakDelay = 2f;
    private Vector3 initialScale;
    private bool initialized;
    private float restoreAt;
    private bool broken;
    private void Awake() { if (webVisual != null) { initialScale = webVisual.localScale; initialized=true; } }
    private void OnDisable() { broken=false; restoreAt=0; if(initialized) webVisual.localScale=initialScale; }
    private void OnTriggerStay(Collider other)
    {
        var p=other.GetComponentInParent<PlayerSetup>();
        if(p==null || !p.isLocalPlayer || !p.InDream || (StoryCampaign.Instance!=null && StoryCampaign.Instance.Airflow) || broken)return;
        p.GetComponentInChildren<PlayerMovement>(true)?.ApplyWebSlow();
    }
    private void Update()
    {
        if (!initialized || DreamController.Instance == null) return;
        bool blowing = DreamController.Instance.DreamStarted && (StoryCampaign.Instance != null ? StoryCampaign.Instance.Airflow : DreamController.Instance.IsFanOn);
        if (broken)
        {
            if (Time.time < restoreAt || blowing) return;
            broken=false;
        }
        var scale=webVisual.localScale;
        scale.z=Mathf.MoveTowards(scale.z,blowing ? minScale : initialScale.z,Time.deltaTime*(blowing ? blowSpeed : restoreSpeed));
        webVisual.localScale=scale;
        if(blowing && Mathf.Abs(scale.z-minScale)<.001f) { broken=true; restoreAt=Time.time+breakDelay; }
    }
}