using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public abstract class BaseLevelManager : MonoBehaviour
{
    [Header("--- HARD LEVEL SETTINGS ---")]
    public bool isHardLevel = false;
    public float hardLevelDisplayTime = 1.0f;

    [Header("--- LEVEL SETTINGS (MOVES) ---")]
    public int maxMoves = 10;
    protected int currentMoves;

    [Header("--- UI SETTINGS ---")]
    public bool useTextIntro = true; // Mặc định bật, level nào không dùng thì bỏ tick
    [HideInInspector] public RectTransform topBar;
    [HideInInspector] public GameObject textIntro;
    [HideInInspector] public GameObject handPick;
    public float topBarSlideDistance = 400f; 
    public float topBarSlideDuration = 0.5f;

    [Header("--- TUTORIAL DRAG ---")]
    public GameObject handDragTutorial; 
    public Transform seatTarget;        

    [Header("--- WIN SCREEN ---")]
    [HideInInspector] public GameObject winPanel;         
    [HideInInspector] public ParticleSystem winFireworks; 

    protected DuckDragController[] allDucks;
    protected System.Collections.Generic.Dictionary<DuckDragController, Vector3> originalDuckScales;

    protected Vector2 topBarOriginalPos;
    protected Vector3 textIntroOriginalScale;
    protected Vector3 handPickOriginalScale;
    protected Coroutine handAnimCoroutine;
    [HideInInspector] public bool hasTappedDuckOnce = false;
    [HideInInspector] public bool isIntroFinished = false;
    protected Vector2 touchStartPos;
    
    protected bool hasPlayedWinSequence = false; 
    protected bool hasPlayedLoseSequence = false;
    
    protected Coroutine dragTutorialCoroutine;
    protected Vector3 handDragOriginalScale;
    protected Vector3 handDragOffset;

    protected virtual void Awake()
    {
        // Đảm bảo 60fps nếu play thẳng từ Scene màn chơi (bỏ qua Splash)
        Application.targetFrameRate = 60;

        if (PlaySceneUI.Instance != null)
        {
            topBar = PlaySceneUI.Instance.topBar;
            textIntro = PlaySceneUI.Instance.textIntro;
            handPick = PlaySceneUI.Instance.handPick;
            winPanel = PlaySceneUI.Instance.winPanel;
            winFireworks = PlaySceneUI.Instance.winFireworks;
        }
    }

    protected virtual void Start()
    {
        // Thử lấy lại dữ liệu từ PlaySceneUI trong Start() đề phòng trường hợp Awake() chạy sai thứ tự
        if (PlaySceneUI.Instance != null)
        {
            if (topBar == null) topBar = PlaySceneUI.Instance.topBar;
            if (textIntro == null) textIntro = PlaySceneUI.Instance.textIntro;
            if (handPick == null) handPick = PlaySceneUI.Instance.handPick;
            if (winPanel == null) winPanel = PlaySceneUI.Instance.winPanel;
            if (winFireworks == null) winFireworks = PlaySceneUI.Instance.winFireworks;
        }

        if (topBar != null) topBarOriginalPos = topBar.anchoredPosition;
        if (textIntro != null) textIntroOriginalScale = textIntro.transform.localScale;
        if (handPick != null) handPickOriginalScale = handPick.transform.localScale;

        currentMoves = maxMoves;
        if (PlaySceneUI.Instance != null)
        {
            PlaySceneUI.Instance.UpdateMovesText(currentMoves);
            if (PlaySceneUI.Instance.losePanel != null)
                PlaySceneUI.Instance.losePanel.SetActive(false);
        }

        if (topBar != null) topBar.anchoredPosition = topBarOriginalPos + Vector2.up * topBarSlideDistance;
        
        if (textIntro != null) textIntro.transform.localScale = Vector3.zero;
        if (handPick != null) handPick.transform.localScale = Vector3.zero;
        if (useTextIntro && textIntro != null) textIntro.SetActive(true);
        if (useTextIntro && handPick != null) handPick.SetActive(true);

        if (handDragTutorial != null)
        {
            handDragOriginalScale = handDragTutorial.transform.localScale;
            DuckDragController firstDuck = FindObjectOfType<DuckDragController>();
            if (firstDuck != null)
            {
                handDragOffset = handDragTutorial.transform.position - firstDuck.transform.position;
            }
            handDragTutorial.SetActive(false);
        }

        // 0. TÌM VÀ GIẤU TẤT CẢ CÁC CON VỊT NGAY LẬP TỨC (Scale = 0)
        allDucks = FindObjectsOfType<DuckDragController>();
        System.Array.Sort(allDucks, (a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        originalDuckScales = new System.Collections.Generic.Dictionary<DuckDragController, Vector3>();
        foreach (var duck in allDucks)
        {
            if (duck != null)
            {
                originalDuckScales[duck] = duck.transform.localScale;
                duck.transform.localScale = Vector3.zero;
            }
        }

        StartCoroutine(LevelIntroRoutine());
    }

    protected virtual IEnumerator LevelIntroRoutine()
    {
        yield return StartCoroutine(PlayHardPanelAndDuckPopUp());
        yield return StartCoroutine(ShowSharedUIIntro());
    }

    protected IEnumerator PlayHardPanelAndDuckPopUp()
    {
        if (isHardLevel && PlaySceneUI.Instance != null && PlaySceneUI.Instance.hardPanel != null)
        {
            CanvasGroup hardIntro = PlaySceneUI.Instance.hardPanel;
            hardIntro.gameObject.SetActive(true);
            hardIntro.alpha = 0f;
            hardIntro.transform.localScale = Vector3.one * 0.5f;

            float introTime = 0.4f;
            for (float t = 0; t < introTime; t += Time.deltaTime)
            {
                float normalized = t / introTime;
                hardIntro.alpha = normalized; 
                float c1 = 1.70158f;
                float c3 = c1 + 1f;
                float ease = 1f + c3 * Mathf.Pow(normalized - 1f, 3f) + c1 * Mathf.Pow(normalized - 1f, 2f);
                hardIntro.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, ease);
                yield return null;
            }
            hardIntro.alpha = 1f;
            hardIntro.transform.localScale = Vector3.one;

            yield return new WaitForSeconds(hardLevelDisplayTime);

            float fadeTime = 0.4f;
            for (float t = 0; t < fadeTime; t += Time.deltaTime)
            {
                float normalized = t / fadeTime;
                hardIntro.alpha = 1f - normalized;
                hardIntro.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.3f, normalized); 
                yield return null;
            }
            
            hardIntro.gameObject.SetActive(false);
            hardIntro.alpha = 1f; 
            hardIntro.transform.localScale = Vector3.one; 
        }

        yield return new WaitForSeconds(0.3f);

        if (allDucks != null)
        {
            foreach (var duck in allDucks)
            {
                if (duck != null)
                {
                    Vector3 targetScale = originalDuckScales != null && originalDuckScales.ContainsKey(duck) ? originalDuckScales[duck] : Vector3.one;
                    StartCoroutine(PopScaleRoutine(duck.transform, targetScale, 0.4f));

                    if (duck.skeletonAnimation != null && duck.skeletonAnimation.state != null)
                    {
                        var track = duck.skeletonAnimation.state.GetCurrent(0);
                        if (track != null)
                        {
                            track.TrackTime = Random.Range(0f, 1f); 
                        }
                    }
                    yield return new WaitForSeconds(0.15f); 
                }
            }
        }
        yield return new WaitForSeconds(0.2f);
    }

    protected IEnumerator PopScaleRoutine(Transform target, Vector3 targetScale, float duration)
    {
        float time = 0;
        while (time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);
            
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float ease = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            if (t >= 1f) ease = 1f;

            if (target != null)
            {
                target.localScale = Vector3.LerpUnclamped(Vector3.zero, targetScale, ease);
            }
            yield return null;
        }
        if (target != null) target.localScale = targetScale;
    }

    protected IEnumerator ShowSharedUIIntro()
    {
        if (topBar != null)
        {
            float time = 0;
            while (time < topBarSlideDuration)
            {
                time += Time.deltaTime;
                float tTopBar = Mathf.Clamp01(time / topBarSlideDuration);
                tTopBar = 1f - (1f - tTopBar) * (1f - tTopBar); 
                topBar.anchoredPosition = Vector2.Lerp(topBarOriginalPos + Vector2.up * topBarSlideDistance, topBarOriginalPos, tTopBar);
                yield return null;
            }
            topBar.anchoredPosition = topBarOriginalPos; 
        }

        if (!hasTappedDuckOnce && !GameDataManager.HasShownDragTutorial) 
        {
            handAnimCoroutine = StartCoroutine(HandAnimation()); 
        }

        float timeUI = 0;
        float popDuration = 0.3f;
        while (timeUI < popDuration)
        {
            timeUI += Time.deltaTime;
            float tUI = Mathf.Clamp01(timeUI / popDuration);
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float easeBack = 1f + c3 * Mathf.Pow(tUI - 1f, 3f) + c1 * Mathf.Pow(tUI - 1f, 2f);
            if (tUI >= 1f) easeBack = 1f;

            if (useTextIntro && !hasTappedDuckOnce && !GameDataManager.HasShownDragTutorial) 
            {
                textIntro.transform.localScale = textIntroOriginalScale * easeBack;
            }
            yield return null;
        }
        if (useTextIntro && !hasTappedDuckOnce) textIntro.transform.localScale = textIntroOriginalScale;

        isIntroFinished = true;
    }

    protected IEnumerator HandAnimation()
    {
        if (GameDataManager.HasShownDragTutorial) yield break;
        float time = 0;
        while (true)
        {
            time += Time.deltaTime;
            float baseScale = Mathf.Clamp01(time / 0.3f); 
            float scaleModifier = baseScale + Mathf.Sin(time * 6f) * 0.15f * baseScale; 
            handPick.transform.localScale = handPickOriginalScale * scaleModifier;
            yield return null;
        }
    }

    public bool CanDrag()
    {
        return isIntroFinished && hasTappedDuckOnce;
    }

    protected virtual void Update()
    {
        if (!isIntroFinished) return;
        if (Pointer.current == null) return;

        if (Pointer.current.press.wasPressedThisFrame)
        {
            touchStartPos = Pointer.current.position.ReadValue();
        }

        if (Pointer.current.press.wasReleasedThisFrame)
        {
            Vector2 touchEndPos = Pointer.current.position.ReadValue();
            float dragDistance = Vector2.Distance(touchStartPos, touchEndPos);

            if (dragDistance > 20f) return;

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

            if (!hitAnyDuck)
            {
                DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
                foreach (var duck in allDucks)
                {
                    if (duck.infoBubble != null) duck.infoBubble.SetActive(false);
                }
                HideTutorialHand();
            }
        }
    }

    public void OnDuckTapped(DuckDragController duck, bool isBubbleOpening)
    {
        if (!hasTappedDuckOnce)
        {
            hasTappedDuckOnce = true;
            if (handAnimCoroutine != null) StopCoroutine(handAnimCoroutine);
            if (handPick != null) handPick.SetActive(false);
            if (textIntro != null) textIntro.SetActive(false);
        }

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

    protected void HideTutorialHand()
    {
        if (dragTutorialCoroutine != null) StopCoroutine(dragTutorialCoroutine);
        if (handDragTutorial != null) handDragTutorial.SetActive(false);
    }

    protected IEnumerator DragTutorialSequence(Transform duckTransform)
    {
        if (GameDataManager.HasShownDragTutorial) yield break;
        while (true)
        {
            handDragTutorial.transform.position = duckTransform.position + handDragOffset; 
            handDragTutorial.transform.localScale = handDragOriginalScale;
            handDragTutorial.SetActive(true);
            yield return new WaitForSeconds(0.3f);

            float actionTime = 0.15f;
            float t = 0;
            while (t < actionTime)
            {
                t += Time.deltaTime;
                handDragTutorial.transform.localScale = Vector3.Lerp(handDragOriginalScale, handDragOriginalScale * 0.8f, t / actionTime);
                yield return null;
            }
            yield return new WaitForSeconds(0.2f); 

            Vector3 startPos = handDragTutorial.transform.position;
            Vector3 endPos = seatTarget.position;
            float dragDuration = 1.2f;
            t = 0;
            while (t < dragDuration)
            {
                t += Time.deltaTime;
                float ease = Mathf.SmoothStep(0f, 1f, t / dragDuration);
                handDragTutorial.transform.position = Vector3.Lerp(startPos, endPos, ease);
                yield return null;
            }

            t = 0;
            while (t < actionTime)
            {
                t += Time.deltaTime;
                handDragTutorial.transform.localScale = Vector3.Lerp(handDragOriginalScale * 0.8f, handDragOriginalScale, t / actionTime);
                yield return null;
            }

            yield return new WaitForSeconds(0.2f);
            handDragTutorial.SetActive(false);
            yield return new WaitForSeconds(1f);
        }
    }

    public void ForceHideTutorial()
    {
        GameDataManager.HasShownDragTutorial = true;
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
        foreach (var duck in allDucks)
        {
            if (duck.infoBubble != null) duck.infoBubble.SetActive(false);
        }
        HideTutorialHand();
    }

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
        
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
        foreach (var duck in allDucks)
        {
            duck.hasWon = true; 
        }
        StartCoroutine(LoseSequenceCoroutine());
    }

    protected IEnumerator LoseSequenceCoroutine()
    {
        yield return new WaitForSeconds(0.5f);
        if (PlaySceneUI.Instance != null && PlaySceneUI.Instance.losePanel != null)
        {
            PlaySceneUI.Instance.losePanel.SetActive(true);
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

    public virtual void PlayWinSequence()
    {
        if (hasPlayedWinSequence) return;
        hasPlayedWinSequence = true;
        StartCoroutine(WinSequenceCoroutine());
    }

    protected virtual IEnumerator WinSequenceCoroutine()
    {
        if (winFireworks != null)
        {
            winFireworks.gameObject.SetActive(true);
            winFireworks.Play(true);
        }
        yield return new WaitForSeconds(1.5f);

        yield return StartCoroutine(PlaySpecificWinSequence());
        
        yield return new WaitForSeconds(0.5f);
        if (winPanel != null)
        {
            winPanel.SetActive(true);
            CanvasGroup cg = winPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = winPanel.AddComponent<CanvasGroup>();

            cg.alpha = 0f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
            winPanel.transform.localScale = Vector3.one; 

            int childCount = winPanel.transform.childCount;
            Vector3[] originalScales = new Vector3[childCount];

            for (int i = 0; i < childCount; i++)
            {
                Transform child = winPanel.transform.GetChild(i);
                originalScales[i] = child.localScale;
                if (child.GetComponent<ParticleSystem>() == null)
                {
                    child.localScale = Vector3.zero;
                }
            }

            float fadeTime = 0.3f;
            float t = 0;
            while (t < fadeTime)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(0f, 1f, t / fadeTime);
                yield return null;
            }
            cg.alpha = 1f;

            for (int i = 0; i < childCount; i++)
            {
                Transform child = winPanel.transform.GetChild(i);
                if (child.GetComponent<ParticleSystem>() != null) continue;
                StartCoroutine(PopUpAnimation(child, originalScales[i], 0.4f));
                yield return new WaitForSeconds(0.1f); 
            }
        }
    }
    
    protected virtual IEnumerator PlaySpecificWinSequence()
    {
        yield break;
    }

    protected IEnumerator PopUpAnimation(Transform target, Vector3 targetScale, float duration)
    {
        float time = 0;
        while (time < duration)
        {
            time += Time.deltaTime;
            float progress = time / duration;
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
