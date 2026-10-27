using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public void PlayGameButtonClicked()
    {
        const int LEVEL1_INDEX = 1;
        SceneManager.LoadScene(LEVEL1_INDEX);
    }

    public void ExitGameButtonClicked()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}
