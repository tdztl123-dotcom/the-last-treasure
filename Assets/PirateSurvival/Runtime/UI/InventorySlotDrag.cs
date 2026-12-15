using UnityEngine;
using UnityEngine.EventSystems;

namespace PirateSurvival
{
    public class InventorySlotDrag : MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IDropHandler,IPointerClickHandler
    {
        public IslandHUD hud;public int index;static InventorySlotDrag source;bool dragging;
        public void OnBeginDrag(PointerEventData e){if(e.button!=PointerEventData.InputButton.Left||hud==null)return;dragging=hud.BeginDragSlot(index,e.position);if(dragging)source=this;}
        public void OnDrag(PointerEventData e){if(dragging&&hud!=null)hud.DragSlot(e.position);}
        public void OnEndDrag(PointerEventData e){dragging=false;if(source==this)source=null;if(hud!=null)hud.EndDragSlot();}
        public void OnDrop(PointerEventData e){if(source!=null&&source.hud==hud&&hud!=null)hud.MoveSlot(source.index,index);}
        public void OnPointerClick(PointerEventData e){if(hud==null||dragging)return;if(e.button==PointerEventData.InputButton.Right)hud.SplitSlot(index);else if(e.button==PointerEventData.InputButton.Left&&e.clickCount==2)hud.UseSlot(index);}
        void OnDisable(){dragging=false;if(source==this)source=null;if(hud!=null)hud.EndDragSlot();}
    }
}
