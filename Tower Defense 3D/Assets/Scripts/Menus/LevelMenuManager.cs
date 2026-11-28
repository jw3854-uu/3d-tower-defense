using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelMenuManager : MonoBehaviour
{
    [SerializeField] Button level1Button;

    void Start()
    {
        level1Button.onClick.AddListener(() =>
        {
            if (MainMenuController.IsTestMode ||
                (MicCaptureManager.Instance != null && MicCaptureManager.Instance.HasPair))
                SceneManager.LoadScene("Level1 New");
            else
                SceneManager.LoadScene("Menu Main");
        });
    }
}
