using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections;

// Script này giúp tạo hiệu ứng "Hút trang" (Snap) giống ViewPager khi vuốt ScrollRect
[ExecuteAlways]
[DefaultExecutionOrder(100)] // Chạy SAU ScrollRect của Unity để đè lại vị trí
[RequireComponent(typeof(ScrollRect))]
public class ViewPagerSnap : MonoBehaviour, IEndDragHandler, IBeginDragHandler
{
    private ScrollRect scrollRect;
    private int pageCount;
    private float[] pagePositions;
    private int currentPage;
    private bool isDragging;
    private Coroutine snapCoroutine;

    [Header("Cài đặt")]
    [Tooltip("Tốc độ hút về trang")]
    public float snapSpeed = 10f;
    [Tooltip("Tốc độ vuốt tối thiểu để lật trang ngay lập tức")]
    public float swipeVelocityThreshold = 500f;
    [Tooltip("Phần trăm trang cần vuốt để lật (0.2 = vuốt 20% là lật)")]
    public float swipeDistanceThreshold = 0.2f;

    public Action<int> OnPageChanged;

    public void Setup(int count, int startPage = 0)
    {
        scrollRect = GetComponent<ScrollRect>();
        pageCount = count;
        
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
            // Ép Unity xếp lại kích thước ngay lập tức
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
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

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = true;
        if (snapCoroutine != null) StopCoroutine(snapCoroutine);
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
        
        if (snapCoroutine != null) StopCoroutine(snapCoroutine);
        snapCoroutine = StartCoroutine(SnapToPosition(pagePositions[pageIndex]));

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
        
        Canvas.ForceUpdateCanvases(); // Bắt buộc ScrollRect nhận diện kích thước mới

        // TỰ TÍNH TOÁN VÀ ÉP VỊ TRÍ (Bỏ qua giới hạn của ScrollRect ở Frame 0)
        if (scrollRect.content != null && scrollRect.viewport != null)
        {
            float contentWidth = scrollRect.content.rect.width;
            float viewportWidth = scrollRect.viewport.rect.width;
            float targetX = -pagePositions[pageIndex] * Mathf.Max(0, contentWidth - viewportWidth);
            Vector2 pos = scrollRect.content.anchoredPosition;
            pos.x = targetX;
            scrollRect.content.anchoredPosition = pos;
            
            Debug.Log($"[ViewPagerSnap] SetPageInstant({pageIndex}) -> pagePos: {pagePositions[pageIndex]}, cWidth: {contentWidth}, vWidth: {viewportWidth}, targetX: {targetX}, pos.x set to: {scrollRect.content.anchoredPosition.x}");
        }

        scrollRect.horizontalNormalizedPosition = pagePositions[pageIndex];
        scrollRect.velocity = Vector2.zero;
        
        OnPageChanged?.Invoke(currentPage);
    }

    private IEnumerator SnapToPosition(float targetPos)
    {
        scrollRect.velocity = Vector2.zero;
        while (Mathf.Abs(scrollRect.horizontalNormalizedPosition - targetPos) > 0.001f)
        {
            scrollRect.horizontalNormalizedPosition = Mathf.Lerp(scrollRect.horizontalNormalizedPosition, targetPos, Time.deltaTime * snapSpeed);
            yield return null;
        }
        scrollRect.horizontalNormalizedPosition = targetPos;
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
