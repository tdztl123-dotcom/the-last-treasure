using UnityEngine;

namespace PirateSurvival
{
    /// <summary>A single interruptible use action. The selected stack is charged only on completion.</summary>
    public class IslandItemUse : MonoBehaviour
    {
        public SurvivorMotor motor;
        public Transform grip;
        public GameObject foodPrefab,waterPrefab,bandagePrefab;
        public Vector3 gripOffsetMeters=new Vector3(.015f,-.025f,.055f);
        public Vector3 gripEuler=new Vector3(0,0,0);
        public bool Busy {get{return pending!=null;}}
        public float Progress {get{return Busy?Mathf.Clamp01((Time.time-started)/duration):0;}}
        public string ItemId {get{return Busy?pending.id:"";}}
        public string ActionLabel {get{return ItemId=="water"?"Đang uống nước…":ItemId=="bandage"?"Đang băng bó…":"Đang ăn quả…";}}
        ItemStack pending;string pendingId;float started,duration,initialHealth,initialInvulnerableUntil;
        GameObject heldFood,heldWater,heldBandage,shown;

        void Awake()
        {
            if(motor==null)motor=GetComponent<SurvivorMotor>();
            if(grip==null)foreach(var t in GetComponentsInChildren<Transform>(true))if(t.name=="Hand_R"){grip=t;break;}
            heldFood=Prepare(foodPrefab,"Quả rừng trên tay");heldWater=Prepare(waterPrefab,"Bình nước trên tay");heldBandage=Prepare(bandagePrefab,"Băng cứu thương trên tay");
        }
        GameObject Prepare(GameObject prefab,string label)
        {
            if(prefab==null||grip==null)return null;
            var p=Instantiate(prefab,grip,false);p.name=label;
            var scale=grip.lossyScale;
            p.transform.localScale=new Vector3(1/Mathf.Max(.0001f,Mathf.Abs(scale.x)),1/Mathf.Max(.0001f,Mathf.Abs(scale.y)),1/Mathf.Max(.0001f,Mathf.Abs(scale.z)));
            p.transform.localPosition=new Vector3(gripOffsetMeters.x/Mathf.Max(.0001f,Mathf.Abs(scale.x)),gripOffsetMeters.y/Mathf.Max(.0001f,Mathf.Abs(scale.y)),gripOffsetMeters.z/Mathf.Max(.0001f,Mathf.Abs(scale.z)));
            p.transform.localRotation=Quaternion.Euler(gripEuler);p.SetActive(false);
            foreach(var collider in p.GetComponentsInChildren<Collider>(true))Destroy(collider);
            return p;
        }
        void Update()
        {
            var s=IslandSession.Main;if(s==null||motor==null)return;
            if(Busy)
            {
                // Damage, death, swimming, or opening another screen cancels without charging the stack.
                bool struck=motor.health<initialHealth-.01f&&motor.InvulnerableUntil>initialInvulnerableUntil+.001f;
                if(motor.Dead||motor.Swimming||struck||s.InventoryOpen||s.JournalOpen||s.openPuzzle!=null||Input.GetKeyDown(KeyCode.Escape)||!s.inventory.slots.Contains(pending)||pending.id!=pendingId||pending.amount<1){Cancel();return;}
                if(!s.Paused&&Time.time>=started+duration)Complete();
                return;
            }
            if(s.UIBlocked||motor.Dead)return;
            if(Input.GetKeyDown(KeyCode.Q)||Input.GetKeyDown(KeyCode.Alpha5))Begin("bandage");
        }
        public bool CanBegin(int index,out string reason)
        {
            var s=IslandSession.Main;reason="";
            if(s==null||motor==null){reason="Nhân vật chưa sẵn sàng";return false;}
            if(Busy){reason="Đang dùng vật phẩm • chờ hoàn tất";return false;}
            if(motor.Dead||motor.Swimming||!motor.Grounded){reason="Đứng trên mặt đất để dùng vật phẩm";return false;}
            if(motor.combat!=null&&motor.combat.Busy){reason="Đợi kết thúc động tác chiến đấu";return false;}
            if(index<0||index>=s.inventory.slots.Count||s.inventory.slots[index].amount<1){reason="Chọn một vật phẩm trong túi";return false;}
            string id=s.inventory.slots[index].id;
            if(id=="berry"&&motor.hunger>=99){reason="Bạn đã đủ no";return false;}
            if(id=="water"&&motor.thirst>=99){reason="Bạn chưa cần uống nước";return false;}
            if(id=="bandage"&&motor.health>=s.config.maxHealth-.01f){reason="Máu đã đầy • giữ băng cho lúc cần";return false;}
            if(id!="bandage"){reason="Vật phẩm này dùng để giải câu đố";return false;}
            return true;
        }
        public bool Begin(string id)
        {
            var s=IslandSession.Main;if(s==null)return false;
            for(int i=0;i<s.inventory.slots.Count;i++)if(s.inventory.slots[i].id==id&&s.inventory.slots[i].amount>0)return Begin(i);
            s.Notify("Không có "+(IslandItems.Get(id)!=null?IslandItems.Get(id).name:id)+" trong túi");return false;
        }
        public bool Begin(int index)
        {
            string reason;if(!CanBegin(index,out reason)){if(IslandSession.Main!=null)IslandSession.Main.Notify(reason);return false;}
            var s=IslandSession.Main;pending=s.inventory.slots[index];pendingId=pending.id;started=Time.time;duration=pendingId=="bandage"?1.8f:1.35f;initialHealth=motor.health;initialInvulnerableUntil=motor.InvulnerableUntil;
            s.InventoryOpen=false;s.JournalOpen=false;s.SetCursor();
            if(motor.combat!=null){motor.combat.SetExternalBusy(duration);motor.combat.Holster(true);}
            shown=pendingId=="water"?heldWater:pendingId=="bandage"?heldBandage:heldFood;if(shown!=null)shown.SetActive(true);
            motor.animationRig.Action("UseItem",duration);s.Notify(ActionLabel,duration);return true;
        }
        void Complete()
        {
            var s=IslandSession.Main;if(s==null||pending==null)return;
            // Re-check need at commit time so a camp heal cannot waste the item.
            bool needed=pendingId=="berry"?motor.hunger<99:pendingId=="water"?motor.thirst<99:motor.health<s.config.maxHealth-.01f;
            if(!needed){Cancel(false);s.Notify("Không cần dùng nữa • vật phẩm được giữ lại");return;}
            string id=pendingId;pending.amount--;if(pending.amount==0)pending.id="";
            if(id=="berry"){motor.hunger=Mathf.Min(100,motor.hunger+22);motor.health=Mathf.Min(s.config.maxHealth,motor.health+3);}
            else if(id=="water")motor.thirst=Mathf.Min(100,motor.thirst+40);
            else motor.health=Mathf.Min(s.config.maxHealth,motor.health+35);
            if(s.effects!=null)s.effects.Emit(motor.transform.position+Vector3.up,IslandEffect.Heal);
            Restore();s.Notify("Đã dùng "+IslandItems.Get(id).name);if(s.hud!=null)s.hud.Refresh();
        }
        public void Cancel(){Cancel(true);}
        public void Cancel(bool notify){if(!Busy)return;Restore();if(notify&&IslandSession.Main!=null)IslandSession.Main.Notify("Đã ngừng dùng • vật phẩm được giữ lại");}
        void Restore()
        {
            pending=null;pendingId="";if(shown!=null)shown.SetActive(false);shown=null;
            if(motor!=null&&motor.combat!=null){motor.combat.ClearExternalBusy();motor.combat.Holster(false);}
        }
        void OnDisable(){if(Busy)Restore();}
    }
}
