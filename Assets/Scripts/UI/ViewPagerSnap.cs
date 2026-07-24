using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections;

// Script này giúp tạo hiệu ứng "Hút trang" (Snap) giống ViewPager khi vuốt ScrollRect
[ExecuteAlways]
[RequireComponent(typeof(ScrollRect))]
public class ViewPagerSnap : MonoBehaviour, IEndDragHandler, IBeginDragHandler
{
    private ScrollRect scrollRect;
    private int pageCount;
    private float[] pagePositions;
    private int currentPage;
    private bool isDragging;


    [Header("Cài đặt")]
    [Tooltip("Thời gian hút về trang (giây)")]
    public float snapDuration = 0.25f;
    [Tooltip("Tốc độ vuốt tối thiểu để lật trang ngay lập tức")]
    public float swipeVelocityThreshold = 500f;
    [Tooltip("Phần trăm trang cần vuốt để lật (0.2 = vuốt 20% là lật)")]
    public float swipeDistanceThreshold = 0.2f;

    public Action<int> OnPageChanged;

    public void Setup(int count, int startPage = 0)
    {
        scrollRect = GetComponent<ScrollRect>();
        pageCount = count;
        
        // TỰ ĐỘNG THÊM NESTED SCROLL RECT VÀO CÁC SCROLL RECT CON ĐỂ KHÔNG BỊ CHẶN VUỐT NGANG
        ScrollRect[] childScrollRects = GetComponentsInChildren<ScrollRect>(true);
        foreach (var child in childScrollRects)
        {
            if (child != scrollRect)
            {
                if (child.GetComponent<NestedScrollRect>() == null)
                {
                    child.gameObject.AddComponent<NestedScrollRect>();
                }
            }
        }
        
        // TỰ ĐỘNG CĂN CHỈNH KÍCH THƯỚC CÁC PANEL BẰNG ĐÚNG CHIỀU RỘNG & CAO CỦA MÀN HÌNH
        RectTransform viewportRect = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();
        float screenWidth = viewportRect.rect.width;
        float screenHeight = viewportRect.rect.height;
        RectTransform contentRect = scrollRect.content;

        if (contentRect != null)
        {
            // BẮT BUỘC CONTENT PHẢI KÉO DÃN CHIỀU CAO BẰNG VỚI VIEWPORT (KHẮC PHỤC LỖI BẢN ĐỒ VÀ NỀN BỊ TREO)
            contentRect.anchorMin = new Vector2(contentRect.anchorMin.x, 0f);
            contentRect.anchorMax = new Vector2(contentRect.anchorMax.x, 1f);
            contentRect.offsetMin = new Vector2(contentRect.offsetMin.x, 0f);
            contentRect.offsetMax = new Vector2(contentRect.offsetMax.x, 0f);

            for (int i = 0; i < contentRect.childCount; i++)
            {
                RectTransform child = contentRect.GetChild(i) as RectTransform;
                if (child != null)
                {
                    LayoutElement layout = child.GetComponent<LayoutElement>();
                    if (layout == null) layout = child.gameObject.AddComponent<LayoutElement>();
                    layout.preferredWidth = screenWidth;
                    layout.preferredHeight = screenHeight;
                }
            }
        }

        if (pageCount <= 1) return;

        pagePositions = new float[pageCount];
        float distance = 1f / (pageCount - 1);
        for (int i = 0; i < pageCount; i++)
        {
            pagePositions[i] = i * distance;
        }

        currentPage = Mathf.Clamp(startPage, 0, pageCount - 1);
        SetPageInstant(currentPage);
    }

    private bool isSnapping;
    private float targetNormalizedPosition;
    private float startNormalizedPosition;
    private float snapStartTime;

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = true;
        isSnapping = false; // Ngừng hút ngay khi người dùng chạm vào
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
        if (pageCount <= 1) return;

        float currentPos = scrollRect.horizontalNormalizedPosition;
        float distanceBetweenPages = 1f / (pageCount - 1);
        
        int targetPage = currentPage;
        float delta = currentPos - pagePositions[currentPage];

        // Vuốt sang phải (để sang trang bên trái)
        if (delta < -distanceBetweenPages * swipeDistanceThreshold || scrollRect.velocity.x > swipeVelocityThreshold)
        {
            targetPage = currentPage - 1;
        }
        // Vuốt sang trái (để sang trang bên phải)
        else if (delta > distanceBetweenPages * swipeDistanceThreshold || scrollRect.velocity.x < -swipeVelocityThreshold)
        {
            targetPage = currentPage + 1;
        }

        GoToPage(targetPage);
    }

    public void GoToPage(int pageIndex)
    {
        if (pageCount <= 1) return;
        
        pageIndex = Mathf.Clamp(pageIndex, 0, pageCount - 1);
        
        targetNormalizedPosition = pagePositions[pageIndex];
        startNormalizedPosition = scrollRect.horizontalNormalizedPosition;
        snapStartTime = Time.unscaledTime;
        isSnapping = true;
        
        // Ngăn ScrollRect tự trôi theo quán tính cũ
        scrollRect.velocity = Vector2.zero;

        // Báo cho SimpleTabController biết là trang đã đổi
        if (currentPage != pageIndex)
        {
            currentPage = pageIndex;
            OnPageChanged?.Invoke(currentPage);
        }
    }

    public void SetPageInstant(int pageIndex)
    {
        if (pageCount <= 1) return;
        pageIndex = Mathf.Clamp(pageIndex, 0, pageCount - 1);
        currentPage = pageIndex;

        targetNormalizedPosition = pagePositions[pageIndex];
        isSnapping = false;
        scrollRect.horizontalNormalizedPosition = targetNormalizedPosition;
        scrollRect.velocity = Vector2.zero;
        
        OnPageChanged?.Invoke(currentPage);
    }

    private void LateUpdate()
    {
        // Chạy trong LateUpdate để đảm bảo ghi đè lên những tính toán của ScrollRect
        if (isSnapping && !isDragging)
        {
            float elapsedTime = Time.unscaledTime - snapStartTime;
            float t = elapsedTime / snapDuration;

            if (t >= 1f)
            {
                scrollRect.horizontalNormalizedPosition = targetNormalizedPosition;
                isSnapping = false;
            }
            else
            {
                // Thuật toán Ease-Out: Nhanh dứt khoát lúc đầu, chậm một xíu lúc sau
                t = 1f - (1f - t) * (1f - t); 
                scrollRect.horizontalNormalizedPosition = Mathf.Lerp(startNormalizedPosition, targetNormalizedPosition, t);
            }
        }
    }

#if UNITY_EDITOR
    // BẢN XEM TRƯỚC: Đoạn code này giúp giao diện không bị nát trong màn hình Scene lúc đang làm game (chưa bấm Play)
    private void Update()
    {
        if (!Application.isPlaying)
        {
            RefreshLayoutForEditor();
        }
    }

    private void RefreshLayoutForEditor()
    {
        if (scrollRect == null) scrollRect = GetComponent<ScrollRect>();
        RectTransform viewportRect = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();
        if (viewportRect == null) return;

        float screenWidth = viewportRect.rect.width;
        float screenHeight = viewportRect.rect.height;
        RectTransform contentRect = scrollRect.content;

        if (contentRect != null && screenWidth > 0 && screenHeight > 0)
        {
            contentRect.anchorMin = new Vector2(contentRect.anchorMin.x, 0f);
            contentRect.anchorMax = new Vector2(contentRect.anchorMax.x, 1f);
            contentRect.offsetMin = new Vector2(contentRect.offsetMin.x, 0f);
            contentRect.offsetMax = new Vector2(contentRect.offsetMax.x, 0f);

            bool needsRebuild = false;
            for (int i = 0; i < contentRect.childCount; i++)
            {
                RectTransform child = contentRect.GetChild(i) as RectTransform;
                if (child != null)
                {
                    LayoutElement layout = child.GetComponent<LayoutElement>();
                    if (layout == null) layout = child.gameObject.AddComponent<LayoutElement>();
                    
                    if (Mathf.Abs(layout.preferredWidth - screenWidth) > 0.1f || Mathf.Abs(layout.preferredHeight - screenHeight) > 0.1f)
                    {
                        layout.preferredWidth = screenWidth;
                        layout.preferredHeight = screenHeight;
                        needsRebuild = true;
                    }
                }
            }
            if (needsRebuild) UnityEngine.UI.LayoutRebuilder.MarkLayoutForRebuild(contentRect);
        }
    }
#endif
}
