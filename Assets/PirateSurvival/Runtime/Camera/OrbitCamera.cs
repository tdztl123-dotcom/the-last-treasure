using UnityEngine;

namespace PirateSurvival
{
    public class OrbitCamera : MonoBehaviour
    {
        public SurvivorMotor target;public float sensitivity=2.2f,distance=5.2f,yaw=0,pitch=14;
        [Tooltip("Độ nhạy chuột khi ngắm (nhân với sensitivity)")] public float aimSensitivity=.55f;
        float aimBlend;
        Vector3 focus,velocity;float currentDistance=5.2f,shake;Camera lens;Transform head;
        readonly RaycastHit[] hits=new RaycastHit[24];
        void Awake(){lens=GetComponent<Camera>();foreach(var bone in target.GetComponentsInChildren<Transform>())if(bone.name=="Head"){head=bone;break;}focus=target.transform.position+Vector3.up*1.45f;}
        void LateUpdate()
        {
            if(target==null||IslandSession.Main==null)return;float dt=Time.unscaledDeltaTime;
            bool aim=target.combat.Aiming;aimBlend=Mathf.MoveTowards(aimBlend,aim?1:0,dt*6);float ease=Mathf.SmoothStep(0,1,aimBlend);
            if(!IslandSession.Main.UIBlocked&&!target.Dead){float sens=sensitivity*Mathf.Lerp(1,aimSensitivity,ease);yaw+=Input.GetAxisRaw("Mouse X")*sens;pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*sens,-30,65);distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*.4f,2.6f,8);}
            var rotation=Quaternion.Euler(pitch,yaw,0);
            // Ngắm: lệch hẳn sang vai phải và nâng nhẹ để nhân vật không che tâm ngắm.
            var wanted=(target.Swimming&&head!=null?head.position-Vector3.up*.08f:target.transform.position+Vector3.up*Mathf.Lerp(1.5f,1.6f,ease))+rotation*Vector3.right*Mathf.Lerp(.35f,.95f,ease);
            if((wanted-focus).sqrMagnitude>100)focus=wanted;else focus=Vector3.SmoothDamp(focus,wanted,ref velocity,.075f,Mathf.Infinity,dt);
            float desired=Mathf.Lerp(distance,2.2f,ease);
            int count=Physics.SphereCastNonAlloc(focus,.2f,-(rotation*Vector3.forward),hits,desired,~(1<<28),QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(!hits[i].collider.transform.IsChildOf(target.transform))desired=Mathf.Min(desired,Mathf.Max(.35f,hits[i].distance-.08f));
            currentDistance=desired<currentDistance?desired:Mathf.Lerp(currentDistance,desired,1-Mathf.Exp(-dt*9));
            transform.position=focus-rotation*Vector3.forward*currentDistance;transform.rotation=rotation;
            if(shake>0){transform.position+=Random.insideUnitSphere*shake;shake=Mathf.MoveTowards(shake,0,dt*.9f);}
            lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,aim?46:target.Speed>4.5f?66:58,1-Mathf.Exp(-dt*7));
        }
        public void Shake(float strength){shake=Mathf.Max(shake,strength);}
    }
}
