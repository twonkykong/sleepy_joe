using TMPro;
using DG.Tweening;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.UI;

public sealed class NightPauseUI : MonoBehaviour
{
    public PauseManager owner;
    public Button resume, quit, audioButton;
    public TMP_Text heading, description, quitText, resumeText;
    public Slider volume;
    public GameObject audioRow;
    public CanvasGroup window, hud;
    public RectTransform decoration;
    public Image frame;
    public Sprite normal, modal;
    public TMP_Text amount;
    bool confirming;

    void Awake()
    {
        audioButton.onClick.AddListener(() => audioRow.SetActive(!audioRow.activeSelf));
        volume.onValueChanged.AddListener(v =>
        {
            amount.text=Mathf.RoundToInt(v*100)+"%";
            AudioListener.volume = v;
            PlayerPrefs.SetFloat("sj.volume", v);
        });
        quit.onClick.AddListener(() =>
        {
            if (confirming) owner.Quit();
            else SetConfirmation(true);
        });
        resume.onClick.AddListener(() =>
        {
            if (confirming) SetConfirmation(false);
            else owner.Resume();
        });
    }

    void OnEnable()
    {
        hud.alpha=0;hud.blocksRaycasts=false;
        window.DOKill();
        window.alpha=0;
        window.DOFade(1,.25f).SetUpdate(true);
        amount.text=Mathf.RoundToInt(AudioListener.volume*100)+"%";
        SetConfirmation(false);
        volume.SetValueWithoutNotify(AudioListener.volume);
    }

    void SetConfirmation(bool value)
    {
        confirming = value;
        frame.sprite=value?modal:normal;
        frame.rectTransform.sizeDelta=new Vector2(value?820:728,value?626:864);
        heading.rectTransform.anchoredPosition=new Vector2(0,value?186:294);
        heading.fontSizeMax=value?78:100;
        description.rectTransform.anchoredPosition=new Vector2(0,value?92:196);
        decoration.anchoredPosition=new Vector2(0,value?39:137);
        resume.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,value?-35:54);
        quit.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,value?-159:-188);
        var v=resume.GetComponent<NightVisual>();
        v.style=value?NightVisual.Style.Gold:NightVisual.Style.Plain;
        v.Draw(true);
        if(EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(resume.gameObject);
        }
        audioRow.SetActive(false);
        audioButton.gameObject.SetActive(!value);
        heading.text = value ? "Выйти из игры?" : "Меню";
        description.text = value ? "Соединение будет закрыто" : "Игра продолжается";
        resumeText.text = value ? "Остаться" : "Продолжить";
        quitText.text = value ? "Выйти" : "Отключиться";
    }

    void OnDisable(){hud.alpha=1;hud.blocksRaycasts=true;window.DOKill(); PlayerPrefs.Save();}
}
