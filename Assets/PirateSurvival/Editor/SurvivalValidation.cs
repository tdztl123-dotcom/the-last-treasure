using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace PirateSurvival.Editor
{
    public static class SurvivalValidation
    {
        public static string CheckData()
        {
            var results=new List<string>();
            Action<bool,string> check=(pass,name)=>{results.Add((pass?"PASS ":"FAIL ")+name);};
            var bag=new IslandInventory();bag.Initialize(24,35);check(bag.Add("coin",150),"stack overflow goes to next slot");check(bag.slots[0].amount==99&&bag.slots[1].amount==51,"per-item stack cap");check(!bag.Remove("coin",151)&&bag.Count("coin")==150,"insufficient removal is atomic");bag.Split(0);check(bag.Count("coin")==150,"split preserves quantity");bag.Swap(2,1);check(bag.Count("coin")==150,"merge preserves quantity");check(!bag.Add("water",100)&&bag.Count("water")==0,"weight limit rejects whole transaction");
            var craft=new IslandInventory();craft.Initialize(2,35);craft.Add("fiber",6);craft.Add("berry",3);check(!craft.Craft("bandage")&&craft.Count("fiber")==6&&craft.Count("berry")==3,"full backpack crafting preserves ingredients");craft.Initialize(24,35);check(craft.Craft("bandage")&&craft.Count("fiber")==3&&craft.Count("berry")==2&&craft.Count("bandage")==1,"bandage recipe");
            var puzzles=UnityEngine.Object.FindObjectsOfType<IslandPuzzle>();check(puzzles.Length==8,"eight puzzle runtimes");check(puzzles.All(p=>p.site!=null&&p.mechanisms!=null&&p.mechanisms.All(t=>t!=null)),"puzzle references");check(puzzles.All(p=>p.site.prerequisiteIds==null||p.site.prerequisiteIds.All(id=>puzzles.Any(other=>other.id==id))),"prerequisite graph references");
            var actor=UnityEngine.Object.FindObjectOfType<SurvivorMotor>();check(actor!=null&&actor.cameraRig!=null&&actor.combat!=null,"player wiring");check(actor!=null&&actor.animationRig.animator.avatar!=null&&actor.animationRig.animator.avatar.isValid,"generic animation avatar");
            var clips=actor.animationRig.animator.runtimeAnimatorController.animationClips.Distinct().ToArray();check(clips.Length==19&&clips.All(c=>AnimationUtility.GetCurveBindings(c).Length>40),"19 refined skeletal clips in active controller");check(UnityEngine.Object.FindObjectsOfType<IslandEnemy>().Length==9,"nine guards including boss");
            return string.Join("\n",results);
        }
    }
}
