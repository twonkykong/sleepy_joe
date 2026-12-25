using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class NightPauseUI : MonoBehaviour
{
    public PauseManager owner;
    public Button resume, quit, audioButton;
    public TMP_Text heading, description, quitText, resumeText;
    public Slider volume;
    public GameObject audioRow;
    bool confirming;

    void Awake()
    {
        audioButton.onClick.AddListener(() => audioRow.SetActive(!audioRow.activeSelf));
        volume.onValueChanged.AddListener(v =>
        {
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
        SetConfirmation(false);
        volume.SetValueWithoutNotify(AudioListener.volume);
    }

    void SetConfirmation(bool value)
    {
        confirming = value;
        audioRow.SetActive(false);
        audioButton.gameObject.SetActive(!value);
        heading.text = value ? "Выйти из игры?" : "Меню";
        description.text = value ? "Соединение будет закрыто" : "Игра продолжается";
        resumeText.text = value ? "Остаться" : "Продолжить";
        quitText.text = value ? "Выйти" : "Отключиться";
    }

    void OnDisable() => PlayerPrefs.Save();
}
