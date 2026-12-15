using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PirateSurvival
{
    /// <summary>
    /// HUD tối giản theo Figma "Toon UI Kit":
    /// góc trái trên: thanh máu + dòng vũ khí / đạn / băng / tiến độ;
    /// giữa dưới: lời nhắc tương tác và thông báo; góc trái dưới: phím điều khiển.
    /// Bảng dẫn đường nằm ở IslandGuide. Chỉ còn các bảng: câu đố, ghi chú, tạm dừng.
    /// </summary>
    public class IslandHUD : MonoBehaviour
    {
        public Font font;public Sprite art;public SurvivorInteractor interactor;
        public Sprite[] itemIcons=new Sprite[14];
        public static readonly string[] IconIds={"berry","water","bandage","ammo","fiber","wood","powder","coin","anchor","moon","skull","library","north","treasure"};
        Canvas canvas;RectTransform root;GameObject bagPanel,journalPanel;bool journalShown;Text[] journalRows;GameObject puzzlePanel,pausePanel,cluePanel,actionPanel,controlsPanel;
        Image weaponIcon;IslandMinimap minimap;int helpTab=3,styledTab=-1;Text helpBody;GameObject helpText,helpMap,helpJournal;Button[] tabButtons;Text prompt,toast,puzzleTitle,puzzleDesc,puzzleClue,clueBody,actionLabel,hpText,ammoText,bandageText,progressText,weaponText;
        Image hpFill,actionFill,promptBg;
        Button[] choices=new Button[3];Text[] choiceTexts=new Text[3];Button check,fireA,fireB;
        IslandItemUse itemUse;
        readonly List<Text> enemyLabels=new List<Text>();float refreshAt,shownHealth=-1;
        const float HpWidth=170;

        void Start()
        {
            var s=IslandSession.Main;
            canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=50;
            gameObject.AddComponent<GraphicRaycaster>();var scale=gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1920,1080);scale.matchWidthOrHeight=.5f;root=GetComponent<RectTransform>();
            font=ToonUI.Font;
            itemUse=s.player.GetComponent<IslandItemUse>();

            // ---- Góc trái trên (theo Figma "Màn hình chơi"): chân dung + thanh máu ----
            var hp=Pill(root,new Vector2(0,1),new Vector2(88,-37),new Vector2(350,52));
            Img("Tim",hp,new Vector2(0,.5f),new Vector2(36,0),new Vector2(30,28),ToonUI.Heart,ToonUI.Red);
            var track=Img("Rãnh máu",hp,new Vector2(0,.5f),new Vector2(72,0),new Vector2(HpWidth,20),null,Color.white);ToonUI.Shape(track,ToonUI.Track,ToonUI.Cream,10,2,false);
            hpFill=Img("Máu",track.rectTransform,new Vector2(0,.5f),new Vector2(2,0),new Vector2(HpWidth-4,16),null,Color.white);ToonUI.Shape(hpFill,ToonUI.Red,new Color(0,0,0,0),8,0,false);
            hpText=Text(hp,new Vector2(1,.5f),new Vector2(-16,0),new Vector2(96,40),22,ToonUI.Cream,TextAnchor.MiddleRight);
            var ring=Img("Viền chân dung",root,new Vector2(0,1),new Vector2(20,-20),new Vector2(86,86),ToonUI.Circle,ToonUI.Gold);ring.preserveAspect=false;ring.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(0,-4);
            var face=Img("Mặt nạ",ring.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(76,76),ToonUI.Circle,Color.white);face.preserveAspect=false;face.gameObject.AddComponent<Mask>().showMaskGraphic=true;face.color=new Color(.2f,.8f,.88f);
            Img("Chân dung",face.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(84,84),IslandMinimap.Load("portrait_raw"),Color.white);

            // ---- Dòng phụ: vũ khí / đạn • băng • tiến độ câu đố ----
            var info=Pill(root,new Vector2(0,1),new Vector2(118,-86),new Vector2(350,40));
            weaponIcon=Img("Vũ khí",info,new Vector2(0,.5f),new Vector2(14,0),new Vector2(26,26),IslandMinimap.Load("icon_sword"),Color.white);
            weaponText=Text(info,new Vector2(0,.5f),new Vector2(42,0),new Vector2(60,30),15,ToonUI.Gold,TextAnchor.MiddleLeft);
            Img("Đạn",info,new Vector2(0,.5f),new Vector2(100,0),new Vector2(26,26),IconFor("ammo"),Color.white);
            ammoText=Text(info,new Vector2(0,.5f),new Vector2(128,0),new Vector2(80,30),17,ToonUI.Cream,TextAnchor.MiddleLeft);
            Img("Băng",info,new Vector2(0,.5f),new Vector2(204,0),new Vector2(26,26),IconFor("bandage"),Color.white);
            bandageText=Text(info,new Vector2(0,.5f),new Vector2(232,0),new Vector2(40,30),17,ToonUI.Cream,TextAnchor.MiddleLeft);
            Img("Tiến độ",info,new Vector2(0,.5f),new Vector2(270,0),new Vector2(26,26),IslandMinimap.Load("icon_treasure"),Color.white);
            progressText=Text(info,new Vector2(0,.5f),new Vector2(298,0),new Vector2(50,30),17,ToonUI.Cream,TextAnchor.MiddleLeft);
            info.gameObject.SetActive(false); // đã bỏ theo yêu cầu (xem trong túi đồ)

            // ---- Góc phải trên: minimap + nút tạm dừng ----
            minimap=gameObject.AddComponent<IslandMinimap>();minimap.BuildMini(root,font);

            // ---- Phím điều khiển: gọn ở góc trái dưới ----
            controlsPanel=new GameObject("Phím (đã bỏ)");controlsPanel.transform.SetParent(root,false);

            // ---- Lời nhắc tương tác + thông báo (giữa dưới) ----
            var pr=Pill(root,new Vector2(.5f,0),new Vector2(0,104),new Vector2(560,46));promptBg=pr.GetComponent<Image>();
            prompt=Text(pr,new Vector2(.5f,.5f),Vector2.zero,new Vector2(540,40),21,ToonUI.Gold,TextAnchor.MiddleCenter);
            toast=Text(root,new Vector2(.5f,0),new Vector2(0,162),new Vector2(900,36),20,Color.white,TextAnchor.MiddleCenter);ToonUI.Outline(toast);

            // ---- Thanh băng bó ----
            actionPanel=Pill(root,new Vector2(.5f,0),new Vector2(0,212),new Vector2(380,58)).gameObject;
            actionLabel=Text(actionPanel.transform,new Vector2(.5f,1),new Vector2(0,-6),new Vector2(360,26),18,ToonUI.Gold,TextAnchor.MiddleCenter);
            var at=Img("Rãnh",actionPanel.transform,new Vector2(.5f,0),new Vector2(0,12),new Vector2(330,10),null,Color.white);ToonUI.Shape(at,ToonUI.Track,ToonUI.Cream,5,1,false);
            actionFill=Img("Tiến độ",at.rectTransform,new Vector2(0,.5f),Vector2.zero,new Vector2(0,10),null,Color.white);ToonUI.Shape(actionFill,ToonUI.Gold,new Color(0,0,0,0),5,0,false);
            actionPanel.SetActive(false);

            // ---- Tác giả (nhỏ, góc phải dưới) ----
            var credit=Text(root,new Vector2(1,0),new Vector2(-20,14),new Vector2(420,26),15,new Color(1,.95f,.85f,.8f),TextAnchor.LowerRight);credit.text="NguyenThiKimAnh_2023601223";credit.name="AuthorCredit";ToonUI.Outline(credit,.6f);

            // ---- Bảng câu đố (thẻ kem) ----
            puzzlePanel=Card(root,new Vector2(.5f,.5f),Vector2.zero,new Vector2(900,560));var pp=puzzlePanel.transform;
            puzzleTitle=Text(pp,new Vector2(0,1),new Vector2(32,-26),new Vector2(836,44),30,ToonUI.Orange,TextAnchor.UpperLeft);
            puzzleDesc=Text(pp,new Vector2(0,1),new Vector2(32,-80),new Vector2(836,130),21,ToonUI.Brown,TextAnchor.UpperLeft);
            var clueBox=Img("Gợi ý",pp,Vector2.zero,new Vector2(32,104),new Vector2(836,120),null,Color.white);ToonUI.Shape(clueBox,ToonUI.CreamDark,ToonUI.Brown,16,3,false);
            puzzleClue=Text(clueBox.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(800,104),18,ToonUI.Brown,TextAnchor.MiddleLeft);
            for(int i=0;i<3;i++){int k=i;choices[i]=Btn("Choice",pp,Vector2.zero,new Vector2(32+i*282,250),new Vector2(270,58),"",ToonUI.ButtonKind.Blue,()=>{if(s.openPuzzle!=null)s.openPuzzle.Select(k);Refresh();});choiceTexts[i]=choices[i].GetComponentInChildren<Text>();}
            check=Btn("Check",pp,Vector2.zero,new Vector2(32,30),new Vector2(200,54),"Kiểm tra",ToonUI.ButtonKind.Yellow,()=>{if(s.openPuzzle!=null)s.openPuzzle.Check();Refresh();});
            fireA=Btn("FireA",pp,Vector2.zero,new Vector2(248,30),new Vector2(190,54),"Bắn pháo I",ToonUI.ButtonKind.Yellow,()=>s.openPuzzle.FireCannon(0));
            fireB=Btn("FireB",pp,Vector2.zero,new Vector2(454,30),new Vector2(190,54),"Bắn pháo II",ToonUI.ButtonKind.Yellow,()=>s.openPuzzle.FireCannon(1));
            Btn("Close",pp,new Vector2(1,0),new Vector2(-32,30),new Vector2(190,54),"Trở lại",ToonUI.ButtonKind.Red,()=>{s.openPuzzle=null;s.SetCursor();Refresh();});

            // ---- Ghi chú ----
            cluePanel=Card(root,new Vector2(.5f,.5f),Vector2.zero,new Vector2(820,460));
            clueBody=Text(cluePanel.transform,new Vector2(.5f,1),new Vector2(0,-30),new Vector2(760,320),23,ToonUI.Brown,TextAnchor.UpperLeft);
            Btn("Close",cluePanel.transform,new Vector2(.5f,0),new Vector2(0,28),new Vector2(320,56),"Đã hiểu",ToonUI.ButtonKind.Yellow,()=>{cluePanel.SetActive(false);s.JournalOpen=false;s.SetCursor();});
            cluePanel.SetActive(false);

            // ---- Tạm dừng ----
            pausePanel=Card(root,new Vector2(.5f,.5f),Vector2.zero,new Vector2(520,390));var pa=pausePanel.transform;
            Text(pa,new Vector2(.5f,1),new Vector2(0,-28),new Vector2(460,46),32,ToonUI.Orange,TextAnchor.MiddleCenter).text="TẠM DỪNG";
            Btn("Continue",pa,new Vector2(.5f,1),new Vector2(0,-104),new Vector2(420,58),"Tiếp tục",ToonUI.ButtonKind.Yellow,()=>{s.Paused=false;s.SetCursor();Refresh();});
            Btn("Save",pa,new Vector2(.5f,1),new Vector2(0,-174),new Vector2(420,58),"Lưu hành trình",ToonUI.ButtonKind.Blue,()=>{s.Save();s.Notify("Đã lưu hành trình");});
            Btn("Quality",pa,new Vector2(.5f,1),new Vector2(0,-244),new Vector2(420,58),"Đổi chất lượng hình ảnh",ToonUI.ButtonKind.Blue,CycleQuality);
            // Bấm 2 lần trong 3 giây để xác nhận, tránh bấm nhầm.
            Button wipe=null;float armed=-10;
            wipe=Btn("Reset",pa,new Vector2(.5f,1),new Vector2(0,-314),new Vector2(420,58),"Xóa dữ liệu, chơi lại",ToonUI.ButtonKind.Blue,()=>{
                if(Time.unscaledTime-armed<3f){s.ResetProgress();return;}
                armed=Time.unscaledTime;var t=wipe.GetComponentInChildren<Text>();if(t!=null)t.text="Bấm lần nữa để xóa hết";s.Notify("Bấm lần nữa để xóa toàn bộ tiến trình và chơi lại",3);
                StartCoroutine(ResetLabel(wipe));});

            BuildBag(root);BuildJournal(root);
            Refresh();
        }

        System.Collections.IEnumerator ResetLabel(Button b){yield return new WaitForSecondsRealtime(3);if(b!=null){var t=b.GetComponentInChildren<Text>();if(t!=null)t.text="Xóa dữ liệu, chơi lại";}}
        // ================= Helpers =================
        static void Place(RectTransform r,Vector2 anchor,Vector2 pos,Vector2 size){r.anchorMin=r.anchorMax=r.pivot=anchor;r.anchoredPosition=pos;r.sizeDelta=size;}
        Image Img(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,Sprite sprite,Color color)
        {var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);Place(g.GetComponent<RectTransform>(),anchor,pos,size);var im=g.GetComponent<Image>();im.sprite=sprite;im.color=color;im.preserveAspect=sprite!=null;im.raycastTarget=false;return im;}
        RectTransform Pill(Transform parent,Vector2 anchor,Vector2 pos,Vector2 size){var im=Img("Khung",parent,anchor,pos,size,null,Color.white);ToonUI.Shape(im,ToonUI.BrownSoft,ToonUI.Cream,24,4);return im.rectTransform;}
        GameObject Card(Transform parent,Vector2 anchor,Vector2 pos,Vector2 size){var im=Img("Bảng",parent,anchor,pos,size,null,Color.white);ToonUI.CreamCard(im);im.raycastTarget=true;return im.gameObject;}
        RectTransform Circle(Transform parent,Vector2 anchor,Vector2 pos,float size)
        {
            var ring=Img("Vòng",parent,anchor,pos,new Vector2(size,size),ToonUI.Circle,ToonUI.Gold);ring.preserveAspect=false;
            var mid=Img("Nền",ring.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(size-10,size-10),ToonUI.Circle,ToonUI.Cream);mid.preserveAspect=false;
            ring.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(0,-4);
            return mid.rectTransform;
        }
        Text Text(Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,int points,Color color,TextAnchor align)
        {
            var g=new GameObject("Chữ",typeof(RectTransform),typeof(Text));g.transform.SetParent(parent,false);Place(g.GetComponent<RectTransform>(),anchor,pos,size);
            var t=g.GetComponent<Text>();t.font=font;t.fontSize=points;t.color=color;t.alignment=align;t.raycastTarget=false;t.supportRichText=true;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.lineSpacing=1.05f;return t;
        }
        Button Btn(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,string label,ToonUI.ButtonKind kind,UnityEngine.Events.UnityAction action)
        {
            var im=Img(name,parent,anchor,pos,size,null,Color.white);im.raycastTarget=true;var b=im.gameObject.AddComponent<Button>();b.onClick.AddListener(action);
            var t=Text(im.transform,new Vector2(.5f,.5f),Vector2.zero,size-new Vector2(16,8),20,Color.white,TextAnchor.MiddleCenter);t.text=label;
            ToonUI.StyleButton(b,kind);return b;
        }
        // Giữ API cũ cho các script khác.
        public RectTransform Panel(string name,Transform parent,Vector2 p,Vector2 size,Color color){var im=Img(name,parent,Vector2.zero,p,size,null,color);im.rectTransform.pivot=Vector2.zero;return im.rectTransform;}
        public Text Label(string text,Transform parent,Vector2 p,Vector2 size,int points,Color color){var t=Text(parent,Vector2.zero,p,size,points,color,TextAnchor.UpperLeft);t.rectTransform.pivot=Vector2.zero;t.text=text;return t;}
        public Sprite IconFor(string id){for(int i=0;i<IconIds.Length;i++)if(IconIds[i]==id)return itemIcons!=null&&i<itemIcons.Length?itemIcons[i]:null;return null;}

        // ================= Cập nhật =================
        void Update()
        {
            if(canvas==null)return;var s=IslandSession.Main;if(s==null)return;
            HandleKeys(s);
            if(itemUse!=null&&actionPanel!=null){actionPanel.SetActive(itemUse.Busy&&!s.UIBlocked);if(itemUse.Busy){actionLabel.text=itemUse.ActionLabel;actionFill.rectTransform.sizeDelta=new Vector2(330*itemUse.Progress,10);}}
            // Thanh máu chạy mượt.
            float target=Mathf.Clamp01(s.player.health/s.config.maxHealth);if(shownHealth<0)shownHealth=target;shownHealth=Mathf.MoveTowards(shownHealth,target,Time.unscaledDeltaTime*1.5f);
            hpFill.rectTransform.sizeDelta=new Vector2((HpWidth-4)*shownHealth,16);hpFill.enabled=shownHealth>.01f;
            if(Time.unscaledTime>refreshAt){refreshAt=Time.unscaledTime+.1f;Refresh();}
            UpdateEnemyLabels();
        }
        public void Refresh()
        {
            if(canvas==null||IslandSession.Main==null)return;var s=IslandSession.Main;var p=s.player;
            if(!s.JournalOpen){cluePanel.SetActive(false);journalShown=false;}
            bagPanel.SetActive(s.InventoryOpen&&!s.Paused);if(s.InventoryOpen)RefreshBag(s);
            journalPanel.SetActive(s.JournalOpen&&journalShown&&!s.Paused);if(journalPanel.activeSelf)RefreshHelp(s);
            hpText.text=Mathf.CeilToInt(p.health)+"/"+Mathf.RoundToInt(s.config.maxHealth);
            int bag=s.inventory.Count("ammo");
            weaponText.text=p.combat.weapon==0?"KIẾM":p.combat.weapon==1?"SÚNG":"TAY";weaponIcon.sprite=IslandMinimap.Load(p.combat.weapon==1?"icon_pistol":"icon_sword");weaponIcon.color=p.combat.weapon<0?new Color(1,1,1,.4f):Color.white;
            ammoText.text=p.combat.magazine+"<size=15>/"+SurvivorCombat.MagazineSize+"</size> <color=#C9B48A><size=15>+"+bag+"</size></color>";
            bandageText.text="×"+s.inventory.Count("bandage");
            progressText.text=s.SolvedActive+"/5";
            toast.text=Time.unscaledTime<s.toastUntil?s.toast:"";
            string pt=interactor!=null&&interactor.nearest!=null&&!s.UIBlocked?interactor.nearest.Prompt:"";
            prompt.text=pt;promptBg.gameObject.SetActive(pt!="");
            controlsPanel.SetActive(false);
            pausePanel.SetActive(s.Paused);puzzlePanel.SetActive(s.openPuzzle!=null);
            var puzzleOpen=s.openPuzzle;
            if(puzzleOpen!=null)
            {
                puzzleTitle.text=puzzleOpen.title;puzzleDesc.text=puzzleOpen.Description;puzzleClue.text="<color=#C9711A>GỢI Ý</color>\n"+puzzleOpen.clue;
                for(int i=0;i<3;i++){choices[i].gameObject.SetActive(!puzzleOpen.id.StartsWith("P08")&&(!puzzleOpen.id.StartsWith("P04")||i<2));choiceTexts[i].text=puzzleOpen.Choice(i);choices[i].interactable=!puzzleOpen.Solved&&puzzleOpen.Unlocked;if(puzzleOpen.IsSequence&&puzzleOpen.mechanisms.Length>i)choices[i].interactable&=Vector3.Distance(p.transform.position,puzzleOpen.mechanisms[i].position)<3;}
                check.interactable=!puzzleOpen.Solved&&puzzleOpen.Unlocked;fireA.gameObject.SetActive(puzzleOpen.id.StartsWith("P04"));fireB.gameObject.SetActive(puzzleOpen.id.StartsWith("P04"));
            }
        }
        public void ShowClue(string title,string body){journalShown=false;IslandSession.Main.InventoryOpen=false;IslandSession.Main.JournalOpen=true;cluePanel.SetActive(true);clueBody.text="<size=30><color=#C9711A>"+title+"</color></size>\n\n"+body;IslandSession.Main.SetCursor();Refresh();}
        void CycleQuality(){int q=(QualitySettings.GetQualityLevel()+1)%Mathf.Max(1,QualitySettings.names.Length);QualitySettings.SetQualityLevel(q,true);QualitySettings.shadowDistance=q==0?35:q==1?60:90;IslandSession.Main.Notify("Chất lượng: "+QualitySettings.names[q]);}


        // ================= Túi đồ & sổ ghi chú (ẩn, mở bằng phím) =================
        static readonly string[] BagIds={"bandage","ammo","coin","anchor","moon","skull","library","north","treasure"};
        static readonly string[] BagInfo={
            "Hồi <b>35 máu</b>. Nhấn <color=#C9711A>Q</color> (hoặc 5) để băng bó, mất ~2 giây. Có thêm cạnh các câu đố và khi hạ kẻ địch.",
            "Đạn dự trữ. Súng chứa <b>5 viên</b>, nhấn <color=#C9711A>R</color> để nạp. Bắn pháo tốn 1 viên/phát. Túi đạn có cạnh mỗi câu đố.",
            "Phần thưởng của câu đố Ba ngọn lửa và Hai ấn dưới cổng đá. Đồ sưu tầm, không cần dùng.",
            "Phần thưởng câu đố <b>Cân hàng</b>. Một trong 3 ấn cần để mở <b>Phong ấn kho báu</b> (câu cuối).",
            "Phần thưởng câu đố <b>Vòng đá thủy triều</b>. Cần để mở <b>Phong ấn kho báu</b>.",
            "Phần thưởng câu đố <b>Pháo canh ngoài vịnh</b>. Cần để mở <b>Phong ấn kho báu</b>.",
            "Phần thưởng câu đố <b>Hải đồ thư viện</b>. Cần cùng Ấn đảo Bắc để giải <b>Hai ấn dưới cổng đá</b>.",
            "Phần thưởng câu đố <b>Dấu vết đảo Bắc</b>. Cần cùng Ấn thư viện để giải <b>Hai ấn dưới cổng đá</b>.",
            "Phần thưởng cuối cùng khi mở <b>Phong ấn kho báu</b> — có nó là bạn đã thắng!"};
        static readonly string[] JournalOrder=IslandSession.ActiveOrder;
        // Túi đồ dạng lưới ô như thiết kế ban đầu (HÀNH TRANG), phong cách Toon/Figma.
        const int BagCols=6,BagRowsN=4;
        Button[] bagSlots;Image[] bagSlotIcons;Text[] bagSlotCounts,bagSlotNames;int bagSelected=-1;
        Image bagDetailIcon;Text bagDetailName,bagDetailInfo,bagTitle;Button bagUse;
        void BuildBag(RectTransform parent)
        {
            var s=IslandSession.Main;
            bagPanel=Card(parent,new Vector2(.5f,.5f),Vector2.zero,new Vector2(1240,720));var t=bagPanel.transform;
            var head=Img("Tiêu đề",t,new Vector2(.5f,1),new Vector2(0,24),new Vector2(420,70),null,Color.white);ToonUI.Shape(head,ToonUI.Brown,ToonUI.Gold,22,4,false);
            Img("Icon",head.transform,new Vector2(0,.5f),new Vector2(26,0),new Vector2(42,42),IslandMinimap.Load("icon_bag"),Color.white);
            Text(head.transform,new Vector2(.5f,.5f),new Vector2(20,0),new Vector2(330,56),30,ToonUI.Gold,TextAnchor.MiddleCenter).text="HÀNH TRANG";
            bagTitle=Text(t,new Vector2(0,1),new Vector2(40,-62),new Vector2(760,30),17,ToonUI.Brown,TextAnchor.MiddleLeft);
            var close=Btn("Close",t,new Vector2(1,1),new Vector2(-26,-22),new Vector2(56,56),"",ToonUI.ButtonKind.Red,()=>{s.InventoryOpen=false;s.SetCursor();Refresh();});
            Img("X",close.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(30,30),IslandMinimap.Load("icon_close"),Color.white);

            // Lưới ô bên trái
            var grid=Img("Khung lưới",t,new Vector2(0,1),new Vector2(30,-102),new Vector2(760,580),null,Color.white);ToonUI.Shape(grid,ToonUI.BrownSoft,ToonUI.Brown,20,4,false);
            int n=BagCols*BagRowsN;bagSlots=new Button[n];bagSlotIcons=new Image[n];bagSlotCounts=new Text[n];bagSlotNames=new Text[n];
            for(int i=0;i<n;i++)
            {
                int k=i;var b=Btn("Slot_"+i,grid.transform,new Vector2(0,1),new Vector2(16+(i%BagCols)*123,-16-(i/BagCols)*140),new Vector2(115,132),"",ToonUI.ButtonKind.Cream,()=>{bagSelected=k;Refresh();});
                bagSlots[i]=b;
                bagSlotIcons[i]=Img("Ảnh",b.transform,new Vector2(.5f,1),new Vector2(0,-14),new Vector2(72,72),null,Color.white);
                bagSlotCounts[i]=Text(b.transform,new Vector2(1,1),new Vector2(-10,-8),new Vector2(60,26),18,ToonUI.Orange,TextAnchor.UpperRight);ToonUI.Outline(bagSlotCounts[i],.5f);
                bagSlotNames[i]=Text(b.transform,new Vector2(.5f,0),new Vector2(0,8),new Vector2(108,24),14,ToonUI.Brown,TextAnchor.MiddleCenter);
            }

            // Bảng chi tiết bên phải
            var det=Img("Chi tiết",t,new Vector2(1,1),new Vector2(-30,-102),new Vector2(400,580),null,Color.white);ToonUI.Shape(det,ToonUI.CreamDark,ToonUI.Brown,20,4,false);
            var iconBg=Img("Nền icon",det.transform,new Vector2(.5f,1),new Vector2(0,-24),new Vector2(150,150),ToonUI.Circle,ToonUI.Gold);iconBg.preserveAspect=false;
            var iconIn=Img("Nền",iconBg.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(136,136),ToonUI.Circle,ToonUI.Cream);iconIn.preserveAspect=false;
            bagDetailIcon=Img("Icon",iconIn.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(100,100),null,Color.white);
            bagDetailName=Text(det.transform,new Vector2(.5f,1),new Vector2(0,-188),new Vector2(360,40),26,ToonUI.Orange,TextAnchor.MiddleCenter);
            bagDetailInfo=Text(det.transform,new Vector2(.5f,1),new Vector2(0,-236),new Vector2(350,240),18,ToonUI.Brown,TextAnchor.UpperLeft);
            bagUse=Btn("Use",det.transform,new Vector2(.5f,0),new Vector2(0,22),new Vector2(300,56),"Dùng (Q)",ToonUI.ButtonKind.Yellow,()=>{if(itemUse!=null&&itemUse.Begin("bandage")){s.InventoryOpen=false;s.SetCursor();}Refresh();});
            bagPanel.SetActive(false);
        }
        void RefreshBag(IslandSession s)
        {
            var inv=s.inventory;int used=0;foreach(var st in inv.slots)if(st.amount>0)used++;
            bagTitle.text="<color=#C9711A>"+used+"</color> / "+bagSlots.Length+" ô   •   Súng: "+s.player.combat.magazine+" / "+SurvivorCombat.MagazineSize+" viên   •   Câu đố: "+s.solved.Count+" / 8";
            // Gom các ô có đồ lên đầu (không chừa ô trống giữa chừng).
            var items=new List<ItemStack>();foreach(var st in inv.slots)if(st.amount>0&&IslandItems.Get(st.id)!=null)items.Add(st);
            if(bagSelected>=items.Count)bagSelected=items.Count-1;if(bagSelected<0&&items.Count>0)bagSelected=0;
            for(int i=0;i<bagSlots.Length;i++)
            {
                var st=i<items.Count?items[i]:null;var info=st!=null?IslandItems.Get(st.id):null;
                bagSlotIcons[i].sprite=info!=null?IconFor(st.id):null;bagSlotIcons[i].enabled=info!=null;bagSlotIcons[i].preserveAspect=true;
                bagSlotCounts[i].text=info!=null&&st.amount>1?"×"+st.amount:"";
                bagSlotNames[i].text=info!=null?info.name:"";
                bagSlots[i].interactable=true;bagSlotIcons[i].transform.parent.GetComponent<Image>().color=info!=null?Color.white:new Color(1,1,1,.55f);
                var kind=i==bagSelected&&info!=null?ToonUI.ButtonKind.Yellow:ToonUI.ButtonKind.Cream;
                if(bagSlots[i].name!="Slot_"+i+"_"+kind){ToonUI.StyleButton(bagSlots[i],kind);bagSlots[i].name="Slot_"+i+"_"+kind;}
            }
            var sel=bagSelected>=0&&bagSelected<items.Count?items[bagSelected]:null;var sinfo=sel!=null?IslandItems.Get(sel.id):null;
            bagDetailIcon.enabled=sinfo!=null;bagDetailIcon.sprite=sinfo!=null?IconFor(sel.id):null;bagDetailIcon.preserveAspect=true;
            bagDetailName.text=sinfo!=null?sinfo.name:"Túi trống";
            int idx=sinfo!=null?System.Array.IndexOf(BagIds,sel.id):-1;
            bagDetailInfo.text=sinfo!=null?"Số lượng: <b>"+sel.amount+"</b>\n\n"+(idx>=0?BagInfo[idx]:"Vật phẩm dùng để giải câu đố."):"Nhặt đồ trên đường đi bằng phím E.";
            bagUse.gameObject.SetActive(sinfo!=null&&sel.id=="bandage");
            bagUse.interactable=s.player.health<s.config.maxHealth&&(itemUse==null||!itemUse.Busy);
        }
        static readonly string[] TabNames={"Cách chơi","Phím bấm","Bản đồ","Sổ ghi chú"};
        static readonly string[] TabIcons={"icon_info","icon_mouse","icon_map","icon_quest"};
        const string HowToPlay=
            "<color=#C9711A><b>MỤC TIÊU</b></color>\n"+
            "Giải <b>4 câu đố</b> theo thứ tự tùy ý (Kho hàng, Ba ngọn lửa, Vòng đá, Pháo canh). Mỗi câu cho một vật: <b>Chìa khóa đồng, Mỏ neo bạc, La bàn đá, Cờ đen</b>. Đủ 4 vật thì mở <b>cửa đá pháo đài</b> theo phù điêu trên cửa (E giữa cửa để xem), hạ <b>Thuyền trưởng bị nguyền</b> và mở rương kho báu.\n\n"+
            "<color=#C9711A><b>CÁCH CHƠI</b></color>\n"+
            "• Manh mối nằm trong môi trường: lời dặn, nhật ký, phiến đá cổ, chữ khắc trên vật. Nhấn <b>H</b> để bật gợi ý và chỉ đường, <b>K</b> để bật la bàn.\n"+
            "• Vật dùng được sẽ <b>sáng vàng</b> khi lại gần; vật sáng rõ nhất là vật nhấn <b>E</b>.\n"+
            "• Câu đố chơi bằng tay: <b>bê kiện</b>, <b>thắp lửa</b>, <b>xoay trụ đá</b>, <b>ngồi pháo</b> bắn, <b>gắn vật phẩm</b> vào cửa (đều bằng E).\n• Gợi ý: đọc <b>ghi chú</b> cạnh câu đố, bí thì nhấn <b>H</b> để có gợi ý cách nghĩ.\n"+
            "• Chỉ có <b>máu</b>: nhấn <b>Q</b> băng bó (+35). Hết máu thì hồi sinh ở trạm nghỉ gần nhất.\n"+
            "• Súng <b>5 viên</b>, <b>R</b> nạp. Túi đạn + băng có ở mỗi câu đố và rơi từ kẻ địch.\n\n"+
            "<color=#C9711A><b>MẸO BẮN</b></color>\n"+
            "Giữ <b>chuột phải</b> để ngắm qua vai; tâm ngắm <b>đỏ</b> là đang nhắm trúng. Bắn không ngắm sẽ tự nhắm kẻ địch gần trước mặt. Chi tiết: file HUONG_DAN_CHOI.md.";
        const string KeyHelp=
            "<color=#C9711A><b>DI CHUYỂN</b></color>\n"+
            "<b>W A S D</b>  đi lại      <b>Shift</b>  chạy nhanh      <b>Space</b>  nhảy / leo lên bờ      <b>F</b>  né\n\n"+
            "<color=#C9711A><b>CHIẾN ĐẤU</b></color>\n"+
            "<b>1</b>  cầm kiếm      <b>2</b>  cầm súng      <b>Chuột trái</b>  chém / bắn      <b>Chuột phải</b>  đỡ (kiếm) / ngắm qua vai (súng)      <b>R</b>  nạp đạn\n\n"+
            "<color=#C9711A><b>VẬT PHẨM & TƯƠNG TÁC</b></color>\n"+
            "<b>E</b>  nhặt đồ, đọc ghi chú, dùng trạm câu đố      <b>Q</b> (hoặc 5)  băng bó\n\n"+
            "<color=#C9711A><b>GIAO DIỆN</b></color>\n"+
            "<b>Tab</b> / <b>I</b>  túi đồ      <b>J</b>  bảng hướng dẫn này      <b>K</b>  bật/tắt la bàn\n"+
            "<b>H</b>  gợi ý + chỉ đường      <b>Esc</b>  đóng bảng / tạm dừng\n\n"+
            "<color=#C9711A><b>MINIMAP</b></color> (góc phải trên)\n"+
            "Mũi tên cam = bạn (xoay theo hướng nhìn)   •   Dấu chấm than vàng = mục tiêu đang dẫn tới (ở mép nếu còn xa)\n"+
            "Đầu lâu tím = kẻ địch gần   •   Chữ B = hướng Bắc.   Tab \"Bản đồ\" xem toàn đảo, dấu tích = câu đố đã giải.";
        void BuildJournal(RectTransform parent)
        {
            var s=IslandSession.Main;
            journalPanel=Card(parent,new Vector2(.5f,.5f),Vector2.zero,new Vector2(1060,820));var t=journalPanel.transform;
            Text(t,new Vector2(.5f,1),new Vector2(0,-20),new Vector2(1000,44),30,ToonUI.Orange,TextAnchor.MiddleCenter).text="HƯỚNG DẪN";
            tabButtons=new Button[TabNames.Length];
            for(int i=0;i<TabNames.Length;i++)
            {
                int k=i;tabButtons[i]=Btn("Tab",t,new Vector2(0,1),new Vector2(40+i*248,-74),new Vector2(236,54),"      "+TabNames[i],ToonUI.ButtonKind.Blue,()=>{helpTab=k;Refresh();});
                Img("Icon",tabButtons[i].transform,new Vector2(0,.5f),new Vector2(24,0),new Vector2(30,30),IslandMinimap.Load(TabIcons[i]),Color.white);
            }
            // Nội dung chữ (Cách chơi / Phím)
            helpText=new GameObject("Nội dung",typeof(RectTransform));helpText.transform.SetParent(t,false);Place(helpText.GetComponent<RectTransform>(),new Vector2(.5f,1),new Vector2(0,-146),new Vector2(980,580));
            var box=Img("Nền",helpText.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(980,580),null,Color.white);ToonUI.Shape(box,ToonUI.CreamDark,ToonUI.Brown,14,2,false);
            helpBody=Text(box.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(930,540),19,ToonUI.Brown,TextAnchor.UpperLeft);
            // Bản đồ lớn
            helpMap=new GameObject("Bản đồ",typeof(RectTransform));helpMap.transform.SetParent(t,false);Place(helpMap.GetComponent<RectTransform>(),new Vector2(.5f,1),new Vector2(0,-146),new Vector2(980,580));
            minimap.BuildBig(helpMap.GetComponent<RectTransform>(),new Vector2(560,560));
            // Sổ ghi chú
            helpJournal=new GameObject("Sổ ghi chú",typeof(RectTransform));helpJournal.transform.SetParent(t,false);Place(helpJournal.GetComponent<RectTransform>(),new Vector2(.5f,1),new Vector2(0,-140),new Vector2(980,600));
            journalRows=new Text[JournalOrder.Length];
            for(int i=0;i<JournalOrder.Length;i++)
            {
                var row=Img("Dòng",helpJournal.transform,new Vector2(.5f,1),new Vector2(0,-i*74),new Vector2(980,68),null,Color.white);ToonUI.Shape(row,ToonUI.CreamDark,ToonUI.Brown,12,2,false);
                journalRows[i]=Text(row.transform,new Vector2(0,.5f),new Vector2(14,0),new Vector2(952,66),14,ToonUI.Brown,TextAnchor.MiddleLeft);
            }
            Btn("Close",t,new Vector2(.5f,0),new Vector2(0,16),new Vector2(300,50),"Đóng (J)",ToonUI.ButtonKind.Red,()=>{s.JournalOpen=false;journalShown=false;s.SetCursor();Refresh();});
            journalPanel.SetActive(false);
        }
        void RefreshHelp(IslandSession s)
        {
            helpText.SetActive(helpTab<=1);helpMap.SetActive(helpTab==2);helpJournal.SetActive(helpTab==3);
            if(helpTab==0)helpBody.text=HowToPlay;else if(helpTab==1)helpBody.text=KeyHelp;
            if(helpTab==3)RefreshJournal(s);
            if(styledTab!=helpTab){styledTab=helpTab;for(int i=0;i<tabButtons.Length;i++)ToonUI.StyleButton(tabButtons[i],i==helpTab?ToonUI.ButtonKind.Yellow:ToonUI.ButtonKind.Blue);}
        }
        void HandleKeys(IslandSession s)
        {
            if(s.Paused||s.openPuzzle!=null)return;
            if(Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.I))
            {bool open=!s.InventoryOpen;s.InventoryOpen=open;if(open){s.JournalOpen=false;journalShown=false;}s.SetCursor();Refresh();}
            else if(Input.GetKeyDown(KeyCode.J))
            {bool open=!(s.JournalOpen&&journalShown);s.JournalOpen=open;journalShown=open;if(open){s.InventoryOpen=false;cluePanel.SetActive(false);}s.SetCursor();Refresh();}
        }
        void RefreshJournal(IslandSession s)
        {
            for(int i=0;i<JournalOrder.Length;i++)
            {
                IslandPuzzle p=null;foreach(var q in s.puzzles)if(q!=null&&q.id.StartsWith(JournalOrder[i]))p=q;
                if(p==null){journalRows[i].text="";continue;}
                var reward=IslandItems.Get(p.reward);
                string status=p.Solved?"<color=#3E9B3A>ĐÃ GIẢI</color>":p.Unlocked?"<color=#C9711A>ĐANG LÀM</color>":"<color=#9A8466>CHƯA MỞ</color>";
                string body=p.Solved||p.Unlocked?p.clue:"Mở cửa pháo đài bằng 4 vật phẩm và hạ thuyền trưởng.";
                journalRows[i].text="<b>"+(i+1)+". "+p.title+"</b>   "+status+(reward!=null?"   <color=#9A8466>Thưởng: "+reward.name+"</color>":"")+"\n"+body;
            }
        }

        // Giữ các hàm cũ để script khác vẫn biên dịch.
        public void UseSelected(){}
        public void SlotClick(int i){}
        public void UseSlot(int i){}
        public void MoveSlot(int from,int to){}
        public void SplitSlot(int i){}
        public bool BeginDragSlot(int index,Vector2 screenPosition){return false;}
        public void DragSlot(Vector2 screenPosition){}
        public void EndDragSlot(){}

        void UpdateEnemyLabels()
        {
            var list=IslandSession.Main.enemies;while(enemyLabels.Count<list.Count){var t=Text(root,Vector2.zero,Vector2.zero,new Vector2(200,40),15,Color.white,TextAnchor.MiddleCenter);t.rectTransform.pivot=new Vector2(.5f,0);ToonUI.Outline(t);enemyLabels.Add(t);}
            var cam=IslandSession.Main.player.cameraRig.GetComponent<Camera>();
            for(int i=0;i<enemyLabels.Count;i++)
            {
                bool active=i<list.Count&&list[i]!=null&&!list[i].Dead;var t=enemyLabels[i];
                if(active)
                {
                    var e=list[i];var screen=cam.WorldToViewportPoint(e.transform.position+Vector3.up*2.1f);
                    active=screen.z>0&&screen.x>0&&screen.x<1&&screen.y>0&&screen.y<1&&(e.transform.position-cam.transform.position).sqrMagnitude<225;
                    if(active)
                    {
                        t.rectTransform.anchoredPosition=new Vector2(screen.x*1920,screen.y*1080);
                        int filled=Mathf.CeilToInt(10*Mathf.Clamp01(e.health/e.maxHealth));
                        t.text=e.displayName+"\n<color=#E5403C>"+new string('|',filled*2)+"</color><color=#5A3A22>"+new string('|',(10-filled)*2)+"</color>";
                    }
                }
                t.gameObject.SetActive(active);
            }
        }
    }
}
