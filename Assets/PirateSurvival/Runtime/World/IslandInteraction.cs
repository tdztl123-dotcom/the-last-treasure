using UnityEngine;

namespace PirateSurvival
{
    public enum InteractionKind{Loot,Camp,Puzzle,Clue,Water}
    public class IslandInteraction : MonoBehaviour
    {
        public string id,label,item,clue;public int amount=1,puzzleInput=-1;public InteractionKind kind;public IslandPuzzle puzzle;
        public float radius=2.5f; public Vector3 checkpoint;
        public float respawnSeconds,respawnAt;
        /// <summary>Tương tác tùy biến (cửa pháo đài…): có thì dùng thay cho hành vi mặc định.</summary>
        public System.Func<string> customPrompt; public System.Action customUse;
        void Start(){if(kind==InteractionKind.Water||(kind==InteractionKind.Loot&&!IslandSession.Main.UsefulItem(item))){gameObject.SetActive(false);return;}if(respawnSeconds>0)IslandSession.Main.renewableNodes.Add(this);else if(kind==InteractionKind.Loot&&IslandSession.Main.collected.Contains(id))gameObject.SetActive(false);}
        public string Prompt{get{if(customPrompt!=null){var cp=customPrompt();return string.IsNullOrEmpty(cp)?"":"E  "+cp;}if(kind==InteractionKind.Puzzle&&puzzle!=null&&puzzleInput>=0)return puzzle.Solved?"Cơ chế đã mở":"E  "+puzzle.Choice(puzzleInput);return kind==InteractionKind.Loot?"E  Nhặt "+label+" ×"+amount:kind==InteractionKind.Camp?"E  Nghỉ ngơi & lưu hành trình":kind==InteractionKind.Water?"E  Lấy nước sạch":"E  "+label;}}
        public void Interact()
        {
            var s=IslandSession.Main;
            if(customUse!=null){customUse();return;}
            if(kind==InteractionKind.Loot)
            {
                if(s.Give(item,amount)){if(respawnSeconds>0)respawnAt=Time.time+respawnSeconds;else s.collected.Add(id);IslandAudio.Suppress=true;s.effects.Emit(transform.position,IslandEffect.Reward);IslandAudio.Suppress=false;IslandAudio.Sfx("pickup",transform.position);gameObject.SetActive(false);}
                else IslandAudio.Ui("error");
            }
            else if(kind==InteractionKind.Camp){s.Rest(checkpoint);s.effects.Emit(s.player.transform.position+Vector3.up,IslandEffect.Heal);}
            else if(kind==InteractionKind.Water){if(s.Give("water",1)){IslandAudio.Suppress=true;s.effects.Emit(transform.position,IslandEffect.Splash);IslandAudio.Suppress=false;IslandAudio.Sfx("splash",transform.position,.45f);}else IslandAudio.Ui("error");}
            else if(kind==InteractionKind.Clue){s.Notify(clue,9);if(!s.collected.Contains(id))s.collected.Add(id);s.hud.ShowClue(label,clue);}
            else if(puzzle!=null)
            {
                if(puzzleInput>=0&&(puzzle.IsSequence||puzzle.HasDirectInputs))
                {
                    bool wasSolved=puzzle.Solved;
                    puzzle.Select(puzzleInput);
                    if(!wasSolved&&puzzle.Unlocked&&puzzle.HasDirectInputs)
                    {
                        // Phản hồi: vật nảy nhẹ, bụi nhỏ, tiếng đá/gỗ.
                        var part=transform.parent!=null?transform.parent:transform;
                        IslandFeedback.Punch(part,.08f);
                        IslandAudio.Suppress=true;s.effects.Emit(part.position+Vector3.up*.2f,IslandEffect.Landing);IslandAudio.Suppress=false;
                        IslandAudio.Sfx(puzzle.id.StartsWith("P01")?"land":"stone",part.position,.7f);
                    }
                    return;
                }
                IslandAudio.Ui("click");
                s.openPuzzle=puzzle;s.SetCursor();s.hud.Refresh();
            }
        }
        public static bool SpawnLoot(Vector3 position,string item,int amount,string uid)
        {
            var session=IslandSession.Main;if(session==null||session.collected.Contains(uid)||amount<=0||IslandItems.Get(item)==null)return false;
            var model=PickupVisual.FindModel(item);if(model==null){session.Notify("Vật phẩm chưa có mô hình nhặt • vật phẩm được giữ lại");return false;}
            var g=new GameObject("Loot_"+item);g.transform.SetParent(session.transform,true);g.transform.position=position;g.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);
            var i=g.AddComponent<IslandInteraction>();i.kind=InteractionKind.Loot;i.item=item;i.amount=amount;i.id=uid;i.label=IslandItems.Get(item).name;
            if(PickupVisual.Attach(i,model,true)==null){Destroy(g);return false;}return true;
        }
    }
}
