using System;
using System.Net;
using DG.Tweening;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class NightMenu : MonoBehaviour
{
    [Serializable] public class Item
    {
        public Button button;
        public TMP_Text label;
        public Image icon;
    }
    public CanvasGroup sheet;
    public NightSlider master;
    public Image logo;
    public TMP_Text heading, note;
    public Item[] items;
    public NightField[] fields;
    public Sprite[] icons;
    public Transform cameraRig;
    public float panDegrees = 3;
    Quaternion initial;
    int count, offset;
    NightBeacon browser;
    Action back;
    bool listing, connecting, visible = true;
    float timeout;
    string room, address;
    NightJournal.Room selected;
    NetworkManager Net => NetworkManager.singleton;
    string Yes(bool b) => b ? "Да" : "Нет";

    private static TMP_FontAsset readable;
    public static void ApplyFont(Transform root)
    {
        if (!root) return;
        if (!readable)
        {
            var source = Resources.Load<Font>("SleepySans");
            if (!source) return;
            readable = TMP_FontAsset.CreateFontAsset(source);
            if (!readable) return;
            readable.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя…—");
        }
        foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            label.font = readable;
    }

    void Awake() => ApplyFont(transform);

    void Start()
    {
        if (cameraRig) initial = cameraRig.localRotation;
        AudioListener.volume = PlayerPrefs.GetFloat("sj.volume",1);
        master.onValueChanged.AddListener(value=>{AudioListener.volume=value;PlayerPrefs.SetFloat("sj.volume",value);note.text="Общая громкость    "+Mathf.RoundToInt(value*100)+"%";});
        if (PlayerPrefs.HasKey("sj.quality"))
            QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt("sj.quality"),0,QualitySettings.names.Length-1));
        if (NightJournal.Name.Length == 0) NamePage();
        else Home();
    }

    void Page(string title, Action previous, string info="", int fieldCount=0, float pan=0)
    {
        back = previous;
        master.gameObject.SetActive(false);
        listing = false;
        count = 0;
        note.text=info;
        heading.text=title;
        logo.gameObject.SetActive(title=="");
        for (int i=0; i<fields.Length; i++)
            fields[i].gameObject.SetActive(i<fieldCount);
        for (int i=0;i<items.Length;i++)
        {
            var b=items[i].button;
            b.onClick.RemoveAllListeners();
            b.gameObject.SetActive(false);
            ((RectTransform)b.transform).anchoredPosition = new Vector2(98,-(title==""?405:220+fieldCount*101)-i*78);
        }
        sheet.DOKill();
        sheet.alpha=0;
        sheet.DOFade(1,.17f).SetUpdate(true);
        if (cameraRig && panDegrees>0)
        {
            cameraRig.DOKill();
            cameraRig.DOLocalRotateQuaternion(initial*Quaternion.Euler(0,pan*panDegrees,0),.55f).SetEase(Ease.InOutSine);
        }
    }

    void Row(string caption, Action action, string glyph="Focus")
    {
        var item = items[count++];
        item.label.text=caption;
        item.icon.sprite=Array.Find(icons,s=>s && s.name==glyph);
        item.icon.enabled=item.icon.sprite!=null;
        item.button.gameObject.SetActive(true);
        item.button.onClick.AddListener(()=>action());
        if ((count==1 || (master.gameObject.activeSelf && count==2)) && EventSystem.current) EventSystem.current.SetSelectedGameObject(item.button.gameObject);
    }

    void InputAt(int i,string value,bool secret=false)
    {
        var f=fields[i];
        f.readOnly=false;
        f.contentType = secret ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
        f.characterLimit = 28;
        f.text=value;
        f.ForceLabelUpdate();
    }

    void NamePage()
    {
        bool first=NightJournal.Name.Length==0;
        Page("Имя игрока", first ? null : (Action)Settings,"Так вас увидит напарник",1);
        InputAt(0,NightJournal.Name);
        fields[0].characterLimit=18;
        Row("Сохранить",()=>{
            string value=fields[0].text.Trim();
            if(value.Length==0) { note.text="Введите имя"; return; }
            PlayerPrefs.SetString("sj.name",value);
            PlayerPrefs.Save();
            if(first) Home(); else Settings();
        },"Tick");
        if(!first) Row("Назад",Settings,"Back");
    }

    void Home()
    {
        browser?.Dispose(); browser=null;
        Page("",Quit,NightJournal.Name);
        if(NightJournal.Rooms.Count>0) Row("Продолжить",()=>Saves(0),"Play");
        Row("Новая игра",()=>{selected=null;room="Комната "+NightJournal.Name;visible=true;Host("");},"Plus");
        Row("Подключиться",Lan,"Network");
        Row("Достижения",Awards,"Gift");
        Row("Настройки",Settings,"Controls");
        Row("Авторы",()=>{Page("Sleepy Joe",Home,"Авторы   /   twonkykong");Row("Назад",Home,"Back");},"Moon");
        Row("Выход",Quit,"Exit");
    }

    void Quit()
    {
        Page("Выйти из игры?",Home);
        Row("Остаться",Home,"Back");
        Row("Выйти",()=>Application.Quit(),"Exit");
    }

    void Awards()
    {
        Page("Достижения",Home,"История игрока",0,-1);
        int n=PlayerPrefs.GetInt("sj.slept");
        Row("Первый кошмар    "+Math.Min(1,n)+"/1",()=>note.text="Впервые усните в квартире","Moon");
        Row("Соня    "+Math.Min(5,n)+"/5",()=>note.text="Засните пять раз","Moon");
        Row("Вместе до рассвета    "+PlayerPrefs.GetInt("sj.won")+"/1",()=>note.text="Завершите ночь вместе","Tick");
        Row("Назад",Home,"Back");
    }

    void Settings()
    {
        Page("Настройки",Home,"Профиль и параметры",0,.45f);
        Row("Имя     "+NightJournal.Name,NamePage);
        Row("Звук",Sound,"Audio");
        Row("Графика",GraphicsPage,"Display");
        Row("Управление",()=>{Page("Управление",Settings,"WASD    Движение",0,.45f);
            Row("Взаимодействие     E",()=>note.text="Окно, кровать, ночник","KeyE");
            Row("Перенос     удерживать ЛКМ",()=>note.text="Отпустите ЛКМ, чтобы положить предмет","Mouse");
            Row("Прыжок     Space",()=>note.text="Прыжок");
            Row("Готовность     Enter",()=>note.text="Подтвердите готовность вдвоём");
            Row("Меню     Esc",()=>note.text="Сетевая игра продолжается");
            Row("Назад",Settings,"Back");},"Controls");
        Row("Подсказки     "+Yes(NightJournal.Hints),()=>{
            PlayerPrefs.SetInt("sj.hints",NightJournal.Hints?0:1); PlayerPrefs.Save(); Settings();
        },"Game");
        Row("Назад",Home,"Back");
    }

    void Sound()
    {
        Page("Звук",Settings,"Общая громкость    "+Mathf.RoundToInt(AudioListener.volume*100)+"%",0,.45f);
        master.gameObject.SetActive(true);
        master.SetValueWithoutNotify(AudioListener.volume);
        count=1;
        items[0].button.gameObject.SetActive(false);
        Row("Тише",()=>Volume(-.1f),"Minus");
        Row("Громче",()=>Volume(.1f),"Plus");
        Row("Назад",Settings,"Back");
    }

    void Volume(float delta)
    {
        AudioListener.volume=Mathf.Clamp01(AudioListener.volume+delta);
        PlayerPrefs.SetFloat("sj.volume",AudioListener.volume);
        PlayerPrefs.Save(); Sound();
    }

    void GraphicsPage()
    {
        Page("Графика",Settings,Screen.width+" × "+Screen.height,0,.45f);
        Row("Качество     "+QualitySettings.names[QualitySettings.GetQualityLevel()],()=>{
            int next=(QualitySettings.GetQualityLevel()+1)%QualitySettings.names.Length;
            QualitySettings.SetQualityLevel(next);
            PlayerPrefs.SetInt("sj.quality",next); PlayerPrefs.Save(); GraphicsPage();
        },"Display");
        if(!Application.isMobilePlatform) Row("Полный экран     "+Yes(Screen.fullScreen),()=>{
            Screen.fullScreen=!Screen.fullScreen;
            Invoke(nameof(RefreshDisplay),.25f);
        },"Display");
        Row("Назад",Settings,"Back");
    }
    void RefreshDisplay() { if(heading.text=="Графика") GraphicsPage(); }

    void Saves(int first)
    {
        Page("Продолжить",Home,"Сохранения на этом устройстве");
        var list=NightJournal.Rooms;
        for(int i=first;i<Math.Min(first+5,list.Count);i++)
        {
            var slot=list[i];
            Row(slot.title+"    ·    Пройдено "+slot.completed,()=>{
                selected=slot; room=slot.title; visible=slot.visible; Host("");
            },"Play");
        }
        if(first>0) Row("Назад по списку",()=>Saves(first-5),"Back");
        if(first+5<list.Count) Row("Далее",()=>Saves(first+5),"Arrow");
        Row("В меню",Home,"Back");
    }

    void Host(string password)
    {
        Page("Создать комнату",Home,"Название и пароль (можно без пароля)",2,1);
        InputAt(0,room);
        fields[0].readOnly=selected!=null;
        InputAt(1,password,true);
        Row("Видна в сети     "+Yes(visible),()=>{
            room=fields[0].text; visible=!visible; Host(fields[1].text);
        },"Network");
        Row("Начать",()=>{
            if(selected==null)
            {
                if(!NightJournal.Create(fields[0].text,visible)) {note.text="Нужно уникальное название";return;}
                selected=NightJournal.Active;
            }
            else { selected.visible=visible; NightJournal.Select(selected); }
            NightGate.Password=fields[1].text;
            Net.StartHost();
        },"Play");
        Row("Назад",Home,"Back");
    }

    void Lan()
    {
        if(browser==null) browser=new NightBeacon(false);
        browser.Search(); offset=0; ListRooms();
    }

    void ListRooms()
    {
        Page("Подключение",Home,browser.Rooms.Count>0?"Локальная сеть":browser.Available?"Комнаты пока не найдены":"Поиск недоступен. Введите IP.",0,1);
        listing=true;
        Row("По IP",()=>Direct(""),"Network");
        Row("Обновить",Lan,"Retry");
        int i=0;
        foreach(var pair in browser.Rooms)
        {
            if(i++<offset || i>offset+4) continue;
            var ip=pair.Key;
            Row(pair.Value,()=>Direct(ip),"Play");
        }
        if(browser.Rooms.Count>4) Row("Ещё",()=>{offset=offset+4>=browser.Rooms.Count?0:offset+4; ListRooms();},"Arrow");
        Row("Назад",Home,"Back");
    }

    void Direct(string ip)
    {
        Page("Вход в комнату",Lan,"IP и пароль (если установлен)",2,1);
        InputAt(0,ip==""?PlayerPrefs.GetString("sj.ip","127.0.0.1"):ip);
        InputAt(1,"",true);
        Row("Подключиться",()=>{
            if(!IPAddress.TryParse(fields[0].text.Trim(),out var parsed)){note.text="Проверьте адрес";return;}
            address=parsed.ToString();
            NightGate.Password=fields[1].text;
            PlayerPrefs.SetString("sj.ip",address);
            NightJournal.Select(null);
            Page("Подключение…",Cancel,address);
            Row("Отмена",Cancel,"Back");
            Net.networkAddress=address;
            connecting=true;timeout=Time.unscaledTime+12;
            Net.StartClient();
        },"Network");
        Row("Назад",Lan,"Back");
    }

    void Cancel() {connecting=false;Net.StopClient();Home();}
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape) && !fields[0].isFocused && !fields[1].isFocused) back?.Invoke();
        if(listing && browser.Poll()) ListRooms();
        if(connecting && (!NetworkClient.active || (!NetworkClient.isConnected && Time.unscaledTime>timeout)))
        {
            connecting=false;
            if(NetworkClient.active) Net.StopClient();
            Page("Нет соединения",Lan,NightGate.Error);
            Row("Повторить",()=>Direct(address),"Retry");
            Row("К списку комнат",Lan,"Back");
        }
    }
    void OnDestroy()
    
    {
        browser?.Dispose();
        if(sheet) sheet.DOKill();
        if(cameraRig) cameraRig.DOKill();
    }
}
