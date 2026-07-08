using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class LevelIntroManager : MonoBehaviour
{
    [Header("--- TAXI SETTINGS ---")]
    public Transform taxiContainer;
    public GameObject doorClose;
    public GameObject doorOpen;
    public float taxiSlideDistance = 15f; // Khoảng cách xe trượt từ ngoài vào
    public float taxiSlideDuration = 1f;  // Thời gian trượt (giây)
    public Transform carBody; // Chứa toàn bộ thân xe (ngoại trừ bánh xe)

    [Header("--- LEVEL SETTINGS (MOVES) ---")]
    public int maxMoves = 10;
    private int currentMoves;

    [Header("--- UI SETTINGS ---")]
    [HideInInspector] public RectTransform topBar;
    [HideInInspector] public GameObject textIntro;
    [HideInInspector] public GameObject handPick;
    public float topBarSlideDistance = 400f; // Khoảng cách TopBar nằm giấu trên cùng
    public float topBarSlideDuration = 0.5f;

    [Header("--- TUTORIAL DRAG ---")]
    public GameObject handDragTutorial; // Kéo icon bàn tay (ic_hand_drag) vào đây
    public Transform seatTarget;        // Kéo cái ghế mục tiêu vào đây (ví dụ: car_seat_0)

    [Header("--- WIN SCREEN ---")]
    [HideInInspector] public GameObject winPanel;         // Lấy từ PlaySceneUI
    [HideInInspector] public ParticleSystem winFireworks; // Lấy từ PlaySceneUI

    // Biến lưu vị trí chuẩn ban đầu
    private Vector3 taxiOriginalPos;
    private Vector2 topBarOriginalPos;
    private Vector3 textIntroOriginalScale;
    private Vector3 handPickOriginalScale;
    private Vector3 carBodyOriginalLocalPos;
    private Coroutine handAnimCoroutine;
    [HideInInspector] public bool hasTappedDuckOnce = false;
    [HideInInspector] public bool isIntroFinished = false;
    private Vector2 touchStartPos;
    
    private bool hasPlayedWinSequence = false; // Chống gọi 2 lần
    
    private Coroutine dragTutorialCoroutine;
    private Vector3 handDragOriginalScale;
    private Vector3 handDragOffset;

    [Header("--- CHỐNG RUNG (TỰ ĐỘNG TÌM GHẾ & VỊT) ---")]
    public Transform[] nonShakingParts;

    void Awake()
    {
        // TỰ ĐỘNG TÌM ĐẾN TRẠM THU PHÁT SÓNG UI ĐỂ LẤY DATA
        // Việc này giúp Prefab khi đẻ ra không bị Missing Reference
        if (PlaySceneUI.Instance != null)
        {
            topBar = PlaySceneUI.Instance.topBar;
            textIntro = PlaySceneUI.Instance.textIntro;
            handPick = PlaySceneUI.Instance.handPick;
            winPanel = PlaySceneUI.Instance.winPanel;
            winFireworks = PlaySceneUI.Instance.winFireworks;
        }
    }

    void Start()
    {
        // Tự động tìm ghế và vịt để đưa vào danh sách "Chống Rung"
        if (nonShakingParts == null || nonShakingParts.Length == 0)
        {
            System.Collections.Generic.List<Transform> parts = new System.Collections.Generic.List<Transform>();
            if (carBody != null)
            {
                foreach(Transform child in carBody)
                {
                    string childName = child.name.ToLower();
                    if (childName.Contains("seat") || childName.Contains("duck"))
                    {
                        parts.Add(child);
                    }
                }
            }
            nonShakingParts = parts.ToArray();
        }

        // 1. Lưu lại vị trí/kích thước chuẩn (đã thiết kế)
        taxiOriginalPos = taxiContainer.position;
        if (topBar != null) topBarOriginalPos = topBar.anchoredPosition;
        textIntroOriginalScale = textIntro.transform.localScale;
        handPickOriginalScale = handPick.transform.localScale;
        if (carBody != null) carBodyOriginalLocalPos = carBody.localPosition;

        // Reset số lượt đi (Moves)
        currentMoves = maxMoves;
        if (PlaySceneUI.Instance != null)
        {
            PlaySceneUI.Instance.UpdateMovesText(currentMoves);
            if (PlaySceneUI.Instance.losePanel != null)
                PlaySceneUI.Instance.losePanel.SetActive(false);
        }

        // 2. Set trạng thái ban đầu: Giấu xe sang tận bên trái màn hình
        taxiContainer.position = taxiOriginalPos + Vector3.left * taxiSlideDistance;
        
        // Giấu TopBar vuốt lên trên khỏi màn hình
        if (topBar != null) topBar.anchoredPosition = topBarOriginalPos + Vector2.up * topBarSlideDistance;

        // Đóng cửa, đặt Text và Bàn tay về Scale 0 để chuẩn bị mọc lên
        doorClose.SetActive(true);
        doorOpen.SetActive(false);
        
        textIntro.transform.localScale = Vector3.zero;
        handPick.transform.localScale = Vector3.zero;
        textIntro.SetActive(true);
        handPick.SetActive(true);

        if (handDragTutorial != null)
        {
            handDragOriginalScale = handDragTutorial.transform.localScale;
            // Đo đạc ban đầu với con vịt đầu tiên tìm thấy
            DuckDragController firstDuck = FindObjectOfType<DuckDragController>();
            if (firstDuck != null)
            {
                handDragOffset = handDragTutorial.transform.position - firstDuck.transform.position;
            }
            handDragTutorial.SetActive(false);
        }

        // 3. Khởi động chuỗi hành động Intro
        StartCoroutine(IntroSequence());
        
        // Bắt đầu hiệu ứng rung xe (nếu đã gán carBody)
        if (carBody != null) StartCoroutine(CarEngineVibration());
    }

    IEnumerator IntroSequence()
    {
        // Đợi 0.1s cho mượt ngay khi vừa load
        yield return new WaitForSeconds(0.1f);

        // HÀNH ĐỘNG 1: Xe trượt vào từ bên trái và DỪNG HẲN
        float time = 0;
        Vector3 startTaxiPos = taxiContainer.position;
        while (time < taxiSlideDuration)
        {
            time += Time.deltaTime;
            float tTaxi = Mathf.Clamp01(time / taxiSlideDuration);
            tTaxi = 1f - (1f - tTaxi) * (1f - tTaxi); // Công thức Ease Out Quad cho mượt
            taxiContainer.position = Vector3.Lerp(startTaxiPos, taxiOriginalPos, tTaxi);
            yield return null;
        }
        taxiContainer.position = taxiOriginalPos; // Chốt vị trí xe

        // Nghỉ 1 nhịp nhỏ để thấy xe đã dừng hẳn
        yield return new WaitForSeconds(0.2f);

        // HÀNH ĐỘNG 2: Mở cửa (Hiệu ứng Lật - Flip 2D)
        // Bóp dẹp cửa đóng
        float flipDuration = 0.15f;
        time = 0;
        Vector3 closeOriginalScale = doorClose.transform.localScale;
        while (time < flipDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / flipDuration);
            doorClose.transform.localScale = new Vector3(closeOriginalScale.x * (1f - t), closeOriginalScale.y, closeOriginalScale.z);
            yield return null;
        }
        
        // Tráo ảnh
        doorClose.SetActive(false);
        doorOpen.SetActive(true);
        
        // Phóng to cửa mở từ 0 lên
        Vector3 openOriginalScale = doorOpen.transform.localScale;
        doorOpen.transform.localScale = new Vector3(0, openOriginalScale.y, openOriginalScale.z);
        
        time = 0;
        while (time < flipDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / flipDuration);
            // Dùng Ease Out để cửa văng ra dứt khoát
            float easeT = 1f - (1f - t) * (1f - t); 
            doorOpen.transform.localScale = new Vector3(openOriginalScale.x * easeT, openOriginalScale.y, openOriginalScale.z);
            yield return null;
        }
        doorOpen.transform.localScale = openOriginalScale;
        doorClose.transform.localScale = closeOriginalScale; // Reset lại phòng trường hợp chơi lại

        // Nghỉ 1 nhịp nhỏ sau khi mở cửa
        yield return new WaitForSeconds(0.1f);

        // HÀNH ĐỘNG 3: TopBar rơi xuống 
        if (topBar != null)
        {
            time = 0;
            while (time < topBarSlideDuration)
            {
                time += Time.deltaTime;
                float tTopBar = Mathf.Clamp01(time / topBarSlideDuration);
                tTopBar = 1f - (1f - tTopBar) * (1f - tTopBar); // Ease Out Quad
                topBar.anchoredPosition = Vector2.Lerp(topBarOriginalPos + Vector2.up * topBarSlideDistance, topBarOriginalPos, tTopBar);
                yield return null;
            }
            topBar.anchoredPosition = topBarOriginalPos; // Chốt Topbar
        }

        // HÀNH ĐỘNG 4: Pop-in Bàn tay và Text
        if (!hasTappedDuckOnce && !GameDataManager.HasShownDragTutorial) 
        {
            handAnimCoroutine = StartCoroutine(HandAnimation()); // Cho bàn tay mọc lên
        }

        time = 0;
        float popDuration = 0.3f;
        while (time < popDuration)
        {
            time += Time.deltaTime;
            float tUI = Mathf.Clamp01(time / popDuration);
            
            // Công thức Ease Out Back tạo độ nảy
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float easeBack = 1f + c3 * Mathf.Pow(tUI - 1f, 3f) + c1 * Mathf.Pow(tUI - 1f, 2f);
            if (tUI >= 1f) easeBack = 1f;

            if (!hasTappedDuckOnce && !GameDataManager.HasShownDragTutorial) 
            {
                textIntro.transform.localScale = textIntroOriginalScale * easeBack;
            }
            yield return null;
        }
        if (!hasTappedDuckOnce) textIntro.transform.localScale = textIntroOriginalScale;

        // Đánh dấu intro đã xong, cho phép tương tác
        isIntroFinished = true;
    }

    // Hiệu ứng bàn tay ấn ấn liên tục
    IEnumerator HandAnimation()
    {
        if (GameDataManager.HasShownDragTutorial) yield break;

        float time = 0;
        while (true) // Lặp vô hạn
        {
            time += Time.deltaTime;
            // Lúc mới pop-in, hand mọc lên từ 0. Sau đó chuyển sang hàm Sin
            float baseScale = Mathf.Clamp01(time / 0.3f); 
            
            // Hàm sóng Sin tạo nhịp đập to nhỏ
            float scaleModifier = baseScale + Mathf.Sin(time * 6f) * 0.15f * baseScale; 
            handPick.transform.localScale = handPickOriginalScale * scaleModifier;
            
            yield return null;
        }
    }

    // Hiệu ứng xe rung bần bật nhẹ (như nổ máy)
    IEnumerator CarEngineVibration()
    {
        Vector3[] safeWorldPositions = new Vector3[nonShakingParts.Length];

        while (true)
        {
            // 1. CHỤP ẢNH TỌA ĐỘ TRƯỚC KHI RUNG
            for (int i = 0; i < nonShakingParts.Length; i++)
            {
                if (nonShakingParts[i] != null)
                    safeWorldPositions[i] = nonShakingParts[i].position;
            }

            // 2. RUNG CÁI XE (Cha)
            // Sóng Sin chạy cực nhanh (30f) nhưng biên độ cực nhỏ (0.03f) để tạo cảm giác máy nổ
            float yOffset = Mathf.Sin(Time.time * 30f) * 0.03f; 
            carBody.localPosition = carBodyOriginalLocalPos + new Vector3(0, yOffset, 0);

            // 3. ÉP CÁC CON QUAY LẠI TỌA ĐỘ VỪA CHỤP (Đứng Im)
            for (int i = 0; i < nonShakingParts.Length; i++)
            {
                if (nonShakingParts[i] != null)
                    nonShakingParts[i].position = safeWorldPositions[i];
            }

            yield return null;
        }
    }

    public bool CanDrag()
    {
        return isIntroFinished && hasTappedDuckOnce;
    }

    void Update()
    {
        // Không cho phép bấm linh tinh khi intro chưa chạy xong
        if (!isIntroFinished) return;

        // Đảm bảo hệ thống Input đang hoạt động
        if (Pointer.current == null) return;

        // Lưu lại vị trí lúc bắt đầu chạm tay (Down)
        if (Pointer.current.press.wasPressedThisFrame)
        {
            touchStartPos = Pointer.current.position.ReadValue();
        }

        // Chỉ xử lý khi NHẢ TAY
        if (Pointer.current.press.wasReleasedThisFrame)
        {
            Vector2 touchEndPos = Pointer.current.position.ReadValue();
            float dragDistance = Vector2.Distance(touchStartPos, touchEndPos);

            if (dragDistance > 20f) return; // Nếu kéo -> Vịt sẽ lo xử lý

            Vector2 worldPos = Camera.main.ScreenToWorldPoint(touchEndPos);
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
            bool hitAnyDuck = false;
            
            foreach (var hit in hits)
            {
                if (hit.GetComponent<DuckDragController>() != null)
                {
                    hitAnyDuck = true;
                    break;
                }
            }

            // Nếu bấm trượt ra ngoài không trung
            if (!hitAnyDuck)
            {
                // Tắt tất cả bảng thông báo
                DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
                foreach (var duck in allDucks)
                {
                    if (duck.infoBubble != null) duck.infoBubble.SetActive(false);
                }

                // Tắt luôn tutorial
                HideTutorialHand();
            }
        }
    }

    // Được gọi TỪ BÊN TRONG DuckDragController khi 1 con Vịt bị bấm
    public void OnDuckTapped(DuckDragController duck, bool isBubbleOpening)
    {
        // 1. Tắt text intro nếu là lần bấm đầu tiên
        if (!hasTappedDuckOnce)
        {
            hasTappedDuckOnce = true;
            if (handAnimCoroutine != null) StopCoroutine(handAnimCoroutine);
            if (handPick != null) handPick.SetActive(false);
            if (textIntro != null) textIntro.SetActive(false);
        }

        // 2. Bật/Tắt hướng dẫn kéo thả (ic_hand_drag)
        if (isBubbleOpening)
        {
            if (handDragTutorial != null && seatTarget != null)
            {
                if (dragTutorialCoroutine != null) StopCoroutine(dragTutorialCoroutine);
                dragTutorialCoroutine = StartCoroutine(DragTutorialSequence(duck.transform));
            }
        }
        else
        {
            HideTutorialHand();
        }
    }

    private void HideTutorialHand()
    {
        if (dragTutorialCoroutine != null) StopCoroutine(dragTutorialCoroutine);
        if (handDragTutorial != null) handDragTutorial.SetActive(false);
    }

    // Hiệu ứng bàn tay mô phỏng Kéo Thả
    IEnumerator DragTutorialSequence(Transform duckTransform)
    {
        if (GameDataManager.HasShownDragTutorial) yield break;

        while (true)
        {
            // 1. Xuất hiện ở đúng vị trí tương đối bạn đã setup trên Scene
            handDragTutorial.transform.position = duckTransform.position + handDragOffset; 
            handDragTutorial.transform.localScale = handDragOriginalScale;
            handDragTutorial.SetActive(true);

            yield return new WaitForSeconds(0.3f);

            // 2. Mô phỏng hành động BẤM XUỐNG (Bóp Scale nhỏ lại)
            float actionTime = 0.15f;
            float t = 0;
            while (t < actionTime)
            {
                t += Time.deltaTime;
                handDragTutorial.transform.localScale = Vector3.Lerp(handDragOriginalScale, handDragOriginalScale * 0.8f, t / actionTime);
                yield return null;
            }
            
            yield return new WaitForSeconds(0.2f); // Giữ một nhịp

            // 3. Kéo ngón tay tới cái ghế
            Vector3 startPos = handDragTutorial.transform.position;
            Vector3 endPos = seatTarget.position;
            float dragDuration = 1.2f;
            t = 0;
            while (t < dragDuration)
            {
                t += Time.deltaTime;
                // Hàm SmoothStep giúp chuyển động trượt mượt mà (chậm ở 2 đầu, nhanh ở giữa)
                float ease = Mathf.SmoothStep(0f, 1f, t / dragDuration);
                handDragTutorial.transform.position = Vector3.Lerp(startPos, endPos, ease);
                yield return null;
            }

            // 4. Nhả ngón tay ra (Phóng Scale về bình thường)
            t = 0;
            while (t < actionTime)
            {
                t += Time.deltaTime;
                handDragTutorial.transform.localScale = Vector3.Lerp(handDragOriginalScale * 0.8f, handDragOriginalScale, t / actionTime);
                yield return null;
            }

            // 5. Nghỉ 1 nhịp rồi tắt bàn tay đi
            yield return new WaitForSeconds(0.2f);
            handDragTutorial.SetActive(false);

            // Đợi 1 giây rồi vòng lặp sẽ tự động quay lại bước 1
            yield return new WaitForSeconds(1f);
        }
    }

    public void ForceHideTutorial()
    {
        // LƯU LẠI: Đã hướng dẫn kéo thả xong, sau này không bao giờ hiện nữa
        GameDataManager.HasShownDragTutorial = true;

        // ĐÓNG tất cả bảng thông báo của tất cả con vịt khi bắt đầu kéo
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
        foreach (var duck in allDucks)
        {
            if (duck.infoBubble != null) duck.infoBubble.SetActive(false);
        }
        
        // Chắc chắn giấu bàn tay hướng dẫn
        HideTutorialHand();
    }

    // ==========================================
    // KỊCH BẢN CHIẾN THẮNG (WIN SEQUENCE)
    // ==========================================
    private bool hasPlayedLoseSequence = false;

    public void OnDuckPlaced()
    {
        if (hasPlayedWinSequence || hasPlayedLoseSequence) return;

        currentMoves--;
        if (PlaySceneUI.Instance != null)
        {
            PlaySceneUI.Instance.UpdateMovesText(currentMoves);
        }

        if (currentMoves <= 0)
        {
            PlayLoseSequence();
        }
    }

    public void PlayLoseSequence()
    {
        if (hasPlayedLoseSequence) return;
        hasPlayedLoseSequence = true;
        
        // Khóa tất cả các con vịt lại không cho kéo nữa
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
        foreach (var duck in allDucks)
        {
            duck.hasWon = true; 
        }

        StartCoroutine(LoseSequenceCoroutine());
    }

    private IEnumerator LoseSequenceCoroutine()
    {
        // Chờ 0.5s cho con vịt yên vị
        yield return new WaitForSeconds(0.5f);

        if (PlaySceneUI.Instance != null && PlaySceneUI.Instance.losePanel != null)
        {
            PlaySceneUI.Instance.losePanel.SetActive(true);
            
            // Hiệu ứng Pop-up y như WinPanel
            PlaySceneUI.Instance.losePanel.transform.localScale = Vector3.zero;
            float time = 0;
            float duration = 0.5f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float t = time / duration;
                t = Mathf.Sin(t * Mathf.PI * 0.5f);
                PlaySceneUI.Instance.losePanel.transform.localScale = Vector3.Lerp(Vector3.zero, Vector3.one, t);
                yield return null;
            }
            PlaySceneUI.Instance.losePanel.transform.localScale = Vector3.one;
        }
    }

    public void PlayWinSequence()
    {
        if (hasPlayedWinSequence) return;
        hasPlayedWinSequence = true;
        
        StartCoroutine(WinSequenceCoroutine());
    }

    private IEnumerator WinSequenceCoroutine()
    {
        // 0. Bắn pháo hoa ăn mừng NGAY LẬP TỨC
        if (winFireworks != null)
        {
            winFireworks.gameObject.SetActive(true);
            winFireworks.Play(true);
        }

        // 1. Giảm thời gian đợi xuống còn 1.5 giây để tận hưởng pháo hoa và Vịt nhún nhảy
        yield return new WaitForSeconds(1.5f);

        // 2. Đóng cửa xe lại
        if (doorOpen != null) doorOpen.SetActive(false);
        if (doorClose != null) doorClose.SetActive(true);

        // 3. Giảm thời gian đợi sập cửa xuống 0.5 giây
        yield return new WaitForSeconds(0.5f);

        // 4. Bật màn hình Win kèm HIỆU ỨNG POP-UP cực mượt
        if (winPanel != null)
        {
            winPanel.SetActive(true);

            // Tự động gắn CanvasGroup để làm hiệu ứng Mờ dần (Fade-in)
            CanvasGroup cg = winPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = winPanel.AddComponent<CanvasGroup>();

            // 1. Thiết lập trạng thái bắt đầu
            cg.alpha = 0f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
            winPanel.transform.localScale = Vector3.one; // Trả lại Scale 1 cho nền đen

            // 2. QUAN TRỌNG: Phải giấu toàn bộ đồ vật (Chữ, Vịt) đi NGAY LẬP TỨC trước khi nền đen hiện ra
            int childCount = winPanel.transform.childCount;
            Vector3[] originalScales = new Vector3[childCount];

            for (int i = 0; i < childCount; i++)
            {
                Transform child = winPanel.transform.GetChild(i);
                originalScales[i] = child.localScale;
                
                // Thu nhỏ hết về 0 (trừ pháo hoa)
                if (child.GetComponent<ParticleSystem>() == null)
                {
                    child.localScale = Vector3.zero;
                }
            }

            // 3. Cho nền đen từ từ mờ lên che màn hình (Mất 0.3s)
            float fadeTime = 0.3f;
            float t = 0;
            while (t < fadeTime)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(0f, 1f, t / fadeTime);
                yield return null;
            }
            cg.alpha = 1f;

            // 4. Bật nảy từng món một, cách nhau 0.1 giây (Trông sẽ cực kỳ "Pro")
            for (int i = 0; i < childCount; i++)
            {
                Transform child = winPanel.transform.GetChild(i);
                
                // Bỏ qua Pháo hoa
                if (child.GetComponent<ParticleSystem>() != null) continue;

                StartCoroutine(PopUpAnimation(child, originalScales[i], 0.4f));
                yield return new WaitForSeconds(0.1f); // Delay nhịp giữa các món
            }
        }
    }

    // Hàm phụ trợ làm hiệu ứng Nảy (Bounce) cho từng món đồ
    IEnumerator PopUpAnimation(Transform target, Vector3 targetScale, float duration)
    {
        float time = 0;
        while (time < duration)
        {
            time += Time.deltaTime;
            float progress = time / duration;

            // Hiệu ứng nảy lố đà rồi co lại (Ease Out Back)
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float easeBack = 1f + c3 * Mathf.Pow(progress - 1f, 3f) + c1 * Mathf.Pow(progress - 1f, 2f);

            if (target != null)
            {
                target.localScale = targetScale * easeBack;
            }
            yield return null;
        }
        if (target != null) target.localScale = targetScale;
    }
}
