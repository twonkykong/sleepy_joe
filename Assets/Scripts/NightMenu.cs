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
    [HideInInspector] public float panDegrees = 3;
    public NightShot[] shots;
    public Image panel, ornament, shade;
    public RectTransform tabs;
    public Button eye;
    public bool drift=true, parallax;
    public Sprite star, modal, regular;
    public Sprite[] medals;
    public Image prize;
    public RectTransform divider;
    public Image toggle;
    public Sprite toggleOn,toggleOff;
    public TMP_Text[] fieldNames;
    Camera lens;
    NightShot shot;
    Sequence flight;
    bool home, intro=true, settings;
    int startY, step;
    Vector2[] original;
    void Move(int index)
    {
        if(shot==shots[index])return;
        shot=shots[index];
        flight?.Kill();
        flight=DOTween.Sequence().SetTarget(cameraRig).SetUpdate(true);
        flight.Join(cameraRig.DOMove(shot.transform.position,shot.duration).SetEase(shot.ease));
        flight.Join(cameraRig.DORotateQuaternion(shot.transform.rotation,shot.duration).SetEase(shot.ease));
        flight.Join(lens.DOFieldOfView(shot.fov,shot.duration).SetEase(shot.ease));
    }
    void LateUpdate()
    {
        if(!shot||flight.IsActive()||!cameraRig)return;
        float t=Time.unscaledTime;
        var mouse=parallax&&!Application.isMobilePlatform?lens.ScreenToViewportPoint(Input.mousePosition)-Vector3.one*.5f:Vector3.zero;
        cameraRig.rotation=shot.transform.rotation*Quaternion.Euler((drift?.052f*Mathf.Cos(t*.41f):0)-mouse.y*.19f,(drift?.085f*Mathf.Sin(t*.32f):0)+mouse.x*.26f,0);
    }
    void Setup()
    {
        drift=PlayerPrefs.GetInt("sj.drift",drift?1:0)!=0;
        parallax=PlayerPrefs.GetInt("sj.pan",parallax?1:0)!=0;
        lens=cameraRig.GetComponent<Camera>();
        original=Array.ConvertAll(items,it=>((RectTransform)it.button.transform).anchoredPosition);
        var buttons=tabs.GetComponentsInChildren<Button>(true);
        buttons[0].onClick.AddListener(Sound);
        buttons[1].onClick.AddListener(GraphicsPage);
        buttons[2].onClick.AddListener(Controls);
        buttons[3].onClick.AddListener(Settings);
        eye.onClick.AddListener(()=>{
            var f=fields[1];
            f.inputType=f.inputType==TMP_InputField.InputType.Password?TMP_InputField.InputType.Standard:TMP_InputField.InputType.Password;
            f.ForceLabelUpdate();
        });
    }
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
        if (!root || root.GetComponentInParent<NightFrame>()) return;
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



    void Start()
    {
        Setup();
        AudioListener.volume = PlayerPrefs.GetFloat("sj.volume",1);
        master.onValueChanged.AddListener(value=>{AudioListener.volume=value;PlayerPrefs.SetFloat("sj.volume",value);note.text="Общая громкость    "+Mathf.RoundToInt(value*100)+"%";});
        if (PlayerPrefs.HasKey("sj.quality"))
            QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt("sj.quality"),0,QualitySettings.names.Length-1));
        if (NightJournal.Name.Length == 0) NamePage();
        else Home();
    }

    void Page(string title, Action previous, string info="", int fieldCount=0, float pan=0)
    {
        bool same=heading.text==title&&!intro;
        back=previous;
        home=title=="";
        int tab=Array.IndexOf(new[]{"Звук","Графика","Управление","Настройки"},title);
        settings=tab>=0;
        bool confirm=title=="Выйти из игры?"||title=="Нет соединения";
        bool center=settings||title=="Достижения"||confirm||title=="Имя игрока";
        int target=settings?5:title=="Достижения"?4:title=="Продолжить"?1:title=="Создать комнату"?2:title=="Sleepy Joe"?6:
            title.StartsWith("Подключение")||title=="Вход в комнату"||title=="Нет соединения"?3:0;
        bool moving=shot&&shots[target]!=shot;
        Move(target);
        var host=(RectTransform)sheet.transform;
        host.anchorMin=host.anchorMax=host.pivot=center?new Vector2(.5f,.5f):new Vector2(0,.5f);
        host.anchoredPosition=center?Vector2.zero:new Vector2(home?44:54,0);
        panel.gameObject.SetActive(!home);
        panel.sprite=confirm?modal:regular;
        int height=title=="Подключение"&&browser!=null?Mathf.Clamp(628+Math.Min(4,browser.Rooms.Count)*84,666,988):title=="Подключение…"?520:confirm?538:title=="Имя игрока"?738:title=="Достижения"?782:title=="Sleepy Joe"?500:settings&&title!="Управление"&&title!="Настройки"?730:988;
        prize.transform.parent.gameObject.SetActive(title=="Достижения");
        prize.sprite=medals[0];
        if(title=="Продолжить") height=Mathf.Clamp(485+84*(Math.Min(5,NightJournal.Rooms.Count-firstSave)+(firstSave>0?1:0)+(firstSave+5<NightJournal.Rooms.Count?1:0)),640,988);
        panel.rectTransform.sizeDelta=new Vector2(settings?1070:title=="Достижения"?1220:850,height);
        int top=(1080-height)/2;
        heading.rectTransform.anchoredPosition=new Vector2(0,-top-120);
        note.rectTransform.anchoredPosition=new Vector2(0,-top-(settings?318:214));
        ornament.gameObject.SetActive(!home);
        divider.anchoredPosition=new Vector2(0,settings?-177:-180);
        toggle.gameObject.SetActive(title=="Создать комнату");
        toggle.sprite=visible?toggleOn:toggleOff;
        ornament.rectTransform.anchoredPosition=new Vector2(336,-top-130);
        shade.color=Color.white;
        tabs.gameObject.SetActive(settings);
        tabs.anchoredPosition=new Vector2(0,-top-220);
        if(settings) for(int j=0;j<4;j++){
            var v=tabs.GetChild(j).GetComponent<NightVisual>();
            v.chosen=j==tab;v.Draw(true);
        }
        master.gameObject.SetActive(false);
        master.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,-top-405);
        listing=false;count=0;
        note.text=home?"":info;
        heading.text=title;
        logo.gameObject.SetActive(home);
        for(int i=0;i<fields.Length;i++){
            fields[i].gameObject.SetActive(i<fieldCount);
            fieldNames[i].gameObject.SetActive(i<fieldCount);
            fieldNames[i].text=i==1?"Пароль":title=="Имя игрока"?"Имя":title=="Создать комнату"?"Название комнаты":"IP-адрес";
            fieldNames[i].rectTransform.anchoredPosition=new Vector2(0,-top-286-i*152);
            fields[i].GetComponent<RectTransform>().anchoredPosition=new Vector2(0,-top-352-i*152);
        }
        eye.gameObject.SetActive(fieldCount==2);
        startY=top+(settings?406:fieldCount>0?316+fieldCount*152:confirm?287:308);
        step=settings?92:title=="Подключение"||title=="Продолжить"?84:105;
        for(int i=0;i<items.Length;i++)
        {
            var b=items[i].button;
            b.onClick.RemoveAllListeners();
            b.gameObject.SetActive(false);
            b.interactable=true;
            var rt=(RectTransform)b.transform;
            rt.anchoredPosition=home?original[i]:new Vector2(title=="Достижения"?-184:0,-startY-i*step);
            rt.sizeDelta=new Vector2(home?576:settings?852:672,home?78:step-12);
        }
        if(!same){
            sheet.DOKill();sheet.alpha=0;sheet.interactable=false;
            sheet.DOFade(1,.32f).SetDelay(moving?.48f:0).SetUpdate(true).OnComplete(()=>sheet.interactable=true);
        }
    }

    void Row(string caption, Action action, string glyph="Focus")
    {
        var item=items[count++];
        var button=item.button;
        var v=button.GetComponent<NightVisual>();
        bool primary=caption=="Создать"||caption=="Начать"||caption=="Подключиться"||caption=="Сохранить"||caption=="Остаться"||caption=="Повторить"||caption=="Готово";
        v.style=home?NightVisual.Style.Plain:primary?NightVisual.Style.Gold:glyph=="Back"||glyph=="Exit"?NightVisual.Style.Secondary:NightVisual.Style.Card;
        item.label.text=caption;
        item.label.fontSizeMax=home?46:caption.Length>24?34:39;
        item.label.alignment=home?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Midline;
        item.label.rectTransform.sizeDelta=new Vector2(home?350:settings?692:524,button.GetComponent<RectTransform>().sizeDelta.y-10);
        item.icon.sprite=home?star:Array.Find(icons,s=>s&&s.name==glyph);
        item.icon.enabled=home||(!primary&&glyph!="Back"&&glyph!="Exit"&&glyph!="Focus"&&item.icon.sprite);
        item.icon.rectTransform.anchoredPosition=new Vector2(home?58:54,0);
        item.icon.rectTransform.sizeDelta=Vector2.one*(home?54:48);
        if(heading.text=="Достижения"&&count<=3){
            item.icon.sprite=medals[count-1];
            item.icon.rectTransform.sizeDelta=Vector2.one*90;
            item.icon.rectTransform.anchoredPosition=new Vector2(69,0);
        }
        if(heading.text=="Создать комнату"&&count==1){
            item.icon.enabled=false;
            item.label.text="Видна в сети";
            item.label.alignment=TextAlignmentOptions.MidlineLeft;
        }
        button.interactable=action!=null;
        button.gameObject.SetActive(true);
        int medal=count-1;
        if(action!=null) button.onClick.AddListener(()=>{
            if(!sheet.interactable)return;
            if(heading.text=="Достижения"&&medal<3){
                prize.sprite=medals[medal];
                prize.transform.DOKill();
                prize.transform.localScale=Vector3.one*.91f;
                prize.transform.DOScale(1,.24f).SetUpdate(true);
            }
            if((home || caption=="Назад" || caption=="В меню") && !listing){
                sheet.DOKill();
                sheet.interactable=false;
                sheet.DOFade(0,.14f).SetUpdate(true).OnComplete(()=>{sheet.interactable=true;action();});
            } else action();
        });
        if(EventSystem.current&&button.interactable&&(count==1||!items[0].button.interactable&&count==2||master.gameObject.activeSelf&&count==2))EventSystem.current.SetSelectedGameObject(button.gameObject);
        var cg=button.GetComponent<CanvasGroup>();cg.DOKill();cg.alpha=1;
        if(home&&intro){cg.alpha=0;cg.DOFade(1,.25f).SetDelay(.12f+count*.05f).SetUpdate(true).SetLink(button.gameObject,LinkBehaviour.KillOnDisable);}
    }

    void InputAt(int i,string value,bool secret=false)
    {
        var f=fields[i];
        f.readOnly=false;
        f.contentType = secret ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
        f.inputType=secret?TMP_InputField.InputType.Password:TMP_InputField.InputType.Standard;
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
        Row("Продолжить",NightJournal.Rooms.Count>0?(Action)(()=>Saves(0)):null,"Play");
        Row("Новая игра",()=>{selected=null;room="Комната "+NightJournal.Name;visible=true;Host("");},"Plus");
        Row("Подключиться",Lan,"Network");
        Row("Достижения",Awards,"Gift");
        Row("Настройки",Settings,"Controls");
        Row("Авторы",()=>{Page("Sleepy Joe",Home,"Авторы   /   twonkykong");Row("Назад",Home,"Back");},"Moon");
        Row("Выход",Quit,"Exit");
        intro=false;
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
        Row("Покачивание камеры     "+Yes(drift),()=>{drift=!drift;PlayerPrefs.SetInt("sj.drift",drift?1:0);Settings();},"Moon");
        Row("Параллакс     "+Yes(parallax),()=>{parallax=!parallax;PlayerPrefs.SetInt("sj.pan",parallax?1:0);Settings();},"Mouse");
        Row("Подсказки     "+Yes(NightJournal.Hints),()=>{
            PlayerPrefs.SetInt("sj.hints",NightJournal.Hints?0:1); PlayerPrefs.Save(); Settings();
        },"Game");
        Row("Назад",Home,"Back");
    }

    void Controls(){Page("Управление",Settings,"WASD    Движение",0,.45f);
            Row("Взаимодействие     E",()=>note.text="Окно, кровать, ночник","KeyE");
            Row("Перенос     удерживать ЛКМ",()=>note.text="Отпустите ЛКМ, чтобы положить предмет","Mouse");
            Row("Прыжок     Space",()=>note.text="Прыжок");
            Row("Готовность     Enter",()=>note.text="Подтвердите готовность вдвоём");
            Row("Меню     Esc",()=>note.text="Сетевая игра продолжается");
            Row("Назад",Settings,"Back");}

    void Sound()
    {
        Page("Звук",Settings,"Общая громкость    "+Mathf.RoundToInt(AudioListener.volume*100)+"%",0,.45f);
        master.gameObject.SetActive(true);
        master.SetValueWithoutNotify(AudioListener.volume);
        count=1;
        items[0].button.gameObject.SetActive(false);
        Row("Готово",()=>{PlayerPrefs.Save();Home();},"Tick");
        Row("Назад",Settings,"Back");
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

    int firstSave;
    void Saves(int first)
    {
        firstSave=first;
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
        Row(selected==null?"Создать":"Начать",()=>{
            if(selected==null)
            {
                if(!NightJournal.Create(fields[0].text,visible)) {note.text="Нужно уникальное название";return;}
                selected=NightJournal.Active;
            }
            else { selected.visible=visible; NightJournal.Select(selected); }
            NightGate.Password=fields[1].text;
            Depart(()=>Net.StartHost());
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
            Depart(()=>{connecting=true;timeout=Time.unscaledTime+12;Net.StartClient();});
        },"Network");
        Row("Назад",Lan,"Back");
    }

    void Depart(Action begin)
    {
        sheet.DOKill();
        sheet.interactable=false;
        sheet.DOFade(0,.35f).SetUpdate(true);
        Move(7);
        ((CustomNetworkManager)Net).FadeToScene(()=>{
            if(!this)return;
            begin();
            if(connecting && this){
                sheet.DOFade(1,.32f).SetUpdate(true);
                sheet.interactable=true;
            }
        },shots[7].duration);
    }

    void Cancel() {connecting=false;Net.StopClient();Home();}
    void Update()
    {
        if(sheet.interactable && Input.GetKeyDown(KeyCode.Escape) && !fields[0].isFocused && !fields[1].isFocused) back?.Invoke();
        if(listing && browser.Poll()) ListRooms();
        if(connecting && (!NetworkClient.active || (!NetworkClient.isConnected && Time.unscaledTime>timeout)))
        {
            connecting=false;
            if(NetworkClient.active) Net.StopClient();
            ((CustomNetworkManager)Net).Reveal();
            Page("Нет соединения",Lan,NightGate.Error);
            Row("Повторить",()=>Direct(address),"Retry");
            Row("К списку комнат",Lan,"Back");
        }
    }
    void OnDestroy()
    
    {
        browser?.Dispose();
        if(sheet) sheet.DOKill();
        if(prize) prize.transform.DOKill();
        if(cameraRig) cameraRig.DOKill();
    }
}
