using System;
using System.Collections.Generic;
using System.Linq;
using Mirror;
using UnityEngine;
using UnityEngine.UI;

public class StoryCampaign : NetworkBehaviour
{
    public static StoryCampaign Instance;
    [SerializeField] private SleepManager sleep;
    [SerializeField] private DreamZone maze, forest;
    [SerializeField] private Transform roomOrigin;
    [SyncVar] public int attempt;
    [SyncVar] public int phase;
    [SyncVar] public int cubeMask;
    [SyncVar] public int keyMask;
    [SyncVar] public int combination;
    [SyncVar] public int entered;
    [SyncVar] public int doorSlot;
    [SyncVar] public bool mazeDoorOpen;
    [SyncVar] public int bridgeProgress;
    [SyncVar] public int danceProgress;
    [SyncVar] public int roomCell=-1;
    [SyncVar] public int dreamCell=-1;
    [SyncVar] public bool projectionSeen;
    [SyncVar] public bool skinFound;
    [SyncVar] public bool photoFound;
    [SyncVar] public bool cutPhoto;
    [SyncVar] public bool keySent;
    [SyncVar] public bool dreamKey;
    [SyncVar] public bool hammerFound;
    [SyncVar] public bool pianoFixed;
    [SyncVar] public bool forestExitOpen;
    [SyncVar] public float Cold;
    [SyncVar] public float Dust;
    [SyncVar] public double MusicUntil;
    [SyncVar] public double MusicCooldown;
    [SyncVar] public int MusicPoint;
    [SyncVar] public double GustUntil;
    private readonly List<Prop> props=new List<Prop>();
    private GameObject roomRoot, mazeRoot, forestRoot;
    private Text hud;
    private Image frostImage;
    private AudioSource breathing;
    private AudioClip breathClip;
    private int visualAttempt=-1;
    private int visualPhase=-1;
    private bool previousCold;
    private float lastMusicTime;
    private Texture2D frostTexture;
    private AudioLowPassFilter[] coldFilters;
    private bool coldAudioActive;
    private static readonly string[] symbols={"STAR","MOON","SATURN","CONSTELLATION","SUN"};
    private static readonly string[] symbolRu={"Звезда","Луна","Сатурн","Созвездие","Солнце"};
    private static readonly int[] dance={0,1,4,3,6,7,8};
    private readonly Color ice=new Color(.32f,.71f,.88f);
    private readonly Color wood=new Color(.39f,.23f,.16f);
    private class Prop { public string id; public GameObject go; public TextMesh label; public int value; public Vector3 pos; public bool dream; }
    public bool Airflow => DreamController.Instance != null && (DreamController.Instance.IsFanOn || NetworkTime.time < GustUntil);
    public bool MusicPlaying => NetworkTime.time < MusicUntil;
    public bool Maze => sleep != null && sleep.currentState==SleepState.Dreaming && sleep.currentDreamIndex==0;
    public bool Forest => sleep != null && sleep.currentState==SleepState.Dreaming && sleep.currentDreamIndex==1;
    public bool Repair => sleep != null && sleep.currentDreamIndex>=2 && sleep.currentState!=SleepState.Dreaming;
    public override void OnStartServer(){ Instance=this; }
    public override void OnStartClient(){ Instance=this; }
    private void Awake(){ Instance=this; if(sleep==null) sleep=GetComponent<SleepManager>(); }
    private void OnDestroy(){ if(Instance==this) Instance=null; if(hud!=null) Destroy(hud.canvas.gameObject); }
    private void Start(){ Build(); }
    public bool CanStart(int index,PlayerSetup p){return p!=null && (index==0&&!p.IsJoe || index==1&&p.IsJoe); }
    [Server] public void Begin(int index)
    {
        attempt++; phase=index+1; Cold=0; Dust=0; MusicUntil=0; MusicCooldown=0; GustUntil=0; previousCold=DreamController.Instance!=null && DreamController.Instance.IsColdOn;
        if(index==0){cubeMask=0; mazeDoorOpen=false; doorSlot=0; entered=0; int[] a={0,1,2,3,4}; for(int i=4;i>0;i--){int j=UnityEngine.Random.Range(0,i+1);int x=a[i];a[i]=a[j];a[j]=x;} combination=0;for(int i=0;i<5;i++) combination+=a[i]*Pow5(i);}
        if(index==1){bridgeProgress=0;danceProgress=0;roomCell=-1;dreamCell=-1;projectionSeen=false;skinFound=false;photoFound=false;cutPhoto=false;keySent=false;dreamKey=false;forestExitOpen=false;}
    }
    [Server] public void Finish(bool success){ Cold=0;Dust=0;MusicUntil=0;GustUntil=0; phase=success && phase==2 ? 3 : 0; roomCell=-1;dreamCell=-1; }
    public bool CanWin(int index){return index==0 ? mazeDoorOpen : index==1 && forestExitOpen && danceProgress>=dance.Length && bridgeProgress>=2 && projectionSeen && skinFound;}
    private static int Pow5(int i){int p=1;while(i-->0)p*=5;return p;}
    public int Symbol(int i)=> combination/Pow5(i)%5;
    private Vector3 Room => roomOrigin!=null?roomOrigin.position:new Vector3(4.5f,-4f,5.9f);
    private Vector3 M(Vector3 p)=>maze.transform.TransformPoint(p);
    private Vector3 F(Vector3 p)=>forest.transform.TransformPoint(p);
    private GameObject Root(string n,Transform parent){var go=new GameObject(n);go.transform.SetParent(parent,false);return go;}
    private Prop Make(GameObject root,string id,Vector3 position,Vector3 size,Color color,string label,int value=0,bool dream=false,PrimitiveType shape=PrimitiveType.Cube,bool solid=false)
    {
        var g=GameObject.CreatePrimitive(shape);g.name=id;g.transform.SetParent(root.transform,true);g.transform.position=position;g.transform.localScale=size;
        var parentScale=root.transform.lossyScale;g.transform.localScale=new Vector3(size.x/parentScale.x,size.y/parentScale.y,size.z/parentScale.z);
        var renderer=g.GetComponent<Renderer>();renderer.material=new Material(Shader.Find("Standard"));renderer.material.color=color;
        var collider=g.GetComponent<Collider>();if(collider!=null)collider.enabled=solid;
        var t=new GameObject("Label");t.transform.SetParent(g.transform,false);t.transform.position=position+Vector3.up*(Mathf.Abs(size.y)*.65f+.25f);t.transform.localScale=new Vector3(1/Mathf.Max(.01f,size.x),1/Mathf.Max(.01f,size.y),1/Mathf.Max(.01f,size.z));var tm=t.AddComponent<TextMesh>();tm.text=label;tm.fontSize=48;tm.characterSize=.12f;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=Color.white;
        var prop=new Prop{id=id,go=g,label=tm,value=value,pos=position,dream=dream};props.Add(prop);return prop;
    }
    private void Build()
    {
        if(roomRoot!=null || maze==null || forest==null)return;
        roomRoot=Root("Story - Room",transform);mazeRoot=Root("Story - Maze",maze.transform);forestRoot=Root("Story - Forest",forest.transform);
        // Existing room and levels remain intact. Positions are editable through StoryCampaign anchors.
        Vector3 r=Room;
        Vector3[] offsets={new Vector3(-2,0,1),new Vector3(1,0,-2),new Vector3(-3,0,-1),new Vector3(2,0,1),new Vector3(0,0,3)};
        for(int i=0;i<5;i++)Make(roomRoot,"cube"+i,r+offsets[i]+Vector3.up*.45f,Vector3.one*.55f,wood,""+(i+1),i);
        var door=M(new Vector3(10.768f,-11.678f,3.474f));
        Make(mazeRoot,"iceDoor",door+Vector3.up*1.1f,new Vector3(3.2f,3.6f,.55f),ice,"Ледяная дверь",0,true,PrimitiveType.Cube,true);
        for(int i=0;i<5;i++)Make(mazeRoot,"lock"+i,door+new Vector3((i-2)*.62f,1.35f,-.5f),Vector3.one*.46f,new Color(.17f,.36f,.56f),"?",i,true);
        Make(mazeRoot,"checkDoor",door+new Vector3(0,.35f,-.8f),new Vector3(1,.3f,.45f),Color.cyan,"E — открыть",0,true);
        Make(roomRoot,"photo",r+new Vector3(2,.5f,-1),new Vector3(.65f,.08f,.48f),new Color(.83f,.77f,.63f),"Ящик с фото");
        Make(roomRoot,"scissors",r+new Vector3(-1,.5f,2),new Vector3(.5f,.13f,.23f),Color.gray,"Ножницы");
        Make(roomRoot,"sendKey",r+new Vector3(2,.5f,2),new Vector3(.65f,.12f,.45f),wood,"Положить ключ");
        Make(roomRoot,"dancePad",r+new Vector3(-2,-.25f,-2),new Vector3(2.6f,.08f,2.6f),new Color(.13f,.18f,.31f),"Танцевальный коврик");
        for(int i=0;i<9;i++)Make(roomRoot,"roomCell"+i,r+new Vector3(-2+(i%3-1)*.8f,-.17f,-2+(i/3-1)*.8f),new Vector3(.73f,.08f,.73f),ice,(i+1).ToString(),i);
        // A self-contained elevated crossing course prevents an existing flat terrain from bypassing the puzzle.
        Vector3 start=forest.SpawnPoint+new Vector3(0,0,-7);
        Vector3 end=start+new Vector3(0,0,-29);
        float y=start.y+.25f;
        for(int i=0;i<3;i++){float z=start.z-i*10;Make(forestRoot,"bank"+i,new Vector3(start.x,y-.55f,z),new Vector3(5,1,3),wood,"",0,true,PrimitiveType.Cube,true);}
        for(int i=0;i<2;i++)Make(forestRoot,"bridge"+i,new Vector3(start.x,y-.16f,start.z-5-i*10),new Vector3(2.6f,.32f,7),ice,"Мост "+(i+1),i,true,PrimitiveType.Cube,true);
        for(int i=0;i<9;i++)Make(forestRoot,"dreamCell"+i,new Vector3(start.x+(i%3-1)*1.12f,y-.16f,start.z-22.1f-(i/3)*1.12f),new Vector3(1.05f,.32f,1.05f),ice,(i+1).ToString(),i,true,PrimitiveType.Cube,true);
        Make(forestRoot,"finishBank",new Vector3(end.x,y-.55f,end.z),new Vector3(5,1,6),wood,"",0,true,PrimitiveType.Cube,true);
        Make(forestRoot,"projection",end+Vector3.up*.7f,new Vector3(2.2f,2.2f,.4f),new Color(.24f,.16f,.3f),"Проекция комнаты",0,true);
        Make(forestRoot,"skin",end+new Vector3(1.6f,.7f,-1.2f),Vector3.one*.65f,new Color(.8f,.55f,.15f),"Скин",0,true,PrimitiveType.Sphere);
        Make(forestRoot,"dreamKey",end+new Vector3(-1.6f,.7f,-1.2f),new Vector3(.65f,.2f,.3f),Color.yellow,"Ключ",0,true);
        Make(forestRoot,"forestExit",end+new Vector3(0,.9f,-2),new Vector3(2.4f,2.8f,.45f),wood,"Ворота",0,true);
        for(int i=0;i<3;i++)Make(roomRoot,"pianoKey"+i,r+offsets[i]+new Vector3(.5f,.45f,.5f),new Vector3(.25f,.15f,.7f),Color.white,"Клавиша "+(i+1),i);
        Make(roomRoot,"hammer",r+offsets[3]+Vector3.up*.4f,new Vector3(.26f,.75f,.26f),wood,"Молоток");
        Make(roomRoot,"piano",r+new Vector3(-3,.7f,2),new Vector3(2.2f,1.4f,.7f),wood,"Пианино");
    }
    private void Update()
    {
        if(roomRoot==null)Build();
        if(roomRoot==null)return;
        var player=NetworkClient.localPlayer!=null?NetworkClient.localPlayer.GetComponent<PlayerSetup>():null;
        if(player!=null)
        {
            EnsureHud(player);
            UpdatePresentation(player);
            if(Input.GetKeyDown(KeyCode.E))
            {
                var nearest=Nearest(player);
                if(nearest!=null)player.GetComponent<StoryPlayerInput>()?.Request(nearest.id);
            }
        }
        foreach(var p in props)ApplyProp(p,player);
        if(isServer && sleep!=null)
        {
            if(Maze)
            {
                bool open=DreamController.Instance!=null && DreamController.Instance.IsColdOn;
                if(open&&!previousCold)GustUntil=NetworkTime.time+3;
                previousCold=open;Cold=Mathf.Clamp01(Cold+Time.deltaTime*(open?.027f:-.045f));Dust=Mathf.MoveTowards(Dust,Airflow?1:0,Time.deltaTime*.45f);
                if(Cold>=1){sleep.EndDream(false);return;}
            }
            if(Forest)ServerCells();
        }
    }
    private bool Visible(Prop p,PlayerSetup player)
    {
        if(p.id.StartsWith("cube"))return Maze && (cubeMask&(1<<p.value))==0;
        if(p.id.StartsWith("pianoKey"))return Repair && !pianoFixed && (keyMask&(1<<p.value))==0;
        if(p.id=="hammer")return Repair&&!hammerFound;
        if(p.id=="piano")return Repair;
        if(p.id=="photo")return Forest&&projectionSeen&&!photoFound;
        if(p.id=="scissors")return Forest&&photoFound&&!cutPhoto;
        if(p.id=="sendKey")return Forest&&cutPhoto&&!keySent;
        if(p.id=="dancePad"||p.id.StartsWith("roomCell"))return Forest&&bridgeProgress>=2&&danceProgress<dance.Length;
        if(p.id=="iceDoor"||p.id.StartsWith("lock")||p.id=="checkDoor")return Maze&&!mazeDoorOpen;
        if(p.id=="dreamKey")return Forest&&projectionSeen&&keySent&&!dreamKey;
        if(p.id=="skin")return Forest&&projectionSeen&&!skinFound;
        if(p.id=="projection")return Forest&&danceProgress>=dance.Length;
        if(p.id=="forestExit")return Forest&&projectionSeen&&!forestExitOpen;
        return Forest;
    }
    private void ApplyProp(Prop p,PlayerSetup player)
    {
        bool visible=Visible(p,player);
        if(p.go.activeSelf!=visible)p.go.SetActive(visible);
        if(!visible)return;
        if(p.id.StartsWith("lock"))p.label.text=symbolRu[entered/Pow5(p.value)%5];
        if(p.id.StartsWith("bridge") && p.id!="bridgeGuide")
        {
            bool active=DreamController.Instance!=null&&DreamController.Instance.TVMode==3;
            p.go.GetComponent<Renderer>().enabled=active;
            p.go.GetComponent<Collider>().enabled=active;
            p.label.gameObject.SetActive(active);
        }
        if(p.id.StartsWith("dreamCell"))
        {
            bool stable=Array.IndexOf(dance,p.value)>=0 && Array.IndexOf(dance,p.value)<danceProgress;
            bool next=danceProgress<dance.Length && dance[danceProgress]==p.value;
            p.go.GetComponent<Collider>().enabled=stable||(next&&roomCell==p.value);
            p.go.GetComponent<Renderer>().material.color=stable?Color.green:ice;
        }
        if(p.id=="projection")p.label.text="Молоток: возле дальней стороны комнаты";
        if(player!=null&&p.label!=null){var cam=Camera.main;if(cam!=null)p.label.transform.rotation=cam.transform.rotation;}
    }
    private Prop Nearest(PlayerSetup p)
    {
        if(p==null||p.PlayerTransform==null)return null;
        return props.Where(x=>Visible(x,p)&&x.dream==p.InDream&&x.go.activeInHierarchy&&!x.id.StartsWith("bank")&&!x.id.StartsWith("bridge")&&!x.id.StartsWith("dreamCell")&&!x.id.StartsWith("roomCell")&&x.id!="dancePad"&&x.id!="iceDoor").OrderBy(x=>Vector3.Distance(p.PlayerTransform.position,x.pos)).FirstOrDefault(x=>Vector3.Distance(p.PlayerTransform.position,x.pos)<3.2f);
    }
    [Server] public void Interact(PlayerSetup player,string id)
    {
        if(player==null||string.IsNullOrEmpty(id))return;
        if(roomRoot==null)Build();
        var p=props.Find(x=>x.id==id);
        if(p==null||!Visible(p,player)||p.dream!=player.InDream||Vector3.Distance(player.PlayerTransform.position,p.pos)>3.5f)return;
        var msg=player.GetComponent<PlayerMessageDisplay>();
        if(id.StartsWith("cube")&&Maze&&player.IsJoe){cubeMask|=1<<p.value;msg.ShowInfo("Кубик "+(p.value+1)+": "+symbolRu[Symbol(p.value)]);}
        else if(id.StartsWith("lock")&&Maze&&!player.IsJoe){int pow=Pow5(p.value);int old=entered/pow%5;entered+=(((old+1)%5)-old)*pow;}
        else if(id=="checkDoor"&&Maze&&!player.IsJoe){if(cubeMask==31 && entered==combination)mazeDoorOpen=true;else msg.ShowInfo("Неверная комбинация");}
        else if(id=="photo"&&Forest&&!player.IsJoe){photoFound=true;msg.ShowInfo("На фотографии изображён ключ.");}
        else if(id=="scissors"&&photoFound){cutPhoto=true;msg.ShowInfo("Ключ вырезан.");}
        else if(id=="sendKey"&&cutPhoto){keySent=true;msg.ShowInfo("Ключ появился во сне.");}
        else if(id=="projection"&&Forest&&danceProgress>=dance.Length){projectionSeen=true;msg.ShowInfo("Запомни: молоток в дальней части комнаты.");}
        else if(id=="skin"&&projectionSeen){skinFound=true;msg.ShowInfo("Скин найден!");}
        else if(id=="dreamKey"&&keySent&&projectionSeen){dreamKey=true;msg.ShowInfo("Ключ получен.");}
        else if(id=="forestExit"&&Forest&&bridgeProgress>=2&&danceProgress>=dance.Length&&projectionSeen&&skinFound&&dreamKey){forestExitOpen=true;sleep.EndDream(true);}
        else if(id.StartsWith("pianoKey")&&Repair){keyMask|=1<<p.value;msg.ShowInfo("Клавиши: "+CountBits(keyMask)+"/3");}
        else if(id=="hammer"&&Repair){hammerFound=true;msg.ShowInfo("Молоток найден");}
        else if(id=="piano"&&Repair){if(keyMask==7&&hammerFound){pianoFixed=true;msg.ShowInfo("Пианино починено. Ночь 3 разблокирована.");}else msg.ShowInfo("Нужны три клавиши и молоток.");}
    }
    private int CountBits(int value){int count=0;while(value!=0){count+=value&1;value>>=1;}return count;}
    [Server] public bool TryMusic()
    {
        if(NetworkTime.time<MusicCooldown)return false;
        MusicCooldown=NetworkTime.time+10;MusicUntil=NetworkTime.time+6;MusicPoint=(MusicPoint+1)%4;return true;
    }
    public Vector3 MusicPosition
    {
        get { Vector3[] points={M(new Vector3(-29.97f,-16.905f,73.275f)),M(new Vector3(-11.67f,-8.31f,46.87f)),M(new Vector3(22,1.7f,25.1f)),M(new Vector3(9.4f,-13.63f,2.559f))};return points[Mathf.Clamp(MusicPoint,0,3)]; }
    }
    [Server] private void ServerCells()
    {
        var sleeper=sleep.SleepingPlayer;if(sleeper==null)return;
        var room=NetworkServer.connections.Values.Where(c=>c.identity!=null).Select(c=>c.identity.GetComponent<PlayerSetup>()).FirstOrDefault(p=>p!=null&&p!=sleeper);
        if(room==null)return;
        Vector3 pos=sleeper.PlayerTransform.position;
        for(int i=0;i<2;i++){var b=props.Find(x=>x.id=="bridge"+i);if(b!=null&&bridgeProgress==i&&DreamController.Instance.TVMode==3&&Mathf.Abs(pos.x-b.pos.x)<2.5f&&pos.z<b.pos.z-2.6f&&pos.z>b.pos.z-6)bridgeProgress++;}
        if(bridgeProgress<2||danceProgress>=dance.Length)return;
        roomCell=Cell(room,false);dreamCell=Cell(sleeper,true);
        if(roomCell==dance[danceProgress]&&dreamCell==roomCell)danceProgress++;
    }
    private int Cell(PlayerSetup p,bool dream)
    {
        var pos=p.PlayerTransform.position;
        foreach(var x in props){if(!x.id.StartsWith(dream?"dreamCell":"roomCell"))continue;var d=pos-x.pos;if(Mathf.Abs(d.x)<.52f&&Mathf.Abs(d.z)<.52f&&Mathf.Abs(d.y)<2.2f)return x.value;}return -1;
    }
    private void EnsureHud(PlayerSetup p)
    {
        if(hud!=null)return;
        var g=new GameObject("Sleepy Joe Story HUD");var canvas=g.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30;var scaler=g.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
        var panel=new GameObject("Cold overlay");panel.transform.SetParent(g.transform,false);frostImage=panel.AddComponent<Image>();frostImage.raycastTarget=false;
        frostTexture=new Texture2D(128,128,TextureFormat.RGBA32,false);for(int yy=0;yy<128;yy++)for(int xx=0;xx<128;xx++){float u=xx/127f,v=yy/127f;float edge=1-Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v))*2;float n1=Mathf.PerlinNoise(u*32,v*32);float a=Mathf.Clamp01((edge-.45f)*2.1f)*(.45f+.55f*n1);frostTexture.SetPixel(xx,yy,new Color(1,1,1,a));}frostTexture.Apply();frostImage.sprite=Sprite.Create(frostTexture,new Rect(0,0,128,128),new Vector2(.5f,.5f));var rt=frostImage.rectTransform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var h=new GameObject("Objectives");h.transform.SetParent(g.transform,false);hud=h.AddComponent<Text>();hud.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");hud.fontSize=25;hud.color=Color.white;hud.raycastTarget=false;hud.alignment=TextAnchor.UpperLeft;rt=hud.rectTransform;rt.anchorMin=new Vector2(0,1);rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(35,-35);rt.sizeDelta=new Vector2(1050,250);
        var outline=h.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=Color.black;outline.effectDistance=new Vector2(2,-2);
        breathing=g.AddComponent<AudioSource>();breathing.loop=true;breathing.playOnAwake=false;breathing.spatialBlend=0;
        int n=44100*3;var samples=new float[n];var rng=new System.Random(42);float noise=0;for(int i=0;i<n;i++){noise=.96f*noise+.04f*((float)rng.NextDouble()*2-1);float envelope=Mathf.Pow(Mathf.Max(0,Mathf.Sin(i/(float)n*Mathf.PI*2)),2);samples[i]=noise*envelope*.5f;}breathClip=AudioClip.Create("Cold breathing",n,1,44100,false);breathClip.SetData(samples,0);breathing.clip=breathClip;
    }
    private void UpdatePresentation(PlayerSetup p)
    {
        string line="";
        if(Maze)line=p.InDream?"ЛАБИРИНТ • холод "+Mathf.RoundToInt(Cold*100)+"%\n"+(mazeDoorOpen?"Найди выход":"Открой дверь: пять фигур"):"ЛАБИРИНТ • Джо\nНайди пять кубиков и сообщи фигуры Лине";
        if(Maze&&!p.InDream&&cubeMask!=0){line+="\n";for(int i=0;i<5;i++)if((cubeMask&(1<<i))!=0)line+=(i+1)+": "+symbolRu[Symbol(i)]+"  ";}
        if(Forest)line=p.InDream?"ЛЕС • мосты "+bridgeProgress+"/2 • танец "+danceProgress+"/"+dance.Length+"\n"+(projectionSeen?"Найди скин и ключ":"Найди проекцию комнаты"):"ЛЕС • Лина\n"+(bridgeProgress>=2&&danceProgress<dance.Length?"Коврик: следующая ячейка "+(dance[danceProgress]+1):"Переключай телевизор и помоги Джо найти ключ");
        if(Repair)line=pianoFixed?"Пианино починено • Ночь 3 разблокирована":"РЕМОНТ ПИАНИНО • клавиши "+CountBits(keyMask)+"/3 • молоток "+(hammerFound?"найден":"не найден");
        var nearest=Nearest(p);if(nearest!=null)line+="\n[E] "+nearest.label.text;
        hud.text=line;
        float cold=p.InDream&&Maze?Cold:0;float dust=p.InDream&&Maze?Dust:0;
        frostImage.color=new Color(.65f,.85f,.97f,Mathf.Max(cold*cold*.9f,dust*.5f));
        if(cold>.4f && !coldAudioActive){coldAudioActive=true;coldFilters=FindObjectsOfType<AudioSource>().Where(a=>a!=breathing).Select(a=>{var f=a.gameObject.AddComponent<AudioLowPassFilter>();return f;}).ToArray();}if(coldAudioActive&&coldFilters!=null){foreach(var f in coldFilters)if(f!=null)f.cutoffFrequency=Mathf.Lerp(22000,900,Mathf.InverseLerp(.4f,1,cold));if(cold<=.4f){foreach(var f in coldFilters)if(f!=null)Destroy(f);coldAudioActive=false;}}
        if(cold>.4f){if(!breathing.isPlaying)breathing.Play();breathing.volume=Mathf.InverseLerp(.4f,1,cold)*.5f;breathing.pitch=1+cold*.2f;}else if(breathing.isPlaying)breathing.Stop();
    }
}
