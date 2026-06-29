using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class TabItem
{
    public Button tabButton;            // Cái Nút (ShopTab, HomeTab, BookTab)
    public GameObject labelText;        // Chữ (Bật/Tắt)
    public RectTransform iconToMove;    // Icon (Đẩy lên/Kéo xuống)
}

[DefaultExecutionOrder(-50)] // Chạy trước tất cả mọi người nhưng PHẢI SAU CanvasScaler (CanvasScaler chạy ở Awake/OnEnable)
public class SimpleTabController : MonoBehaviour
{
    public List<TabItem> tabs;
    public RectTransform sharedBackground; // Cái nền chạy chung
    public ViewPagerSnap viewPager;        // Link tới cái ScrollView ngang chứa các Panel
    public int defaultTabIndex = 1;

    [Header("Cài đặt Animation")]
    public float activeY = 60f;           // Độ cao khi nhô lên
    public float inactiveY = 0f;          // Độ cao khi lặn xuống
    public float animationDuration = 0.2f; // Thời gian trượt (giây)

    private Coroutine animCoroutine;

    void Start()
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i; 
            if (tabs[i].tabButton != null)
            {
                tabs[i].tabButton.onClick.AddListener(() => SelectTab(index));
            }
        }
        
        // Ép Unity xếp hàng Horizontal Layout Group NGAY LẬP TỨC (Không cần chờ 1 frame)
        if (tabs.Count > 0 && tabs[0].tabButton != null)
        {
            RectTransform parentRect = tabs[0].tabButton.transform.parent.GetComponent<RectTransform>();
            if (parentRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
            }
        }
        
        // Link ViewPager
        if (viewPager != null)
        {
            viewPager.Setup(tabs.Count, defaultTabIndex);
            // Lắng nghe sự kiện khi người dùng vuốt chuyển trang
            viewPager.OnPageChanged = (pageIndex) => 
            {
                // Chỉ chạy animation các icon ở Bottom Nav, không gọi ngược lại ViewPager
                if (animCoroutine != null) StopCoroutine(animCoroutine);
                animCoroutine = StartCoroutine(AnimateBottomNavOnly(pageIndex));
            };
        }
        else
        {
            InstantSetTab(defaultTabIndex);
        }
    }

    public void SelectTab(int selectedIndex)
    {
        // Khi người dùng bấm vào nút ở BottomNav, ra lệnh cho ViewPager tự động trượt sang trang đó
        if (viewPager != null) 
        {
            viewPager.GoToPage(selectedIndex);
        }
        else
        {
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            animCoroutine = StartCoroutine(AnimateBottomNavOnly(selectedIndex));
        }
    }

    private void InstantSetTab(int selectedIndex)
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            bool isActive = (i == selectedIndex);
            if (tabs[i].labelText != null) tabs[i].labelText.SetActive(isActive);

            if (tabs[i].iconToMove != null)
            {
                Vector2 pos = tabs[i].iconToMove.anchoredPosition;
                pos.y = isActive ? activeY : inactiveY;
                tabs[i].iconToMove.anchoredPosition = pos;
            }
        }

        if (sharedBackground != null && tabs[selectedIndex].tabButton != null)
        {
            // Dùng tọa độ thế giới (World Position) để độ chuẩn xác là 100% không bị lệch Anchor
            Vector3 bgPos = sharedBackground.position;
            bgPos.x = tabs[selectedIndex].tabButton.transform.position.x;
            sharedBackground.position = bgPos;
        }
    }

    private IEnumerator AnimateBottomNavOnly(int selectedIndex)
    {
        float elapsedTime = 0f;

        // Lưu vị trí X hiện tại của cái Nền trắng (World Space)
        float startBgX = sharedBackground.position.x;
        float targetBgX = tabs[selectedIndex].tabButton.transform.position.x;

        // Lưu vị trí Y hiện tại của các Icon
        float[] startIconYs = new float[tabs.Count];
        for (int i = 0; i < tabs.Count; i++)
        {
            if (tabs[i].iconToMove != null) startIconYs[i] = tabs[i].iconToMove.anchoredPosition.y;
            
            bool isActive = (i == selectedIndex);
            if (tabs[i].labelText != null) tabs[i].labelText.SetActive(isActive);
        }

        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / animationDuration;
            t = Mathf.SmoothStep(0f, 1f, t); 

            // 1. Trượt Nền trắng (World Space)
            if (sharedBackground != null)
            {
                Vector3 bgPos = sharedBackground.position;
                bgPos.x = Mathf.Lerp(startBgX, targetBgX, t);
                sharedBackground.position = bgPos;
            }

            // 2. Nhấc/hạ các Icon
            for (int i = 0; i < tabs.Count; i++)
            {
                if (tabs[i].iconToMove != null)
                {
                    float targetY = (i == selectedIndex) ? activeY : inactiveY;
                    Vector2 iconPos = tabs[i].iconToMove.anchoredPosition;
                    iconPos.y = Mathf.Lerp(startIconYs[i], targetY, t);
                    tabs[i].iconToMove.anchoredPosition = iconPos;
                }
            }
            yield return null;
        }

        InstantSetTab(selectedIndex); 
    }
}
