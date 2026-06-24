using Mirror;
using UnityEngine;

public enum PlayerRole
{
    Any,
    Joe,
    Lina,
    Nobody
}

public abstract class InteractableObject : NetworkBehaviour
{
    public PlayerRole RequiredRole;

    [SerializeField] private string roleMismatchError = "Interact";
    [SerializeField] private string interactText = "Interact";

    private Outline _outline;

    public string InteractText => interactText;
    public string RoleMismatchError => roleMismatchError;

    public virtual void Awake()
    {
        _outline = GetComponent<Outline>();
        if (_outline != null)
            _outline.enabled = false;
    }
    public override void OnStartServer()
    {
        base.OnStartServer();
        if (!NetworkServer.spawned.ContainsKey(netId))
            NetworkServer.Spawn(gameObject);
    }

    public virtual void OnHoverEnter()
    {
        if (_outline != null) _outline.enabled = true;
    }

    public virtual void OnHoverExit()
    {
        if (_outline != null) _outline.enabled = false;
    }

    /// <summary>
    /// Вызывается на сервере при взаимодействии с объектом через клавишу E и т.п.
    /// </summary>
    public abstract void ServerInteract(NetworkIdentity player);
}