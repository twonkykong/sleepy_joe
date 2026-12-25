using UnityEngine;
using TMPro;

public class PlayerInteractionUI : MonoBehaviour
{
    [Header("Interact UI")]
    [SerializeField] private RectTransform interactText;
    [SerializeField] private TextMeshProUGUI interactLabel;

    [Header("Pickup UI (STATIC)")]
    [SerializeField] private CanvasGroup pickupGroup;
    [SerializeField] private TextMeshProUGUI pickupLabel;

    [Header("Settings")]
    [SerializeField] private float screenLerp = 0.5f;
    [SerializeField] private float smooth = 12f;

    private Camera _cam;
    private string lastCaption;
    private Vector3 _interactPos;
    private Vector3 _lastTarget;
    private bool _pickupVisible;

    public void Init(Camera cam)
    {
        _cam = cam;

        interactText.gameObject.SetActive(false);

        pickupGroup.alpha = 0f;
        pickupGroup.gameObject.SetActive(false);
    }

    public void HideAll()
    {
        interactText.gameObject.SetActive(false);

        pickupGroup.alpha = 0f;
        pickupGroup.gameObject.SetActive(false);
    }

    // ================= INTERACT (MOVING) =================
    public void ShowInteract(string text, Vector3 worldPos, Vector3 mousePos)
    {
        interactText.gameObject.SetActive(true);
        if (lastCaption != text)
        {
            lastCaption = text;
            interactLabel.text = text != null && text.StartsWith("[E] ",System.StringComparison.Ordinal) ? text.Substring(4) : text;
        }

        Vector3 screenWorld = _cam.WorldToScreenPoint(worldPos);
        Vector3 targetPos = Vector3.Lerp(screenWorld, mousePos, screenLerp);

        // =========================
        // SNAP при смене цели
        // =========================
        if ((targetPos - _lastTarget).sqrMagnitude > 25f)
        {
            _interactPos = targetPos; // моментальный телепорт
        }

        _lastTarget = targetPos;

        // =========================
        // SMOOTH после snap
        // =========================
        _interactPos = Vector3.Lerp(
            _interactPos,
            targetPos,
            Time.deltaTime * smooth
        );

        var bounds = Screen.safeArea;
        Vector2 half = interactText.rect.size * (.5f * interactText.lossyScale.x);
        interactText.position = new Vector3(Mathf.Clamp(_interactPos.x,bounds.xMin+half.x,bounds.xMax-half.x),
            Mathf.Clamp(_interactPos.y,bounds.yMin+half.y,bounds.yMax-half.y),0);
    }

    public void HideInteract()
    {
        interactText.gameObject.SetActive(false);
    }

    // ================= PICKUP (STATIC + FADE) =================
    public void ShowPickup(string text)
    {
        pickupGroup.gameObject.SetActive(true);
        pickupLabel.text = text;

        _pickupVisible = true;
    }

    public void HidePickup()
    {
        _pickupVisible = false;
    }

    private void Update()
    {
        float target = _pickupVisible ? 1f : 0f;

        pickupGroup.alpha =
            Mathf.Lerp(pickupGroup.alpha, target, Time.deltaTime * 12f);

        if (!_pickupVisible && pickupGroup.alpha < 0.01f)
        {
            pickupGroup.gameObject.SetActive(false);
        }
    }
}