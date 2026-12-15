using System;
using UnityEngine;

namespace PirateSurvival
{
    [Serializable]
    public class ItemWorldModel
    {
        public string id;public GameObject prefab;public bool floats;
        public ItemWorldModel(string item,GameObject model,bool buoyant){id=item;prefab=model;floats=buoyant;}
    }

    /// <summary>Grounded, tangible pickup visuals. Interaction range and solid geometry use separate colliders.</summary>
    public class PickupVisual : MonoBehaviour
    {
        public GameObject modelPrefab;public bool floats,dropped;public string itemId;
        public float waterLevel,immersion=.45f;
        public Transform model;public Rigidbody body;
        public Bounds localBounds;
        readonly RaycastHit[] groundHits=new RaycastHit[48];
        readonly Collider[] placementHits=new Collider[32];
        BoxCollider solid;bool initialized,supportedOnSpawn;
        public static bool CanFloat(string id){return id=="wood"||id=="fiber"||id=="berry"||id=="water"||id=="bandage"||id=="treasure"||id=="library";}
        public static ItemWorldModel FindModel(string id)
        {
            var session=IslandSession.Main;if(session!=null&&session.pickupModels!=null)foreach(var entry in session.pickupModels)if(entry!=null&&entry.id==id&&entry.prefab!=null)return entry;
            var prefab=Resources.Load<GameObject>("ItemPickups/"+id);return prefab!=null?new ItemWorldModel(id,prefab,CanFloat(id)):null;
        }
        public static PickupVisual Attach(IslandInteraction interaction,ItemWorldModel entry,bool physicalDrop)
        {
            if(interaction==null||entry==null||entry.prefab==null)return null;
            var visual=interaction.GetComponent<PickupVisual>();if(visual==null)visual=interaction.gameObject.AddComponent<PickupVisual>();
            visual.modelPrefab=entry.prefab;visual.floats=entry.floats;visual.dropped=physicalDrop;visual.itemId=interaction.item;
            visual.waterLevel=IslandSession.Main!=null&&IslandSession.Main.player!=null?IslandSession.Main.player.waterLevel:0;
            visual.Build(interaction);return visual;
        }
        public void Build(IslandInteraction interaction)
        {
            if(model!=null)Remove(model.gameObject);
            var existing=transform.Find("Pickup_Trigger");if(existing!=null)Remove(existing.gameObject);
            foreach(var collider in GetComponents<Collider>())Remove(collider);
            gameObject.layer=0;transform.localScale=Vector3.one;
            var visual=Instantiate(modelPrefab,transform,false);visual.name="Pickup_Model_"+itemId;model=visual.transform;model.localPosition=Vector3.zero;model.localRotation=Quaternion.identity;model.localScale=Vector3.one;
            foreach(var collider in visual.GetComponentsInChildren<Collider>(true))Remove(collider);
            foreach(var childBody in visual.GetComponentsInChildren<Rigidbody>(true))Remove(childBody);
            foreach(var t in visual.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
            localBounds=BoundsInRoot(visual);solid=gameObject.AddComponent<BoxCollider>();solid.center=localBounds.center;solid.size=new Vector3(Mathf.Max(.025f,localBounds.size.x),Mathf.Max(.025f,localBounds.size.y),Mathf.Max(.025f,localBounds.size.z));solid.contactOffset=.002f;
            var trigger=new GameObject("Pickup_Trigger",typeof(SphereCollider));trigger.transform.SetParent(transform,false);trigger.layer=28;var range=trigger.GetComponent<SphereCollider>();range.isTrigger=true;range.center=localBounds.center;range.radius=Mathf.Max(.35f,Mathf.Max(localBounds.extents.x,localBounds.extents.z)+.2f);
            interaction.radius=Mathf.Max(2,interaction.radius);
            Vector3 requested=transform.position;PlaceOnSupport(requested);if(dropped)ChooseClearPlacement(requested);
            body=GetComponent<Rigidbody>();if(body==null)body=gameObject.AddComponent<Rigidbody>();ConfigureBody(interaction.amount);
            initialized=true;
        }
        void Start()
        {
            var interaction=GetComponent<IslandInteraction>();if(interaction==null)return;
            if(!initialized&&modelPrefab!=null&&model==null)Build(interaction);
            else {body=GetComponent<Rigidbody>();solid=GetComponent<BoxCollider>();if(body!=null)ConfigureBody(interaction.amount);initialized=true;}
        }
        void ConfigureBody(int amount)
        {
            var info=IslandItems.Get(itemId);body.mass=Mathf.Clamp((info!=null?info.weight:.1f)*Mathf.Max(1,amount),.08f,5);
            body.isKinematic=!dropped;body.useGravity=dropped;body.linearDamping=2.5f;body.angularDamping=5;body.interpolation=dropped?RigidbodyInterpolation.Interpolate:RigidbodyInterpolation.None;body.collisionDetectionMode=dropped?CollisionDetectionMode.ContinuousSpeculative:CollisionDetectionMode.Discrete;body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
            if(dropped&&supportedOnSpawn)body.Sleep();else if(dropped)body.WakeUp();
        }
        void FixedUpdate()
        {
            if(!dropped||!floats||body==null||body.isKinematic||body.position.y>waterLevel+.05f)return;
            // Buoyancy keeps a real fraction of the model underwater; there is no decorative hover or bob.
            float target=waterLevel-localBounds.size.y*immersion;float acceleration=(target-body.position.y)*48-body.linearVelocity.y*10-Physics.gravity.y;
            body.AddForce(Vector3.up*(acceleration*body.mass),ForceMode.Force);body.linearDamping=5;
        }
        public void PlaceOnSupport(Vector3 requested)
        {
            RaycastHit floor;bool supported=FindSupport(requested,out floor);supportedOnSpawn=supported;
            float yaw=transform.eulerAngles.y;
            bool water=requested.y<=waterLevel+.1f&&(!supported||floor.point.y<waterLevel-.03f);
            if(water&&floats){supportedOnSpawn=false;transform.position=new Vector3(requested.x,waterLevel-localBounds.size.y*immersion,requested.z);transform.rotation=Quaternion.Euler(0,yaw,0);return;}
            if(water&&dropped){supportedOnSpawn=false;transform.position=requested;transform.rotation=Quaternion.Euler(0,yaw,0);return;}
            float bottom=solid!=null?solid.center.y-solid.size.y*.5f:localBounds.min.y;
            if(supported){transform.rotation=Quaternion.FromToRotation(Vector3.up,floor.normal)*Quaternion.Euler(0,yaw,0);transform.position=floor.point+floor.normal*(.004f-bottom);}
            else {transform.position=requested;transform.rotation=Quaternion.Euler(0,yaw,0);}
        }
        void ChooseClearPlacement(Vector3 requested)
        {
            if(!supportedOnSpawn||solid==null)return;
            float spacing=Mathf.Max(.35f,Mathf.Max(localBounds.size.x,localBounds.size.z)+.08f);
            for(int attempt=0;attempt<17;attempt++)
            {
                if(attempt>0){float angle=(attempt-1)%8*Mathf.PI*.25f;float radius=spacing*(attempt<=8?1:2);PlaceOnSupport(requested+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius));}
                int count=Physics.OverlapBoxNonAlloc(transform.TransformPoint(solid.center),solid.size*.5f-Vector3.one*.001f,placementHits,transform.rotation,~((1<<28)|(1<<29)),QueryTriggerInteraction.Ignore);bool clear=true;
                for(int i=0;i<count;i++)if(placementHits[i]!=null&&!placementHits[i].transform.IsChildOf(transform)){clear=false;break;}
                if(clear)return;
            }
            // A crowded location is released to physics rather than frozen in an intersection.
            supportedOnSpawn=false;
        }
        bool FindSupport(Vector3 requested,out RaycastHit floor)
        {
            int count=Physics.RaycastNonAlloc(requested+Vector3.up*2,Vector3.down,groundHits,80,~((1<<28)|(1<<29)),QueryTriggerInteraction.Ignore);floor=new RaycastHit();float closest=float.MaxValue;bool found=false;
            for(int i=0;i<count;i++){var hit=groundHits[i];if(hit.collider==null||hit.collider.transform.IsChildOf(transform)||hit.collider.GetComponentInParent<SurvivorMotor>()!=null||hit.collider.GetComponentInParent<PickupVisual>()!=null||hit.normal.y<.4f||hit.distance>=closest)continue;closest=hit.distance;floor=hit;found=true;}return found;
        }
        Bounds BoundsInRoot(GameObject visual)
        {
            bool initializedBounds=false;Bounds result=new Bounds();
            foreach(var filter in visual.GetComponentsInChildren<MeshFilter>(true))
            {
                if(filter.sharedMesh==null)continue;Bounds b=filter.sharedMesh.bounds;
                for(int corner=0;corner<8;corner++){var point=b.center+Vector3.Scale(b.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1));point=transform.InverseTransformPoint(filter.transform.TransformPoint(point));if(!initializedBounds){result=new Bounds(point,Vector3.zero);initializedBounds=true;}else result.Encapsulate(point);}
            }
            return initializedBounds?result:new Bounds(Vector3.up*.1f,Vector3.one*.2f);
        }
        static void Remove(UnityEngine.Object target){if(target==null)return;if(Application.isPlaying)Destroy(target);else DestroyImmediate(target);}
    }
}
