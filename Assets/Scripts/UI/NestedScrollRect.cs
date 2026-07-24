using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Script này giúp các danh sách dọc (như Home, Shop) không cản trở việc vuốt ngang của ViewPager
[RequireComponent(typeof(ScrollRect))]
public class NestedScrollRect : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private ScrollRect parentScrollRect;
    private ScrollRect thisScrollRect;
    private bool routeToParent = false;

    void Awake()
    {
        thisScrollRect = GetComponent<ScrollRect>();
        
        // Tìm ViewPager (ScrollRect cha)
        Transform parentTransform = transform.parent;
        while (parentTransform != null)
        {
            parentScrollRect = parentTransform.GetComponent<ScrollRect>();
            if (parentScrollRect != null) break;
            parentTransform = parentTransform.parent;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (parentScrollRect == null) return;

        // Tính hướng vuốt thực tế từ lúc chạm vào đến lúc bắt đầu vuốt (vượt qua drag threshold)
        Vector2 dragDelta = eventData.position - eventData.pressPosition;

        // Nếu vuốt ngang nhiều hơn vuốt dọc -> Chuyển quyền cho ViewPager
        if (Mathf.Abs(dragDelta.x) > Mathf.Abs(dragDelta.y))
        {
            routeToParent = true;
            // Tắt tạm ScrollRect dọc này để nó không kéo list lên xuống
            thisScrollRect.enabled = false; 
            
            // Khởi động sự kiện vuốt ngang cho ViewPager VÀ tất cả các script trên ViewPager (ví dụ ViewPagerSnap)
            ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.beginDragHandler);
        }
        else
        {
            routeToParent = false;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (routeToParent && parentScrollRect != null)
        {
            ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.dragHandler);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (routeToParent && parentScrollRect != null)
        {
            ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.endDragHandler);
            routeToParent = false;
            
            // Bật lại ScrollRect dọc
            thisScrollRect.enabled = true; 
        }
    }
}
