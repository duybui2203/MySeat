using UnityEngine;

public class TutorialController_V2 : MonoBehaviour
{
    [Header("Kết nối với View")]
    public TutorialView_V2 tutorialView; 

    private bool hasClicked = false;

    void OnMouseDown()
    {
        if (hasClicked) return;
        hasClicked = true;

        if (tutorialView != null)
        {
            tutorialView.SwitchToDragAnimation();
        }
    }

    void OnMouseDrag()
    {
        if (tutorialView != null)
        {
            tutorialView.EndTutorialAndDestroy();
            Destroy(this); 
        }
    }
}