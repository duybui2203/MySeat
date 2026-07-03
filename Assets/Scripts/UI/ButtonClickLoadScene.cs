using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonClickLoadScene : MonoBehaviour
{
     public string targetSceneName = "PlayScene"; // Đưa ra Inspector để chỉnh
    public void LoadTargetScene()
    {
        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.LoadScene(targetSceneName);
        else
            SceneManager.LoadScene(targetSceneName);
    }
}
