using UnityEngine;
using UnityEngine.InputSystem;
using Spine.Unity;

public class DuckInputManager : MonoBehaviour
{
    private DuckDragController currentDraggedDuck = null;
    private float dragThreshold = 20f;
    private Vector2 pointerDownPos;
    private bool isPointerDown = false;

    private bool hasLoggedNullPointer = false;

    void Update()
    {
        if (Pointer.current == null) 
        {
            if (!hasLoggedNullPointer)
            {
                Debug.Log("[DuckInputManager] 🚨 LỖI: Pointer.current bị NULL! Hệ thống New Input System chưa được kích hoạt hoặc thiết bị không có chuột/cảm ứng.");
                hasLoggedNullPointer = true;
            }
            return;
        }

        // 1. POINTER DOWN (Chạm tay)
        if (Pointer.current.press.wasPressedThisFrame)
        {
            Vector2 mousePos = Pointer.current.position.ReadValue();
            Vector2 worldPos = Camera.main.ScreenToWorldPoint(mousePos);
            
            // Dò tất cả các collider tại điểm chạm
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
            Debug.Log($"[DuckInputManager] 🖱️ Màn hình bị chạm tại {worldPos}. Tìm thấy {hits.Length} Colliders!");

            DuckDragController topDuck = null;
            int maxOrder = int.MinValue;

            // Lọc ra con vịt nằm trên cùng bằng sortingOrder (Xuyên qua mọi cái ghế)
            foreach(var hit in hits)
            {
                DuckDragController duck = hit.GetComponent<DuckDragController>();
                if (duck != null && !duck.hasWon)
                {
                    MeshRenderer mr = duck.skeletonAnimation != null ? duck.skeletonAnimation.GetComponent<MeshRenderer>() : null;
                    int order = mr != null ? mr.sortingOrder : 0;
                    if (order > maxOrder)
                    {
                        maxOrder = order;
                        topDuck = duck;
                    }
                }
            }

            if (topDuck != null)
            {
                Debug.Log($"[DuckInputManager] ✅ Đã chọn được Vịt: {topDuck.gameObject.name} (SortingOrder cao nhất: {maxOrder})");
                currentDraggedDuck = topDuck;
                isPointerDown = true;
                pointerDownPos = mousePos;
                currentDraggedDuck.OnManualPointerDown();
            }
            else
            {
                Debug.Log($"[DuckInputManager] ❌ Nhấn trượt! Không trúng con Vịt nào hợp lệ.");
            }
        }

        // 2. BEGIN DRAG (Bắt đầu kéo)
        if (isPointerDown && currentDraggedDuck != null && !currentDraggedDuck.isDragging)
        {
            Vector2 mousePos = Pointer.current.position.ReadValue();
            if (Vector2.Distance(pointerDownPos, mousePos) > dragThreshold)
            {
                if (currentDraggedDuck.introManager == null || currentDraggedDuck.introManager.CanDrag())
                {
                    currentDraggedDuck.OnManualBeginDrag(mousePos);
                }
            }
        }

        // 3. DRAG (Đang kéo)
        if (currentDraggedDuck != null && currentDraggedDuck.isDragging)
        {
            Vector2 mousePos = Pointer.current.position.ReadValue();
            currentDraggedDuck.OnManualDrag(mousePos);
        }

        // 4. POINTER UP (Thả tay)
        if (Pointer.current.press.wasReleasedThisFrame)
        {
            if (currentDraggedDuck != null)
            {
                if (currentDraggedDuck.isDragging)
                {
                    currentDraggedDuck.OnManualEndDrag();
                }
                else if (isPointerDown)
                {
                    // Nếu chỉ tap nhẹ mà không kéo
                    currentDraggedDuck.ToggleInfoBubble();
                }
                currentDraggedDuck = null;
            }
            isPointerDown = false;
        }
    }
}
