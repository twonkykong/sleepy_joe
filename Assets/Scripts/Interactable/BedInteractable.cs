using Mirror;
using UnityEngine;

public enum BedType
{
    Bed,
    Sofa
}

public class BedInteractable : InteractableObject
{
    [SerializeField] private BedType bedType;

    [SyncVar(hook = nameof(OnOccupantChanged))]
    public uint occupantNetId;

    [SerializeField] private float targetVelocity;

    [Header("Bed Models")]
    [SerializeField] private GameObject joeBedModel;
    [SerializeField] private GameObject linaBedModel;
    [SerializeField] private GameObject linaMaskObject;
    [SerializeField] private GameObject joeMaskObject;

    private Animator sleepingAnimator;

    private void LateUpdate()
    {
        if (sleepingAnimator == null || !sleepingAnimator.isActiveAndEnabled) return;
        var dream = DreamController.Instance;
        sleepingAnimator.SetFloat("NightmarePower", dream != null && dream.DreamStarted ? dream.WakeUpRisk : 0f, .12f, Time.deltaTime);
    }

    private void OnOccupantChanged(uint oldValue, uint newValue)
    {
        // Скрываем модели при освобождении, показываем через RpcShowOccupant
        if (newValue == 0)
        {
            joeBedModel.SetActive(false);
            linaBedModel.SetActive(false);
            joeMaskObject.SetActive(false);
            linaMaskObject.SetActive(false);
        }
    }

    public override void Awake()
    {
        base.Awake();
        joeBedModel.SetActive(false);
        linaBedModel.SetActive(false);
        joeMaskObject.SetActive(false);
        linaMaskObject.SetActive(false);
    }

    public override void ServerInteract(NetworkIdentity player)
    {
        if (SleepManager.Instance == null || SleepManager.Instance.currentState == SleepState.Dreaming) return;
        if (SleepManager.Instance.AllNightsComplete)
        {
            player.GetComponent<PlayerSetup>()?.TargetShowMessage("Все ночи пройдены");
            return;
        }
        if (bedType != SleepManager.Instance.TargetBedType)
        {
            player.GetComponent<PlayerSetup>()?.TargetShowMessage("Здесь спать страшно…");
            return;
        }

        Debug.Log("INTERACCTING");
        var playerSetup = player.GetComponent<PlayerSetup>();
        if (playerSetup == null)
        {
            Debug.Log("NO PLAUERSETUP");
            return;
        }

        if (occupantNetId == 0)
        {
            if (SleepManager.Instance.SleepingPlayer != null) return;
            // Ложимся
            if (playerSetup.InBedSync)
            {
                Debug.Log("IS IN BED"); 
                return; 
            }
            occupantNetId = player.netId;
            playerSetup.SetInBed(true);
            playerSetup.RpcChangeRoomCameraTarget(transform);
            RpcShowOccupant(player.netId, playerSetup.IsJoe);
            SleepManager.Instance?.OnPlayerBedChanged(this);
        }
        else if (occupantNetId == player.netId)
        {
            // Встаём (только если не спим)
            if (SleepManager.Instance != null && SleepManager.Instance.currentState == SleepState.Dreaming)
                return;
            occupantNetId = 0;
            playerSetup.RpcChangeRoomCameraTarget(null);
            playerSetup.SetInBed(false);
            RpcShowOccupant(0, false);
            SleepManager.Instance?.OnPlayerBedChanged(this);
        }
        else
        {
            playerSetup.TargetShowMessage("Кровать занята");
        }
    }



    [ClientRpc]
    private void RpcShowOccupant(uint netId, bool isJoe)
    {
        Debug.Log("SHOWOCCUPANT" +  netId + " " + isJoe);
        joeBedModel.SetActive(netId != 0 && isJoe);
        linaBedModel.SetActive(netId != 0 && !isJoe);
    }

    public void SetSleepAnimation(bool sleeping) => RpcSetSleepAnimation(sleeping);

    [ClientRpc]
    private void RpcSetSleepAnimation(bool sleeping)
    {
        Animator anim = null;
        if (joeBedModel.activeSelf)
        {
            anim = joeBedModel.GetComponent<Animator>();
            joeMaskObject.SetActive(true);
        }
        else if (linaBedModel.activeSelf)
        {
            anim = linaBedModel.GetComponent<Animator>();
            linaMaskObject.SetActive(true);
        }
        sleepingAnimator = sleeping ? anim : null;
        if (anim != null)
        {
            anim.SetFloat("NightmarePower", 0f);
            anim.SetBool("Sleep", sleeping);
        }
    }

    [Server]
    public void ServerClearOccupant()
    {
        if (occupantNetId != 0)
        {
            if (NetworkServer.spawned.TryGetValue(occupantNetId, out NetworkIdentity id))
            {
                var ps = id.GetComponent<PlayerSetup>();
                if (ps != null) ps.SetInBed(false);
            }
            occupantNetId = 0;
            RpcShowOccupant(0, false);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isServer) return;
        if (collision.gameObject.TryGetComponent(out Rigidbody rb))
        {
            Debug.Log(rb.velocity.y);
            if (rb.velocity.y <= targetVelocity)
            {
                DreamController.Instance.RpcEarthquake();
            }
        }
    }
}