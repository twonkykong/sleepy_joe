using Mirror;
using UnityEngine;

public class DreamController : NetworkBehaviour
{
    public static DreamController Instance;
    public event System.Action OnEarthquake, EnableGhosts, DisableGhosts, EnableScaringGhosts, DisableScaringGhosts;
    [SerializeField] private SleepManager sleepManager;
    [SerializeField] private GameObject iceFloorObject;
    [SerializeField] private float riskReducingDelta, lightRiskDelta, coldRiskDelta, fanRishDelta, tvRiskDelta;
    [SyncVar] [SerializeField] private float wakeUpRisk;
    [SyncVar] public bool IsLightOn;
    [SyncVar] public bool IsColdOn;
    [SyncVar] public bool IsFanOn;
    [SyncVar] public int TVMode;
    [SyncVar] public bool DreamStarted;
    private DreamPlayerController previous;
    private int lastTV=-1;
    private bool wasDreaming;
    private void Awake() { Instance=this; }
    private void OnDestroy() { if(Instance==this) Instance=null; }
    private void Update()
    {
        var p=sleepManager != null ? sleepManager.SleepingPlayer : null;
        var local=DreamStarted && p != null && p.isLocalPlayer ? p.GetComponent<DreamPlayerController>() : null;
        if(previous != local && previous != null) { previous.EnableLight(false); previous.VignetteFadeValue=0; previous.GetComponentInChildren<PlayerMovement>(true)?.SetSliding(false); }
        bool localChanged=previous!=local;
        previous=local;
        if(iceFloorObject != null && iceFloorObject.activeSelf != (DreamStarted && IsColdOn)) iceFloorObject.SetActive(DreamStarted && IsColdOn);
        if(local != null)
        {
            if(local.LightEnabled != IsLightOn) local.EnableLight(IsLightOn);
            local.VignetteFadeValue=Mathf.Clamp01(wakeUpRisk*.15f);
            var movement=local.GetComponentInChildren<PlayerMovement>(true);
            if(movement != null && (lastCold != IsColdOn || !wasDreaming || localChanged)) movement.SetSliding(IsColdOn);
            if(lastTV != TVMode || !wasDreaming || localChanged) local.GetComponent<DreamTVLight>()?.SetLight(TVMode);
        }
        if(lastTV != TVMode || wasDreaming != DreamStarted)
        {
            if(DreamStarted && TVMode==1) EnableGhosts?.Invoke(); else DisableGhosts?.Invoke();
            if(DreamStarted && TVMode==2) EnableScaringGhosts?.Invoke(); else DisableScaringGhosts?.Invoke();
        }
        lastCold=IsColdOn; lastTV=TVMode; wasDreaming=DreamStarted;
    }
    private bool lastCold;
    [ServerCallback] private void FixedUpdate()
    {
        if(!DreamStarted) { wakeUpRisk=0; return; }
        // Existing Inspector values were tuned per physics step at 50 Hz.
        float delta=-riskReducingDelta+(IsLightOn?lightRiskDelta:0)+(IsColdOn && (StoryCampaign.Instance==null || !StoryCampaign.Instance.Maze)?coldRiskDelta:0)+(IsFanOn?fanRishDelta:0);
        wakeUpRisk=Mathf.Clamp01(wakeUpRisk+delta*Time.fixedDeltaTime*50f);
        if(wakeUpRisk>=1f) { wakeUpRisk=0; sleepManager.EndDream(false); }
    }
    [ClientRpc] public void RpcEarthquake()
    {
        if(!DreamStarted) return;
        var p=sleepManager != null ? sleepManager.SleepingPlayer : null;
        if(p!=null && p.isLocalPlayer) p.GetComponent<CameraShaker>()?.Shake();
        OnEarthquake?.Invoke();
    }
}