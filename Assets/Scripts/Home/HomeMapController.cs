using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro; // Nếu bạn dùng TextMeshPro

public class HomeMapController : MonoBehaviour
{
    [Header("--- MAP SETTINGS ---")]
    public GameObject seatPrefab;
    public Transform contentContainer;
    public ScrollRect scrollRect;

    [Header("--- HIỆU ỨNG TIỀN BAY ---")]
    public GameObject coinPrefab; // Kéo Prefab đồng vàng (có gắn UICoinAnimator) vào đây
    public RectTransform topBarCoinIcon; // Kéo Icon Đồng Tiền trên TopBar vào đây
    public TextMeshProUGUI topBarCoinText; // Kéo Text chứa số tiền vào đây

    [Header("--- HARD LEVEL SETTINGS ---")]
    public GameObject hardUI; // Kéo object "Hard" vào đây

    private int totalLevelsInGame = 10; 
    private SeatNodeUI[] generatedSeats;

    // --- OBJECT POOL CHO TIỀN (Chống Lag) ---
    private List<UICoinAnimator> coinPool = new List<UICoinAnimator>();

    private UICoinAnimator GetCoinFromPool(Transform parent)
    {
        // 1. Tìm trong kho xem có đồng nào đang rảnh (đã bị ẩn) không
        foreach (var coin in coinPool)
        {
            if (coin != null && !coin.gameObject.activeInHierarchy)
            {
                coin.transform.SetParent(parent);
                coin.gameObject.SetActive(true);
                return coin;
            }
        }
        
        // 2. Nếu kho hết sạch tiền rảnh, TỚI LÚC NÀY MỚI PHẢI DÙNG INSTANTIATE
        GameObject newCoin = Instantiate(coinPrefab, parent);
        UICoinAnimator anim = newCoin.GetComponent<UICoinAnimator>();
        coinPool.Add(anim);
        return anim;
    }

    IEnumerator Start()
    {
        // Kiểm tra xem có phải vừa thắng game về không?
        int justCompletedLevel = GameDataManager.JustCompletedLevel;
        int unlockedLevel = GameDataManager.UnlockedLevel;
        
        // Nếu vừa thắng, map sẽ hiển thị như lúc chưa thắng (để tí nữa biểu diễn hiệu ứng mở khóa)
        int startingLevelToBuild = (justCompletedLevel != -1) ? justCompletedLevel : unlockedLevel;

        // Bật/tắt cục UI Hard nếu đang ở Level 6
        if (hardUI != null)
        {
            hardUI.SetActive(unlockedLevel == 6);
        }

        BuildMap(startingLevelToBuild);

        // [TỐI ƯU HÓA] Ép Unity tính toán toàn bộ kích thước Layout UI NGAY LẬP TỨC trong frame này
        // Thay vì chờ 2 frames (gây ra hiện tượng chớp/giật màn hình khi mới vào), ta bắt nó làm luôn!
        Canvas.ForceUpdateCanvases();
        if (contentContainer != null)
        {
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(contentContainer.GetComponent<RectTransform>());
        }

        // Vị trí mặc định luôn là dưới cùng (cái ghế thấp nhất) được thiết lập ngay trước khi render frame đầu tiên
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 0f;
        }

        // BẮT ĐẦU ĐẠO DIỄN KỊCH BẢN NẾU VỪA CHIẾN THẮNG TRỞ VỀ
        if (justCompletedLevel != -1)
        {
            yield return StartCoroutine(LevelUpSequence(justCompletedLevel, unlockedLevel));
        }
        else
        {
            // Cập nhật số tiền hiển thị bình thường nếu không có hiệu ứng
            UpdateCoinText();
        }
    }

    void BuildMap(int baseLevel)
    {
        RectTransform viewportRect = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();
        float viewportHeight = viewportRect.rect.height;
        
        VerticalLayoutGroup layout = contentContainer.GetComponent<VerticalLayoutGroup>();
        float spacing = layout != null ? layout.spacing : 0f;
        
        // TỰ ĐỘNG ĐO CHIỀU CAO THỰC TẾ (Không fix cứng số 238 nữa vì kích thước Prefab thực tế là 195)
        float seatHeight = seatPrefab.GetComponent<RectTransform>().rect.height + spacing; 

        int bleedCount = 2; 
        float peekAmount = seatHeight / 2f; 
        float hiddenPadding = (bleedCount * seatHeight) + peekAmount;
        
        // Chỉ đẻ ra vừa đủ số ghế để lấp đầy màn hình (Tạo sương mù, chặn user vuốt nhìn lén các level cao)
        int requiredSeats = Mathf.CeilToInt((viewportHeight + hiddenPadding) / seatHeight) + 1; 

        // Nếu số ghế cần đẻ vượt quá tổng số level còn lại của game thì cắt gọt lại
        int maxSeatsPossible = totalLevelsInGame - baseLevel + 1;
        if (requiredSeats > maxSeatsPossible) requiredSeats = maxSeatsPossible;

        if (requiredSeats <= 0) return;

        generatedSeats = new SeatNodeUI[requiredSeats];

        for(int i = 0; i < requiredSeats; i++)
        {
            GameObject newSeat = Instantiate(seatPrefab, contentContainer);
            newSeat.transform.SetAsFirstSibling();

            int levelNumber = baseLevel + i;
            SeatNodeUI seatUI = newSeat.GetComponent<SeatNodeUI>();
            generatedSeats[i] = seatUI;

            if (seatUI != null)
            {
                // Chỉ cái ghế dưới cùng (i==0) là đang Mở (Vàng), các ghế trên là Khóa (Xám)
                bool isCurrentLevel = (i == 0);
                bool isTopLevel = (levelNumber == totalLevelsInGame);
                seatUI.SetupNode(levelNumber, isCurrentLevel, isTopLevel);
            }
        }
        // 3. Căn chỉnh UI để luôn đè cái ghế cuối cùng xuống gần nút Play
        RecalculatePadding();
    }

    // ==========================================
    // NÚT PLAY ĐƯỢC BẤM (CHUYỂN SANG PLAY SCENE)
    // ==========================================
    public void OnPlayButtonClicked()
    {
        Debug.Log("👉 [OnPlayButtonClicked] Chuẩn bị vào game...");

        // 1. Lưu lại level đang chuẩn bị chơi vào bộ nhớ
        GameDataManager.CurrentPlayingLevel = GameDataManager.UnlockedLevel;
        
        // 2. Chuyển scene sang màn chơi game (PlayScene)
        // Nếu tên scene thực tế của bạn khác (ví dụ "taxi_level1"), hãy đổi lại chuỗi "PlayScene" dưới đây!
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene("PlayScene");
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("PlayScene");
        }
    }

    // ==========================================
    // ĐẠO DIỄN VỞ KỊCH (LEVEL UP SEQUENCE)
    // ==========================================
    IEnumerator LevelUpSequence(int completedLevel, int newUnlockedLevel)
    {
        // 1. Chờ người chơi định hình màn hình 0.5 giây
        yield return new WaitForSeconds(0.5f);

        // 2. Bắn tiền từ Ghế bay lên TopBar
        // Đọc số tiền thưởng thực tế đã được WinPanelController ghi lại
        int rewardAmount = GameDataManager.PendingCoinReward;
        if (rewardAmount <= 0) rewardAmount = GameDataManager.RemoteLevelRewardCoin; // Fallback an toàn

        // Xóa nợ để lần sau không bị cộng dồn
        GameDataManager.PendingCoinReward = 0;

        // Số xu đẻ ra bằng đúng số tiền thưởng (nếu = 10 thì đẻ 10, = 20 thì đẻ 20)
        // Nhưng tối đa chỉ đẻ 30 xu để chống lag/treo máy nếu chỉnh Remote Config lên 1000 vàng
        int coinsToSpawn = Mathf.Min(rewardAmount, 30); 
        int coinValue = (coinsToSpawn > 0) ? (rewardAmount / coinsToSpawn) : 0; 
        
        int coinsArrived = 0;
        
        // Tọa độ xuất phát là cái ghế dưới cùng (index 0)
        Vector3 startPos = generatedSeats[0].transform.position;

        // TÌM ROOT CANVAS ĐỂ SPAWN TIỀN LÊN LỚP CAO NHẤT (Tránh bị Viewport Mask che mất)
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        Transform spawnRoot = (rootCanvas != null) ? rootCanvas.transform : transform;

        Debug.Log($"👉 [LevelUpSequence] Sắp đẻ tiền. StartPos: {startPos}. SpawnRoot Z: {spawnRoot.position.z}");

        // Tạo mảng để lưu giữ 10 đồng tiền
        List<UICoinAnimator> spawnedCoins = new List<UICoinAnimator>();

        // GIAI ĐOẠN 1: TÁI SỬ DỤNG TIỀN VÀ NẢY LÊN TRÊN GHẾ
        for (int i = 0; i < coinsToSpawn; i++)
        {
            // GỌI TIỀN TỪ TRONG KHO RA (Tuyệt đối không đẻ mới nếu kho còn)
            UICoinAnimator coinAnim = GetCoinFromPool(spawnRoot);
            
            // Xóa rác Z (Lấy đúng tọa độ Z của Canvas để không bị lọt ra ngoài camera)
            coinAnim.transform.position = new Vector3(startPos.x, startPos.y, spawnRoot.position.z);
            coinAnim.transform.localScale = Vector3.one;

            if (coinAnim == null) Debug.LogError("❌ THIẾU SCRIPT UICoinAnimator TRÊN COIN PREFAB!");

            spawnedCoins.Add(coinAnim);

            // Bắn tung tóe lên thành 1 đống
            coinAnim.BurstCoin(coinAnim.transform.position);

            // Nảy ra TỪNG ĐỒNG một (Cách nhau 0.05s để phun 20 đồng trong vòng 1 giây)
            yield return new WaitForSeconds(0.05f); 
        }

        // Chờ 0.5s để người chơi ngắm trọn vẹn đống tiền vừa đẻ ra
        yield return new WaitForSeconds(0.5f);

        // GIAI ĐOẠN 2: TẤT CẢ CÙNG BAY LÊN TOPBAR
        for (int i = 0; i < spawnedCoins.Count; i++)
        {
            if (spawnedCoins[i] != null)
            {
                spawnedCoins[i].FlyToTarget(topBarCoinIcon, () => 
                {
                    coinsArrived++;
                    // Nhảy số tiền mỗi khi 1 đồng bay tới (Mỗi đồng gánh giá trị = coinValue)
                    if (topBarCoinText != null)
                    {
                        // Số tiền hiện tại + số tiền của từng đồng bay tới (Chưa cộng hẳn vào GameData)
                        topBarCoinText.text = (GameDataManager.TotalCoins + (coinValue * coinsArrived)).ToString();
                        
                        // Hiệu ứng phình to nhẹ cái icon tiền
                        topBarCoinIcon.localScale = Vector3.one * 1.2f;
                        LeanTweenScaleBack(topBarCoinIcon, Vector3.one, 0.1f);
                    }
                });
            }
            yield return new WaitForSeconds(0.03f); // Từng đồng bay cách nhau 1 tí (0.03s bay cho lẹ)
        }

        // Chờ tất cả tiền bay tới nơi
        while (coinsArrived < coinsToSpawn) yield return null;
        
        // BÂY GIỜ MỚI CHÍNH THỨC CỘNG TIỀN VÀO LƯU TRỮ
        GameDataManager.AddCoins(rewardAmount);
        
        UpdateCoinText(); // Chốt số tiền chuẩn xác
        yield return new WaitForSeconds(0.3f);

        // 3. TRƯỢT MAP XUỐNG LEVEL MỚI (SCROLL XUỐNG)
        // Khi ta trượt Viewport lên trên, ghế Level 2 sẽ chạy xuống dưới
        // VẤN ĐỀ CŨ: ScrollRect sẽ khóa (clamp) không cho scroll nếu vượt quá giới hạn.
        // GIẢI PHÁP: Tắt ScrollRect tạm thời, tự dịch chuyển Content bằng tay một khoảng đúng bằng khoảng cách giữa 2 ghế.
        
        scrollRect.enabled = false; // Tắt chống cự của ScrollRect
        RectTransform contentRT = contentContainer.GetComponent<RectTransform>();
        Vector2 startAnchoredPos = contentRT.anchoredPosition;
        
        // Tính chính xác khoảng cách giữa Ghế 2 và Ghế 1
        float distanceToMove = generatedSeats[1].GetComponent<RectTransform>().anchoredPosition.y - generatedSeats[0].GetComponent<RectTransform>().anchoredPosition.y;
        
        // Vì Ghế 2 nằm trên Ghế 1 (Y lớn hơn), để Ghế 2 tụt xuống vị trí Ghế 1, ta phải dời nguyên cái Content ĐI XUỐNG (trừ đi Y)
        Vector2 targetAnchoredPos = startAnchoredPos - new Vector2(0f, distanceToMove);

        float scrollDuration = 1.0f;
        float elapsed = 0f;
        
        while (elapsed < scrollDuration)
        {
            elapsed += Time.deltaTime;
            // Hàm Ease In Out
            float t = Mathf.SmoothStep(0f, 1f, elapsed / scrollDuration);
            contentRT.anchoredPosition = Vector2.Lerp(startAnchoredPos, targetAnchoredPos, t);
            yield return null;
        }

        // 4. BIẾN GHẾ 2 THÀNH GHẾ VÀNG (UNLOCKED)
        // Ghế số 2 tương ứng với index 1
        bool isTopLevelForNewSeat = (newUnlockedLevel == totalLevelsInGame);
        generatedSeats[1].SetupNode(newUnlockedLevel, true, isTopLevelForNewSeat);
        
        // Tùy chọn: Thêm hiệu ứng nảy (Bounce) cho ghế số 2
        Transform seat2Icon = generatedSeats[1].seatImage.transform;
        seat2Icon.localScale = Vector3.one * 0.5f;
        float bounceTime = 0;
        while (bounceTime < 0.3f)
        {
            bounceTime += Time.deltaTime;
            seat2Icon.localScale = Vector3.Lerp(Vector3.one * 0.5f, Vector3.one * 1.2f, bounceTime / 0.3f);
            yield return null;
        }
        seat2Icon.localScale = Vector3.one;

        // 5. CẬP NHẬT LẠI LIST GHẾ (BĂNG CHUYỀN - CONVEYOR BELT)
        // Hủy ghế số 1 (cũ) để user không thể cuộn xuống xem lại nữa
        generatedSeats[0].gameObject.SetActive(false);
        Destroy(generatedSeats[0].gameObject);

        // Dịch chuyển mảng (Ghế 2 thành Ghế 1, Ghế 3 thành Ghế 2...)
        for (int i = 0; i < generatedSeats.Length - 1; i++)
        {
            generatedSeats[i] = generatedSeats[i + 1];
        }

        // Sinh ra 1 ghế mới ở trên cùng để lấp chỗ trống bị mất ở dưới (NẾU CÒN LEVEL)
        int topLevelNumber = newUnlockedLevel + generatedSeats.Length - 1;
        
        if (topLevelNumber <= totalLevelsInGame)
        {
            GameObject newTopSeat = Instantiate(seatPrefab, contentContainer);
            newTopSeat.transform.SetAsFirstSibling(); // Đưa lên đỉnh của Layout
            
            SeatNodeUI topSeatUI = newTopSeat.GetComponent<SeatNodeUI>();
            bool isTopLevel = (topLevelNumber == totalLevelsInGame);
            topSeatUI.SetupNode(topLevelNumber, false, isTopLevel); // Khóa
            generatedSeats[generatedSeats.Length - 1] = topSeatUI;
        }
        else
        {
            // Nếu đã kịch trần Level 10, không đẻ thêm nữa, mảng thu hẹp lại
            SeatNodeUI[] newArray = new SeatNodeUI[generatedSeats.Length - 1];
            for (int i = 0; i < newArray.Length; i++)
            {
                newArray[i] = generatedSeats[i];
            }
            generatedSeats = newArray;
        }

        // Tính toán lại Padding để nếu ít ghế quá thì nó tự đẩy xuống chạm đáy
        RecalculatePadding();

        // Ép Unity tính toán lại bố cục ngay lập tức (không chờ đến frame sau)
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRT);

        // Chốt hạ: Dùng verticalNormalizedPosition = 0f để căn chính xác đáy của Content 
        // vào đúng đáy của Viewport. Khắc phục triệt để lỗi giật màn hình khi Content bị co ngắn lại!
        scrollRect.verticalNormalizedPosition = 0f;
        
        // Bật lại thanh cuộn
        scrollRect.enabled = true;

        // 6. XÓA TRÍ NHỚ (HOÀN TẤT)
        // Lần sau quay lại Home sẽ không bị phát lại Animation này nữa
        GameDataManager.JustCompletedLevel = -1;
    }

    private void RecalculatePadding()
    {
        RectTransform viewportRect = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();
        float viewportHeight = viewportRect.rect.height;

        VerticalLayoutGroup layout = contentContainer.GetComponent<VerticalLayoutGroup>();
        if (layout != null) 
        {
            // 1. Đặt tạm padding = 0 để đo CHIỀU CAO THẬT của tất cả các ghế cộng lại
            layout.padding.top = 0;
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentContainer.GetComponent<RectTransform>());
            
            float currentHeight = contentContainer.GetComponent<RectTransform>().rect.height;

            // 2. Đo kích thước thật của 1 ghế để tính Sương mù
            float spacing = layout.spacing;
            float seatHeight = seatPrefab.GetComponent<RectTransform>().rect.height + spacing; 
            int bleedCount = 2; 
            float peekAmount = seatHeight / 2f; 
            float hiddenPadding = (bleedCount * seatHeight) + peekAmount;
            
            // 3. Tính toán khoảng padding cần thiết để lấp đầy màn hình nếu thiếu ghế
            float paddingToFillScreen = viewportHeight - currentHeight;
            int finalPaddingTop = Mathf.RoundToInt(Mathf.Max(-hiddenPadding, paddingToFillScreen));

            Debug.Log($"[RecalculatePadding] ViewportH: {viewportHeight} | CurrentH (Thật): {currentHeight} | SeatH: {seatHeight}");
            Debug.Log($"[RecalculatePadding] -hiddenPadding: {-hiddenPadding} | paddingToFillScreen: {paddingToFillScreen}");
            Debug.Log($"[RecalculatePadding] => Chọn padding.top: {finalPaddingTop}");

            layout.padding.top = finalPaddingTop;
            
            // Ép layout update ngay để áp dụng
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentContainer.GetComponent<RectTransform>());
        }
    }

    private void UpdateCoinText()
    {
        if (topBarCoinText != null)
        {
            topBarCoinText.text = GameDataManager.TotalCoins.ToString();
        }
    }

    // Hàm tự chế mô phỏng thu nhỏ lại (giống iTween)
    private void LeanTweenScaleBack(Transform target, Vector3 finalScale, float time)
    {
        StartCoroutine(ScaleBackRoutine(target, finalScale, time));
    }
    private IEnumerator ScaleBackRoutine(Transform target, Vector3 finalScale, float time)
    {
        float t = 0;
        Vector3 start = target.localScale;
        while (t < time)
        {
            t += Time.deltaTime;
            target.localScale = Vector3.Lerp(start, finalScale, t / time);
            yield return null;
        }
        target.localScale = finalScale;
    }
}