using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.SceneManagement;

public class LevelManager_V2 : MonoBehaviour
{
    public static LevelManager_V2 Instance { get; private set; }

    [Header("Moves Settings")]
    public int maxMoves = 10;
    private int currentMoves;

    private bool isGameOver = false;

    // Sự kiện phát ra khi thắng, để các Map (như Taxi) tự bắt lấy và đóng cửa xe
    public System.Action OnLevelWon;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Khởi tạo Lượt chơi
        currentMoves = maxMoves;
        UpdateMovesUI();

        // Ẩn Panel ban đầu
        if (PlaySceneUI_V2.Instance != null)
        {
            if (PlaySceneUI_V2.Instance.winPanel != null) PlaySceneUI_V2.Instance.winPanel.SetActive(false);
            if (PlaySceneUI_V2.Instance.losePanel != null) PlaySceneUI_V2.Instance.losePanel.SetActive(false);
            if (PlaySceneUI_V2.Instance.winFireworks != null) PlaySceneUI_V2.Instance.winFireworks.Stop();
        }

        Debug.Log($"<color=yellow>[LEVEL MANAGER]</color> Sẵn sàng. Tổng số vịt đăng ký: {DuckInput_V2.AllDucks.Count}. Số lượt chơi: {currentMoves}");

        // Chạy hiệu ứng rớt TopBar và nảy chữ Level
        StartCoroutine(UIIntroRoutine());
    }

    private IEnumerator UIIntroRoutine()
    {
        if (PlaySceneUI_V2.Instance == null) yield break;

        RectTransform topBar = PlaySceneUI_V2.Instance.topBar;
        GameObject textIntro = PlaySceneUI_V2.Instance.textIntro;

        // 1. Rớt TopBar
        if (topBar != null)
        {
            Vector2 originalPos = topBar.anchoredPosition;
            float slideDistance = 400f;
            float duration = 0.5f;
            float time = 0;

            topBar.anchoredPosition = originalPos + Vector2.up * slideDistance;

            while (time < duration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / duration);
                float ease = 1f - (1f - t) * (1f - t); 
                topBar.anchoredPosition = Vector2.Lerp(originalPos + Vector2.up * slideDistance, originalPos, ease);
                yield return null;
            }
            topBar.anchoredPosition = originalPos;
        }

        // 2. Phóng to chữ Level
        if (textIntro != null)
        {
            textIntro.SetActive(true);
            Vector3 originalScale = textIntro.transform.localScale;
            textIntro.transform.localScale = Vector3.zero;

            float time = 0;
            float duration = 0.3f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / duration);
                
                float c1 = 1.70158f;
                float c3 = c1 + 1f;
                float easeBack = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                if (t >= 1f) easeBack = 1f;

                textIntro.transform.localScale = originalScale * easeBack;
                yield return null;
            }
            textIntro.transform.localScale = originalScale;
            
            // Tự động tắt chữ Level sau 1.5 giây
            yield return new WaitForSeconds(1.5f);
            textIntro.SetActive(false);
        }
    }

    // DuckInput gọi hàm này mỗi khi được thả vào một cái ghế (còn rớt ra vỉa hè thì không gọi)
    public void OnDuckPlaced()
    {
        if (isGameOver) return;

        // 1. Trừ lượt
        currentMoves--;
        if (currentMoves < 0) currentMoves = 0;
        UpdateMovesUI();

        // 2. Đi đếm xem thắng chưa
        CheckWinCondition();
    }

    private void UpdateMovesUI()
    {
        if (PlaySceneUI_V2.Instance != null && PlaySceneUI_V2.Instance.movesText != null)
        {
            PlaySceneUI_V2.Instance.movesText.text = currentMoves.ToString();
        }
    }

    private void CheckWinCondition()
    {
        if (DuckInput_V2.AllDucks == null || DuckInput_V2.AllDucks.Count == 0) return;

        bool allDucksHappy = true;
        foreach (var duck in DuckInput_V2.AllDucks)
        {
            if (duck.duckModel == null || duck.duckModel.currentSeat == null || !duck.duckModel.isHappy)
            {
                allDucksHappy = false;
                break;
            }
        }

        if (allDucksHappy)
        {
            // CHIẾN THẮNG! (Bất kể còn lượt hay không, cứ tất cả vui là thắng)
            TriggerWin();
        }
        else if (currentMoves <= 0)
        {
            // THẤT BẠI! (Chưa vui hết mà đã hết lượt)
            TriggerLose();
        }
    }

    private void TriggerWin()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log("<color=green>================ CHIẾN THẮNG !!! ================</color>");
        
        // Khóa vịt
        LockAllDucks();
        
        // Báo cho toàn hệ thống biết là đã thắng (để Map Taxi đóng cửa xe)
        OnLevelWon?.Invoke();

        // Bật UI thắng
        StartCoroutine(WinSequenceRoutine());
    }

    private void TriggerLose()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log("<color=red>============== THẤT BẠI !!! HẾT LƯỢT ==============</color>");

        // Khóa vịt
        LockAllDucks();

        // Bật UI thua
        StartCoroutine(LoseSequenceRoutine());
    }

    private void LockAllDucks()
    {
        foreach (var duck in DuckInput_V2.AllDucks)
        {
            duck.hasWon = true; // Dùng biến hasWon để khóa thao tác Drag
        }
    }

    private IEnumerator WinSequenceRoutine()
    {
        // 1. Bắn pháo hoa cái đùng!
        if (PlaySceneUI_V2.Instance != null && PlaySceneUI_V2.Instance.winFireworks != null)
        {
            PlaySceneUI_V2.Instance.winFireworks.gameObject.SetActive(true);
            PlaySceneUI_V2.Instance.winFireworks.Play();
        }

        // 2. Chờ 1.5 giây cho pháo hoa rơi rớt
        yield return new WaitForSeconds(1.5f);

        // 3. Phóng to Win Panel
        if (PlaySceneUI_V2.Instance != null && PlaySceneUI_V2.Instance.winPanel != null)
        {
            yield return StartCoroutine(PopUpAnimation(PlaySceneUI_V2.Instance.winPanel.transform));
        }
    }

    private IEnumerator LoseSequenceRoutine()
    {
        // Phóng to Lose Panel
        if (PlaySceneUI_V2.Instance != null && PlaySceneUI_V2.Instance.losePanel != null)
        {
            yield return StartCoroutine(PopUpAnimation(PlaySceneUI_V2.Instance.losePanel.transform));
        }
    }

    // Animation bơm phồng UI giống V1 (dùng smoothstep/overshoot nhẹ)
    private IEnumerator PopUpAnimation(Transform targetPanel)
    {
        targetPanel.gameObject.SetActive(true);
        targetPanel.localScale = Vector3.zero;

        float time = 0;
        float duration = 0.5f;
        while (time < duration)
        {
            time += Time.deltaTime;
            float t = time / duration;
            
            // Hàm Overshoot nhẹ cho giống lò xo
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float easeBack = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            if (t >= 1f) easeBack = 1f;

            targetPanel.localScale = Vector3.one * easeBack;
            yield return null;
        }
        targetPanel.localScale = Vector3.one;
    }
}
