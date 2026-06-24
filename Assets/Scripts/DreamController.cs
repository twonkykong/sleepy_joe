using Mirror;
using UnityEngine;

public class DreamController : NetworkBehaviour
{
    public static DreamController Instance;

    public event System.Action OnEarthquake;
    public event System.Action EnableGhosts;
    public event System.Action DisableGhosts;
    public event System.Action EnableScaringGhosts;
    public event System.Action DisableScaringGhosts;

    [SerializeField] private SleepManager sleepManager;

    [SerializeField] private GameObject iceFloorObject;

    [Header("Risk Settings")]
    [SerializeField] private float riskReducingDelta;
    [SerializeField] private float lightRiskDelta;
    [SerializeField] private float coldRiskDelta;
    [SerializeField] private float fanRishDelta;
    [SerializeField] private float tvRiskDelta;

    [Header("Risk Value")]
    [SerializeField] private float wakeUpRisk;

    [SyncVar(hook = nameof(OnLightValueChange))]
    public bool IsLightOn;

    [SyncVar(hook = nameof(OnColdValueChanged))]
    public bool IsColdOn;

    [SyncVar]
    public bool IsFanOn;

    [SyncVar(hook = nameof(OnTVModeChanged))]
    public int TVMode;

    [SyncVar(hook = nameof(OnDreamStarted))]
    public bool DreamStarted;

    private bool _isEnabled;
    private DreamPlayerController _currentDreamPlayer;
    private string _dummyAnimatorName;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDreamStarted(bool oldValue, bool newValue)
    {
        if (!newValue)
            return;

        if (SleepManager.Instance == null ||
            SleepManager.Instance.SleepingPlayer == null)
            return;

        if (SleepManager.Instance.SleepingPlayer.isLocalPlayer)
        {
            _isEnabled = true;

            _currentDreamPlayer =
                SleepManager.Instance.SleepingPlayer
                .GetComponent<DreamPlayerController>();

            bool isJoe =
                _currentDreamPlayer
                .GetComponent<PlayerSetup>()
                .IsJoe;

            _dummyAnimatorName =
                isJoe
                ? "JoeBedDummy"
                : "LinaBedDummy";
        }
    }

    private void OnTVModeChanged(int oldValue, int newValue)
    {
        _currentDreamPlayer.GetComponent<DreamTVLight>().SetLight(newValue);

        if (newValue == 0) EnableGhosts.Invoke();
        else if (oldValue == 0) DisableGhosts.Invoke();

        if (newValue == 1) EnableScaringGhosts.Invoke();
        else if (oldValue == 1) DisableScaringGhosts.Invoke();
    }

    private void OnColdValueChanged(bool oldValue, bool newValue)
    {
        RpcEnableCold(newValue);
    }

    [ClientRpc]
    private void RpcEnableCold(bool value)
    {
        iceFloorObject.SetActive(value);
        if (_isEnabled && _currentDreamPlayer != null)
        {
            _currentDreamPlayer.GetComponentInChildren<PlayerMovement>()
                .SetSliding(value);
        }
    }

    private void OnLightValueChange(bool oldValue, bool newValue)
    {
        if (_isEnabled && _currentDreamPlayer != null)
            _currentDreamPlayer.EnableLight(newValue);
    }

    [ClientRpc]
    public void RpcEarthquake()
    {
        return;

        if (!_currentDreamPlayer.GetComponent<NetworkIdentity>().isLocalPlayer) return;
        _currentDreamPlayer.GetComponent<CameraShaker>().Shake();

        OnEarthquake?.Invoke();
    }

    private void FixedUpdate()
    {
        if (!_isEnabled) return;

        // decay
        wakeUpRisk -= riskReducingDelta;
        if (wakeUpRisk < 0) wakeUpRisk = 0;

        // add risk
        if (IsLightOn)
            wakeUpRisk += lightRiskDelta;

        if (IsColdOn)
            wakeUpRisk += coldRiskDelta;

        if (IsFanOn)
            wakeUpRisk += fanRishDelta;

        if (_currentDreamPlayer != null)
        {
            _currentDreamPlayer.VignetteFadeValue = wakeUpRisk * 0.15f;
        }

        // sync dummy (server authority)
        if (isServer)
        {
            SetDummyNightmareValue(_dummyAnimatorName, wakeUpRisk);
        }
        else
        {
            CmdSetDummyValue(_dummyAnimatorName, wakeUpRisk);
        }

        if (Random.Range(0, 1000) == 0)
        {
            SetDummyCMD(_dummyAnimatorName);
        }

        if (wakeUpRisk >= 1f)
        {
            _isEnabled = false;
            IsLightOn = false;
            IsColdOn = false;

            wakeUpRisk = 0;

            if (isServer)
                SetDummyNightmareValue(_dummyAnimatorName, 0);
            else
                CmdSetDummyValue(_dummyAnimatorName, 0);

            sleepManager.EndDream(false);

            if (_currentDreamPlayer != null)
            {
                _currentDreamPlayer.EnableLight(false);
                _currentDreamPlayer.VignetteFadeValue = 0;
            }
        }
    }

    // =========================
    // NETWORK
    // =========================

    [Command(requiresAuthority = false)]
    private void CmdSetDummyValue(string name, float value)
    {
        SetDummyNightmareValue(name, value);
    }

    [Command(requiresAuthority = false)]
    private void SetDummyCMD(string name)
    {
        SetDummyRandom(_dummyAnimatorName);
    }

    [ClientRpc]
    private void SetDummyNightmareValue(string name, float value)
    {
        GameObject dummy = GameObject.Find(name);
        if (dummy == null) return;

        dummy.GetComponent<Animator>().SetFloat("NightmarePower", value);
    }

    [ClientRpc]
    private void SetDummyRandom(string name)
    {
        GameObject dummy = GameObject.Find(name);
        if (dummy == null) return;

        dummy.GetComponent<Animator>().SetTrigger("Random");
    }
}