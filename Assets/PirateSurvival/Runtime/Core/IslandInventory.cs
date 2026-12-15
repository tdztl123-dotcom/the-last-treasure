using System;
using System.Collections.Generic;

namespace PirateSurvival
{
    [Serializable] public class ItemStack { public string id=""; public int amount; }
    public class ItemInfo
    {
        public string id,name,shortName; public int max; public float weight;
        public ItemInfo(string i,string n,string s,int m,float w){id=i;name=n;shortName=s;max=m;weight=w;}
    }
    public static class IslandItems
    {
        public static readonly ItemInfo[] All={
            new ItemInfo("wood","Gỗ trôi","GỖ",20,.4f),new ItemInfo("fiber","Sợi cây","SỢI",30,.05f),
            new ItemInfo("berry","Quả rừng","QUẢ",15,.1f),new ItemInfo("water","Bình nước","NƯỚC",5,.6f),
            new ItemInfo("bandage","Băng cứu thương","BĂNG",10,.1f),new ItemInfo("powder","Thuốc súng","THUỐC",30,.05f),
            new ItemInfo("ammo","Đạn súng","ĐẠN",60,.03f),new ItemInfo("coin","Đồng cổ","XU",99,.01f),
            new ItemInfo("anchor","Ấn mỏ neo","NEO",1,.1f),new ItemInfo("moon","Ấn mặt trăng","TRĂNG",1,.1f),
            new ItemInfo("skull","Ấn đầu lâu","SỌ",1,.1f),new ItemInfo("library","Ấn thư viện","SÁCH",1,.1f),
            new ItemInfo("north","Ấn đảo Bắc","BẮC",1,.1f),new ItemInfo("treasure","Hải đồ kho báu","HẢI ĐỒ",1,.1f),
            new ItemInfo("key_bronze","Chìa khóa đồng","CHÌA",1,.1f),new ItemInfo("anchor_silver","Mỏ neo bạc","NEO BẠC",1,.1f),
            new ItemInfo("stone_compass","La bàn đá","LA BÀN",1,.1f),new ItemInfo("black_flag","Cờ đen","CỜ ĐEN",1,.1f)};
        public static ItemInfo Get(string id){foreach(var i in All)if(i.id==id)return i;return null;}
    }
    [Serializable] public class IslandInventory
    {
        public List<ItemStack> slots=new List<ItemStack>();
        public int capacity=24; public float maxWeight=999;
        public float Weight{get{float w=0;foreach(var s in slots){var i=IslandItems.Get(s.id);if(i!=null)w+=i.weight*s.amount;}return w;}}
        public void Initialize(int count,float weight){capacity=count;maxWeight=weight;while(slots.Count<count)slots.Add(new ItemStack());if(slots.Count>count)slots.RemoveRange(count,slots.Count-count);}
        public int Count(string id){int n=0;foreach(var s in slots)if(s.id==id)n+=s.amount;return n;}
        public bool CanAdd(string id,int count){var info=IslandItems.Get(id);if(info==null||count<=0||Weight+info.weight*count>maxWeight+.001f)return false;int room=0;foreach(var s in slots)if(s.amount==0)room+=info.max;else if(s.id==id)room+=info.max-s.amount;return room>=count;}
        public bool Add(string id,int count){if(!CanAdd(id,count))return false;var info=IslandItems.Get(id);foreach(var s in slots){if(s.id!=id||s.amount==0)continue;int n=Math.Min(count,info.max-s.amount);s.amount+=n;count-=n;if(count==0)return true;}foreach(var s in slots)if(s.amount==0){int n=Math.Min(count,info.max);s.id=id;s.amount=n;count-=n;if(count==0)return true;}return false;}
        public bool Remove(string id,int count){if(count<=0||Count(id)<count)return false;foreach(var s in slots)if(s.id==id){int n=Math.Min(count,s.amount);s.amount-=n;count-=n;if(s.amount==0)s.id="";if(count==0)break;}return true;}
        public void Swap(int a,int b){if(a<0||b<0||a>=slots.Count||b>=slots.Count||a==b)return;var x=slots[a];var y=slots[b];var info=IslandItems.Get(x.id);if(info!=null&&x.id==y.id){int n=Math.Min(x.amount,info.max-y.amount);y.amount+=n;x.amount-=n;if(x.amount==0)x.id="";}else{slots[a]=y;slots[b]=x;}}
        public bool Split(int slot){if(slot<0||slot>=slots.Count||slots[slot].amount<2)return false;foreach(var s in slots)if(s.amount==0){var source=slots[slot];s.id=source.id;s.amount=source.amount/2;source.amount-=s.amount;return true;}return false;}
        public bool Craft(string output)
        {
            string a=output=="bandage"?"fiber":"powder";string b=output=="bandage"?"berry":"wood";
            int ac=output=="bandage"?3:2,bc=output=="bandage"?1:1,n=output=="bandage"?1:6;
            if(output!="bandage"&&output!="ammo")return false;
            if(Count(a)<ac||Count(b)<bc)return false;
            // Work on a copy so a full backpack never loses crafting ingredients.
            var copy=new IslandInventory();copy.Initialize(capacity,maxWeight);
            for(int i=0;i<slots.Count;i++){copy.slots[i].id=slots[i].id;copy.slots[i].amount=slots[i].amount;}
            copy.Remove(a,ac);copy.Remove(b,bc);if(!copy.Add(output,n))return false;slots=copy.slots;return true;
        }
    }
}
