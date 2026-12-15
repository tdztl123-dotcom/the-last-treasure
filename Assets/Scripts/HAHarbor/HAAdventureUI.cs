using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Page = HAAdventureFlow.Page;

public sealed partial class HAAdventureUI : MonoBehaviour
{
    private static readonly Color Ink = new Color32(52, 37, 28, 255);
    private static readonly Color Cream = new Color32(255, 244, 215, 255);
    private static readonly Color Gold = new Color32(255, 192, 47, 255);
    private static readonly Color Blue = new Color32(32, 125, 179, 255);
    private static readonly Color Sea = new Color32(10, 54, 66, 255);
    private readonly Dictionary<Page, GameObject> pages = new Dictionary<Page, GameObject>();
    private readonly Dictionary<Page, Button> focus = new Dictionary<Page, Button>();
    private HAAdventureFlow flow;
    private RectTransform canvasRect, board;
    private RawImage backdrop;
    private Image veil, healthOutline;
    private Image healthFill;
    private Sprite healthFillSprite;
    private RawImage portrait;
    private Texture normalPortrait, lowPortrait;
    private int displayedHealth = -1;
    private int displayedBaseHealth;
    private static readonly Color HealthCream = new Color32(255, 246, 221, 255);
    private static readonly Color HealthRed = new Color32(229, 56, 60, 255);
    private Text hp, quest, sound;
    private RectTransform interactionPrompt;
    private Text interactionAction;
    private Button continueButton;
    private Font font;
    private Sprite rounded;
    private Texture2D roundedTexture;

    public void Initialize(HAAdventureFlow owner)
    {
        flow = owner;
        font = Resources.Load<Font>("HAHarbor/Body");
        var canvas = new GameObject("Harbour UI", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.transform.SetParent(transform, false);
        canvasRect = (RectTransform)canvas.transform;
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 50;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1440, 1024);
        scaler.matchWidthOrHeight = .5f;
        rounded = MakeRoundedSprite();
        backdrop = Stretch("Backdrop", canvasRect).gameObject.AddComponent<RawImage>();
        backdrop.raycastTarget = false;
        veil = Stretch("Tint", canvasRect).gameObject.AddComponent<Image>();
        veil.raycastTarget = false;
        board = Rect("Design",canvasRect,0,0,1440,1024);
        board.anchorMin = board.anchorMax = board.pivot = new Vector2(.5f,.5f);
        board.anchoredPosition = Vector2.zero;
        foreach (Page page in System.Enum.GetValues(typeof(Page)))
            pages[page] = Stretch(page.ToString(), page == Page.Playing ? canvasRect : board).gameObject;
        BuildMenu();
        BuildMap();
        BuildHud();
        BuildInteractionPrompt();
        InitializeEnemyHealthBars();
        BuildResults();
        Resize();
    }

    private RectTransform P(Page p) => (RectTransform)pages[p].transform;
    private static RectTransform Stretch(string name, Transform parent)
    {
        var r = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(parent,false);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }
    private static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var r = Stretch(name,parent);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0,1);
        r.anchoredPosition = new Vector2(x,-y); r.sizeDelta = new Vector2(w,h);
        return r;
    }

    private Sprite MakeRoundedSprite()
    {
        const int size = 32;
        roundedTexture = new Texture2D(size,size,TextureFormat.RGBA32,false);
        roundedTexture.wrapMode = TextureWrapMode.Clamp;
        for(int y=0;y<size;y++) for(int x=0;x<size;x++)
        {
            float dx=Mathf.Max(0,Mathf.Abs(x-15.5f)-4f);
            float dy=Mathf.Max(0,Mathf.Abs(y-15.5f)-4f);
            roundedTexture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(12f-Mathf.Sqrt(dx*dx+dy*dy))));
        }
        roundedTexture.Apply();
        return Sprite.Create(roundedTexture,new Rect(0,0,size,size),Vector2.one*.5f,
            100,0,SpriteMeshType.FullRect,new Vector4(14,14,14,14));
    }
    private Image Panel(string name,Transform parent,float x,float y,float w,float h,Color color)
    {
        var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
        image.sprite=rounded; image.type=Image.Type.Sliced; image.color=color; image.raycastTarget=false;
        return image;
    }
    private Text Label(string name,Transform parent,string value,float x,float y,float w,float h,int size,Color color,
        TextAnchor align=TextAnchor.MiddleCenter)
    {
        var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();
        t.font=font; t.text=value; t.color=color; t.fontSize=size; t.fontStyle=FontStyle.Bold;
        t.alignment=align; t.raycastTarget=false;
        return t;
    }
    private RawImage Art(string key,Transform parent,float x,float y,float w,float h)
    {
        var a=Rect(key,parent,x,y,w,h).gameObject.AddComponent<RawImage>();
        a.texture=Resources.Load<Texture2D>("HAHarbor/"+key); a.raycastTarget=false;
        return a;
    }
    private static Button Bind(Graphic target,UnityAction action)
    {
        target.raycastTarget=true;
        var b=target.gameObject.AddComponent<Button>(); b.targetGraphic=target;
        var colors=b.colors; colors.highlightedColor=new Color(1,.9f,.71f);
        colors.selectedColor=new Color(1,.94f,.80f); colors.pressedColor=new Color(.75f,.72f,.65f);
        colors.disabledColor=new Color(.62f,.62f,.62f,.72f); b.colors=colors;
        b.onClick.AddListener(() =>
        {
            HarborAudio.PlayClick(b.gameObject);
            action.Invoke();
        });
        return b;
    }
    private Button Button(string name,Transform parent,string caption,float x,float y,float w,float h,
        UnityAction action,bool primary=false)
    {
        var frame=Panel(name+" border",parent,x,y,w,h,Ink);
        var face=Panel(name,frame.transform,3,3,w-6,h-9,primary?Gold:Blue);
        Label("Label",face.transform,caption,4,0,w-14,h-10,Mathf.Min(26,(int)(h*.41f)),primary?Ink:Color.white);
        return Bind(face,action);
    }

    private void BuildMenu()
    {
        var intro=P(Page.Opening);
        Art("Logo",intro,325,122,790,433);
        focus[Page.Opening]=Button("EnterMenu",intro,"VÀO MENU",500,840,440,80,()=>flow.Show(Page.Menu),true);
        var menu=P(Page.Menu);
        Art("Logo",menu,392,38,656,360);
        focus[Page.Menu]=Bind(Art("Start",menu,542,448,356,86),()=>flow.Show(Page.Map));
        continueButton=Bind(Art("Continue",menu,550,546,340,78),()=>flow.Show(Page.Map));
        Bind(Art("Settings",menu,550,640,340,78),flow.Settings);
        Bind(Art("Quit",menu,550,734,340,78),flow.Quit);
        var settings=P(Page.Settings);
        var card=Panel("SettingsCard",settings,460,284,520,436,Cream).transform;
        Label("Title",card,"CÀI ĐẶT",35,32,450,75,44,Ink);
        var toggle=Button("Sound",card,"",55,165,410,78,flow.ToggleSound,true);
        sound=toggle.GetComponentInChildren<Text>();
        focus[Page.Settings]=toggle;
        Button("Back",card,"QUAY LẠI",55,270,410,76,flow.Back);
        Label("Audio Credits", card, "Pirate tavern loop · Emma Andersson (Emma_MA)\nPirate Pack Vol 1 · JC Sounds  |  CC BY 4.0",
            25, 362, 470, 57, 15, Ink);
        var pause=P(Page.Pause);
        var box=Panel("PauseCard",pause,465,250,510,520,Cream).transform;
        Label("Title",box,"TẠM DỪNG",30,35,450,80,48,Ink);
        focus[Page.Pause]=Button("Resume",box,"TIẾP TỤC",65,160,380,76,flow.Back,true);
        Button("Settings",box,"CÀI ĐẶT",65,253,380,76,flow.Settings);
        Button("ReturnMap",box,"VỀ BẢN ĐỒ",65,346,380,76,()=>flow.Replay(Page.Map));
    }

    private void BuildMap()
    {
        BuildIslandMap(P(Page.Map));
        var area = P(Page.Region);
        var prefab = Resources.Load<GameObject>("HAHarbor/IslandBriefing/Island4Details");
        var details = Instantiate(prefab, area, false);
        details.name = "Island 4 Briefing";
        foreach (var button in details.GetComponentsInChildren<Button>(true))
        {
            if (button.name == "Back" || button.name == "StartJourney")
                button.onClick.AddListener(() => HarborAudio.PlayClick(button.gameObject));
            if (button.name == "Back") button.onClick.AddListener(flow.Back);
            if (button.name == "StartJourney")
            {
                button.onClick.AddListener(() => flow.Show(Page.Playing));
                focus[Page.Region] = button;
            }
        }
    }

    private void BuildHud()
    {
        var hud=P(Page.Playing);
        var status = Rect("HUD Health Bar", hud, 22, 18, 500, 125);
        healthOutline = Panel("Plate border", status, 68, 30, 429, 56, HealthCream);
        healthOutline.pixelsPerUnitMultiplier = .40f;
        var plate = Panel("Plate", healthOutline.transform, 2, 2, 425, 52, new Color32(59, 30, 12, 255));
        plate.pixelsPerUnitMultiplier = .43f;
        Art("HealthHeart", status, 142, 44, 28, 28);
        var track = Panel("Health track", status, 185, 48, 194, 20, HealthCream);
        track.pixelsPerUnitMultiplier = 1.4f;
        var fillTexture = Resources.Load<Texture2D>("HAHarbor/HealthFill");
        healthFillSprite = Sprite.Create(fillTexture, new Rect(0, 0, fillTexture.width, fillTexture.height),
            new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(10, 0, 10, 0));
        healthFill = Rect("HealthFill", track.transform, 0, 0, 194, 20).gameObject.AddComponent<Image>();
        healthFill.sprite = healthFillSprite;
        healthFill.type = Image.Type.Sliced;
        healthFill.raycastTarget = false;
        hp = Label("HealthValue", status, "", 390, 39, 102, 38, 21, Color.white);
        portrait = Art("HealthPortrait", status, 0, 0, 120, 125);
        normalPortrait = portrait.texture;
        lowPortrait = Resources.Load<Texture2D>("HAHarbor/HealthPortraitLow");
        var banner=Panel("Mission",hud,24,153,488,58,Sea);
        quest=Label("Objective",banner.transform,"",15,2,458,54,20,Cream,TextAnchor.MiddleLeft);
        var pause=Button("Pause",hud,"Ⅱ",0,22,66,64,()=>flow.Show(Page.Pause));
        var r=(RectTransform)pause.transform.parent;
        r.anchorMin=r.anchorMax=r.pivot=Vector2.one; r.anchoredPosition=new Vector2(-24,-22);
    }
    private void BuildInteractionPrompt()
    {
        var brown = new Color32(59, 30, 12, 255);
        interactionPrompt = Rect("Interaction Prompt", P(Page.Playing), 0, 0, 170, 62);
        interactionPrompt.anchorMin = interactionPrompt.anchorMax = interactionPrompt.pivot = new Vector2(1f, .3f);
        interactionPrompt.anchoredPosition = new Vector2(-28f, 0f);

        var shadow = Panel("Gold edge", interactionPrompt, 0, 4, 170, 58, new Color32(218, 154, 65, 255));
        shadow.pixelsPerUnitMultiplier = .5f;
        var border = Panel("Brown border", interactionPrompt, 0, 0, 170, 58, brown);
        border.pixelsPerUnitMultiplier = .5f;
        var face = Panel("Cream face", interactionPrompt, 3, 3, 164, 52, HealthCream);
        face.pixelsPerUnitMultiplier = .55f;
        var keycap = Panel("Keycap", interactionPrompt, 11, 11, 36, 36, brown);
        Label("Interaction Key", keycap.transform, "E", 0, 0, 36, 36, 23, HealthCream);
        interactionAction = Label("Interaction Action", interactionPrompt, "", 57, 0, 101, 58, 19,
            brown, TextAnchor.MiddleLeft);
        interactionPrompt.gameObject.SetActive(false);
    }

    internal void ShowInteractionPrompt(string action)
    {
        bool visible = !string.IsNullOrEmpty(action);
        if (visible && interactionAction.text != action)
            interactionAction.text = action;
        if (interactionPrompt.gameObject.activeSelf != visible)
            interactionPrompt.gameObject.SetActive(visible);
    }

    private void BuildResults()
    {
        foreach (var page in new[] {Page.Victory,Page.Defeat})
        {
            bool win=page==Page.Victory;
            var p=P(page);
            var card=Panel("Result",p,375,286,690,405,Cream).transform;
            Label("Title",card,win?"HOÀN THÀNH KHU VỰC":"THẤT BẠI",20,44,650,88,47,win?Sea:new Color32(170,52,42,255));
            Label("Summary",card,win?"Bạn đã mở cổng thị trấn, tìm được chìa khóa và mở rương ở bến cảng.":"Thuyền trưởng đã hết máu. Hãy thử lại hành trình.",45,166,600,125,29,Ink);
            focus[page]=Button("Replay",p,win?"CHƠI LẠI":"THỬ LẠI",377,728,326,86,()=>flow.Replay(Page.Playing),true);
            Button("ReturnMap",p,"VỀ BẢN ĐỒ",737,728,326,86,()=>flow.Replay(Page.Map));
        }
    }

    public void Display(Page page)
    {
        foreach(var pair in pages) pair.Value.SetActive(pair.Key==page);
        bool world=page==Page.Playing || page==Page.Pause || page==Page.LocalMap;
        bool hasFullPanel = page == Page.Map || page == Page.Region;
        backdrop.enabled = !world && !hasFullPanel;
        if (backdrop.enabled) backdrop.texture=Resources.Load<Texture2D>("HAHarbor/"+
            (page==Page.Victory||page==Page.Defeat?"Adventure":"Harbor"));
        veil.enabled=page!=Page.Playing;
        veil.color=hasFullPanel?Sea:page==Page.Defeat?new Color(.17f,.07f,.04f,.78f):
            page==Page.Victory||page==Page.Pause||page==Page.LocalMap?new Color(.02f,.17f,.20f,.66f):new Color(0,.12f,.2f,.20f);
        continueButton.interactable=flow.Completed;
        if (page == Page.Map) UpdateIslandMap();
        if (page == Page.LocalMap) UpdateTownChecklist();
        RefreshSound();
        Resize();
        if(focus.TryGetValue(page,out var first)) first.Select();
    }
    public void RefreshSound() {sound.text=flow.Muted?"ÂM THANH   ·   TẮT":"ÂM THANH   ·   BẬT";}
    public void Hud(int health,int initial,string objective)
    {
        if (health != displayedHealth || initial != displayedBaseHealth)
        {
            displayedHealth = health;
            displayedBaseHealth = initial;
            float fraction = Mathf.Clamp01((float)health / Mathf.Max(1, initial));
            bool low = fraction <= .20f;
            hp.text = health + "/" + initial;
            healthFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 194f * fraction);
            healthFill.enabled = fraction > 0;
            portrait.texture = low ? lowPortrait : normalPortrait;
            healthOutline.color = low ? HealthRed : HealthCream;
        }
        if (quest.text != objective) quest.text = objective;
    }
    private Vector2 lastSize;
    private void LateUpdate()
    {
        if(canvasRect!=null && canvasRect.rect.size!=lastSize) Resize();
        UpdateEnemyHealthBars();
        UpdateTownMap();
    }
    private void Resize()
    {
        lastSize=canvasRect.rect.size;
        if(lastSize.x<=0||lastSize.y<=0) return;
        board.localScale=Vector3.one*Mathf.Min(lastSize.x/1440f,lastSize.y/1024f);
        if(backdrop.texture==null) return;
        float ratio=(float)backdrop.texture.width/backdrop.texture.height;
        float view=lastSize.x/lastSize.y;
        float w=Mathf.Min(1,view/ratio),h=Mathf.Min(1,ratio/view);
        backdrop.uvRect=new Rect((1-w)*.5f,(1-h)*.5f,w,h);
    }
    private void OnDestroy()
    {
        UnsubscribeEnemyHealthBars();
        TearDownTownMap();
        if (healthFillSprite != null) Destroy(healthFillSprite);
        if(rounded!=null) Destroy(rounded);
        if(roundedTexture!=null) Destroy(roundedTexture);
    }
}
