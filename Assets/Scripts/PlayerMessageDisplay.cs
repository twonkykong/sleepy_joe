using UnityEngine;
using TMPro;
using DG.Tweening;
using Mirror;

public class PlayerMessageDisplay : NetworkBehaviour
{
    [SerializeField] private AudioPlayer audioPlayer;

    [Header("Texts")]
    [SerializeField] private CanvasGroup infoGroup;
    [SerializeField] private TMP_Text infoText;

    [SerializeField] private CanvasGroup levelInfoGroup;
    [SerializeField] private TMP_Text levelInfoText;

    [SerializeField] private CanvasGroup warningGroup;
    [SerializeField] private TMP_Text warningText;

    [SerializeField] private CanvasGroup fullScreenGroup;
    [SerializeField] private TMP_Text fullScreenText;

    [Header("Durations")]
    [SerializeField] private float infoDuration = 2f;
    [SerializeField] private float levelInfoDuration = 3f;
    [SerializeField] private float fullScreenDuration = 3f;

    private Tween _tween;
    private Coroutine pending;
    private bool inDream;
    private float thoughtAt;

    private void Update()
    {
        if (!isLocalPlayer) return;
        bool dreaming = GetComponent<PlayerSetup>().InDream;
        if (dreaming && !inDream) thoughtAt = Time.unscaledTime + 7f;
        inDream = dreaming;
        if (!dreaming || thoughtAt <= 0 || Time.unscaledTime < thoughtAt) return;
        if (!DreamController.Instance || DreamController.Instance.IsLightOn || !NightJournal.Hints)
        {
            thoughtAt=0;
            return;
        }
        if (GetComponent<PauseManager>().IsOpen || infoGroup.gameObject.activeSelf || fullScreenGroup.gameObject.activeSelf) return;
        thoughtAt=0;
        ShowInfoLocal("Ужас, как темно…");
    }
    readonly System.Collections.Generic.Queue<string> notices = new System.Collections.Generic.Queue<string>();
    public void QueueNotice(string message)
    {
        notices.Enqueue(message);
        if (pending == null) pending=StartCoroutine(AfterStateChange());
    }

    private System.Collections.IEnumerator AfterStateChange()
    {
        yield return null;
        yield return null;
        var pause=GetComponent<PauseManager>();
        while (notices.Count>0 && isLocalPlayer)
        {
            if (!pause.IsOpen && !infoGroup.gameObject.activeSelf && !fullScreenGroup.gameObject.activeSelf)
                ShowInfoLocal(notices.Dequeue());
            yield return null;
        }
        pending=null;
    }

    private void OnDisable()
    {
        _tween?.Kill();
        pending = null;
    }

    public void ClearLocal() { _tween?.Kill(); HideAll(); }
    public void ShowInfoLocal(string text) { if (isLocalPlayer) Show(infoGroup, infoText, text, infoDuration, true); }
    private void HideAll()
    {
        infoGroup.gameObject.SetActive(false);
        levelInfoGroup.gameObject.SetActive(false);
        warningGroup.gameObject.SetActive(false);
        fullScreenGroup.gameObject.SetActive(false);
    }

    [TargetRpc]
    public void ShowInfo(string text)
    {
        ShowInfoLocal(text);
    }

    [TargetRpc]
    public void ShowLevelInfo(string text)
    {
        Show(levelInfoGroup, levelInfoText, text, levelInfoDuration, true);
        audioPlayer.PlayLevelInfo();
    }

    [TargetRpc]
    public void ShowWarning(string text)
    {
        Show(warningGroup, warningText, text, -1f, false);
        audioPlayer.PlayWarning();
    }

    [TargetRpc]
    public void ShowFullScreen(string text)
    {
        Show(fullScreenGroup, fullScreenText, text, fullScreenDuration, true);
        audioPlayer.PlayBigText();
    }

    [TargetRpc]
    public void HideWarning()
    {
        warningGroup.gameObject.SetActive(false);
    }

    private void Show(CanvasGroup group, TMP_Text textComp, string text, float duration, bool autoHide)
    {
        if (!isLocalPlayer || GetComponent<PauseManager>().IsOpen) return;
        _tween?.Kill();
        HideAll();
        group.gameObject.SetActive(true);
        textComp.text = text;
        group.alpha = 0f;
        group.transform.localScale = Vector3.one;
        var seq = DOTween.Sequence().SetUpdate(true);
        _tween = seq;
        seq.Append(group.DOFade(1f, 0.16f));
        if (autoHide)
        {
            seq.AppendInterval(duration);
            seq.Append(group.DOFade(0f, 0.18f));
            seq.OnComplete(() => group.gameObject.SetActive(false));
        }
    }
}
