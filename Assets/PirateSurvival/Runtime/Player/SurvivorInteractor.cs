using UnityEngine;

namespace PirateSurvival
{
    /// <summary>
    /// Chọn vật tương tác: gần nhất nhưng ưu tiên vật nằm trước mặt / giữa hướng camera,
    /// nên đứng lệch chỗ (kể cả trên bàn cân) vẫn chọn được đúng vật đang nhìn.
    /// </summary>
    public class SurvivorInteractor : MonoBehaviour
    {
        public IslandInteraction nearest;readonly Collider[] buffer=new Collider[48];float queryAt;
        void Update()
        {
            var s=IslandSession.Main;if(s==null||s.UIBlocked||s.player.Dead||IslandPuzzle.Busy!=null||IslandWow.CinematicPlaying){nearest=null;return;}
            if(Time.time>queryAt)
            {
                queryAt=Time.time+.08f;nearest=null;float best=float.MaxValue;var me=transform.position+Vector3.up;
                var look=s.player.cameraRig!=null?s.player.cameraRig.transform.forward:transform.forward;look.y=0;look.Normalize();
                int count=Physics.OverlapSphereNonAlloc(me,4,buffer,1<<28,QueryTriggerInteraction.Collide);
                for(int i=0;i<count;i++)
                {
                    var c=buffer[i].GetComponentInParent<IslandInteraction>();if(c==null||!c.enabled)continue;
                    var delta=c.transform.position-me;float d=delta.magnitude;if(d>c.radius)continue;
                    var flat=delta;flat.y=0;float angle=flat.sqrMagnitude<.01f?0:Vector3.Angle(look,flat);
                    float score=d+angle*.02f;if(score<best){best=score;nearest=c;}
                }
            }
            if(Input.GetKeyDown(KeyCode.E)&&nearest!=null&&Time.frameCount>IslandPuzzle.InputLockFrame+1)nearest.Interact();
        }
    }
}
