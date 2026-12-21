using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace RewriteRules.Workshop
{
    // Horizontal gestures go to ScrollRect; a vertical lift picks a piece up off the tray.
    // 横向手势滚动托盘，纵向手势拖动可用活字。
    public sealed class FourTypeDrag : MonoBehaviour,
                                       IInitializePotentialDragHandler,
                                       IBeginDragHandler,
                                       IDragHandler,
                                       IEndDragHandler
    {
        FourTypeAssembler owner;
        ScrollRect scroller;
        int id;
        bool permitted, horizontal, lifted;

        public void Init(FourTypeAssembler a, ScrollRect s, int p, bool allow)
        {
            owner = a;
            scroller = s;
            id = p;
            permitted = allow;
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            scroller.OnInitializePotentialDrag(e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            e.eligibleForClick = false;
            Vector2 d = e.position - e.pressPosition;
            horizontal = Mathf.Abs(d.x) >= Mathf.Abs(d.y);
            lifted = !horizontal && permitted && owner.BeginPieceDrag(id, e);
            if (horizontal)
                scroller.OnBeginDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (horizontal)
                scroller.OnDrag(e);
            else if (lifted)
                owner.MoveGhost(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (horizontal)
                scroller.OnEndDrag(e);
            else if (lifted)
                owner.EndPieceDrag(id, e);
        }
    }
}
