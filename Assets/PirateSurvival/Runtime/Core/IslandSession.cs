using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PirateSurvival
{
    public class IslandSession : MonoBehaviour
    {
        public static IslandSession Main;
        public IslandConfig config; public SurvivorMotor player; public IslandHUD hud; public IslandEffects effects;
        public IslandInventory inventory=new IslandInventory();
        public ItemWorldModel[] pickupModels=new ItemWorldModel[0];
        public List<string> solved=new List<string>(), collected=new List<string>(), defeated=new List<string>();
        public Vector3 checkpoint=new Vector3(-38,1.6f,-50);
        public int kills; public bool craftedBandage; public string toast="Chào mừng đến Đảo Hải Tặc";
        public float toastUntil; public IslandPuzzle openPuzzle;
        public bool InventoryOpen,JournalOpen,Paused;
        [Tooltip("Enable loading and saving progress. Turn off to start a fresh test session each time.")] public bool persistenceEnabled=true;
        public IslandPuzzle[] puzzles;
        public bool UIBlocked{get{return InventoryOpen||JournalOpen||Paused||openPuzzle!=null||IslandLetter.Open;}}
        float saveTime;
        public readonly List<IslandEnemy> enemies=new List<IslandEnemy>();
        public readonly List<IslandInteraction> renewableNodes=new List<IslandInteraction>();float renewAt;
        [Serializable] class SaveData {public int version=1;public IslandInventory inventory;public List<string> solved,collected,defeated;public Vector3 checkpoint,position;public float health,hunger,thirst;public int kills;public bool crafted;}
        string SavePath{get{return Path.Combine(Application.persistentDataPath,"pirate_survival_v2.json");}}
        void Awake(){Main=this;if(hud!=null&&!hud.gameObject.activeSelf)hud.gameObject.SetActive(true);Time.timeScale=1;Application.targetFrameRate=config.targetFrameRate;inventory.Initialize(config.inventorySlots,999);inventory.Add("bandage",2);inventory.Add("ammo",20);craftedBandage=true;Load();}
        void Start(){SetCursor();effects.Initialize(config.effectMaterial);Notify("Khám phá đảo, tìm manh mối quanh bạn • H: gợi ý • K: la bàn",7);}
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape)){if(openPuzzle!=null)openPuzzle=null;else if(InventoryOpen||JournalOpen){InventoryOpen=false;JournalOpen=false;}else Paused=!Paused;SetCursor();}
            Time.timeScale=Paused?0:1;
            if(Time.time>renewAt){renewAt=Time.time+1;foreach(var node in renewableNodes)if(node!=null&&!node.gameObject.activeSelf&&Time.time>node.respawnAt&&UsefulItem(node.item))node.gameObject.SetActive(true);}
            if(!Paused&&Time.unscaledTime>saveTime){saveTime=Time.unscaledTime+30;Save();}
        }
        public void SetCursor(){Cursor.lockState=UIBlocked?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=UIBlocked;}
        public void Notify(string text,float seconds=3){toast=text;toastUntil=Time.unscaledTime+seconds;if(hud!=null)hud.Refresh();}
        public bool UsefulItem(string id){return id!="berry"&&id!="water"&&id!="fiber"&&id!="wood"&&id!="powder";}
        public bool Give(string id,int amount){if(!inventory.Add(id,amount)){Notify("Hành trang đầy hoặc quá nặng — mở I để sắp xếp");return false;}Notify("+"+amount+" "+IslandItems.Get(id).name);return true;}
        public void UseItem(int index)
        {
            var use=player.GetComponent<IslandItemUse>();if(use!=null)use.Begin(index);else Notify("Nhân vật chưa có hệ thống dùng vật phẩm");
            hud.Refresh();
        }
        public void Craft(string id){if(inventory.Craft(id)){if(id=="bandage")craftedBandage=true;IslandAudio.Ui("craft",.7f);Notify("Chế tạo thành công: "+IslandItems.Get(id).name);}else{IslandAudio.Ui("error");Notify("Thiếu nguyên liệu hoặc chỗ trống trong hành trang");}}
        public bool IsSolved(string id){return solved.Contains(id);}
        public bool Prerequisites(string[] ids){if(ids==null)return true;foreach(var id in ids)if(!IsSolved(id))return false;return true;}
        public void Complete(IslandPuzzle puzzle)
        {
            if(IsSolved(puzzle.id))return;
            if(!inventory.CanAdd(puzzle.reward,1)){Notify("Chừa một ô cho phần thưởng trước khi mở cơ chế");return;}
            inventory.Add(puzzle.reward,1);solved.Add(puzzle.id);puzzle.SolvedVisual();effects.Emit(puzzle.transform.position+Vector3.up,IslandEffect.Reward);puzzle.site.onSolved.Invoke();if(puzzle.id.StartsWith("P05")&&IslandWow.Main!=null)IslandWow.Main.PlayTreasure(puzzle);string story="";foreach(var kv in IslandWow.Story)if(puzzle.id.StartsWith(kv.Key))story=kv.Value;Notify((story!=""?story+"  •  ":"")+"Nhận "+IslandItems.Get(puzzle.reward).name,8);IslandLetter.ShowFor(puzzle.id,puzzle.id.StartsWith("P02")?3.2f:2.2f);Save();hud.Refresh();
        }
        public string Objective
        {
            get{
                string[] ids=ActiveOrder;
                string[] names=IslandGuide.TaskNames;
                for(int i=0;i<ids.Length;i++)if(!HasPrefix(ids[i]))return "BƯỚC "+(i+1)+"/"+ids.Length+" • "+names[i];
                return "KHO BÁU ĐÃ ĐƯỢC TÌM THẤY\nKhám phá, thu thập và đánh bại đội gác còn lại.";
            }
        }
        // Luồng chính chỉ còn 5 câu đố, từ dễ đến khó.
        public static readonly string[] ActiveOrder={"P01","P02","P03","P04","P05"};
        public static bool IsActivePuzzle(string id){foreach(var p in ActiveOrder)if(id!=null&&id.StartsWith(p))return true;return false;}
        public int SolvedActive{get{int n=0;foreach(var p in ActiveOrder)if(HasPrefix(p))n++;return n;}}
        public bool HasPrefix(string prefix){foreach(var s in solved)if(s.StartsWith(prefix))return true;return false;}
        public void Rest(Vector3 point){checkpoint=point;player.health=config.maxHealth;Notify("Đã nghỉ tại trại • Hồi đầy máu • Lưu điểm hồi sinh");Save();}
        // Xóa bản lưu và chơi lại từ đầu (nút trong menu Tạm dừng).
        public void ResetProgress()
        {
            persistenceEnabled=false; // không để lần thoát/nạp lại ghi đè bản lưu cũ
            try{foreach(var p in new[]{SavePath,SavePath+".tmp"})if(File.Exists(p))File.Delete(p);}catch(System.Exception e){Debug.LogWarning("Không xóa được bản lưu: "+e.Message);}
            Time.timeScale=1;UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
        public void Save()
        {
            if(player==null||!persistenceEnabled)return;
            try{var d=new SaveData{inventory=inventory,solved=solved,collected=collected,defeated=defeated,checkpoint=checkpoint,position=player.transform.position,health=player.health,hunger=player.hunger,thirst=player.thirst,kills=kills,crafted=craftedBandage};File.WriteAllText(SavePath+".tmp",JsonUtility.ToJson(d));if(File.Exists(SavePath))File.Replace(SavePath+".tmp",SavePath,SavePath+".bak");else File.Move(SavePath+".tmp",SavePath);}catch(Exception e){Debug.LogWarning("Không thể lưu hành trình: "+e.Message);}
        }
        void Load()
        {
            if(!persistenceEnabled||!File.Exists(SavePath))return;
            try{var d=JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));if(d==null||d.version!=1||d.inventory==null)return;inventory=d.inventory;inventory.Initialize(config.inventorySlots,999);foreach(var st in inventory.slots)if(!UsefulItem(st.id)){st.id="";st.amount=0;}solved=d.solved??new List<string>();collected=d.collected??new List<string>();defeated=d.defeated??new List<string>();checkpoint=d.checkpoint;kills=d.kills;craftedBandage=d.crafted;
                player.Teleport(d.position);player.health=Mathf.Clamp(d.health,1,config.maxHealth);player.hunger=Mathf.Clamp(d.hunger,0,100);player.thirst=Mathf.Clamp(d.thirst,0,100);
            }catch(Exception e){Debug.LogWarning("Bỏ qua bản lưu lỗi: "+e.Message);}
        }
        void OnApplicationQuit(){Save();Time.timeScale=1;}
        void OnDestroy(){if(Main==this)Main=null;Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    }
}
