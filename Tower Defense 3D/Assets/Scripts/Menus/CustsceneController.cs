using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class CustsceneController : MonoBehaviour
{
    [SerializeField] VideoPlayer videoPlayer;

    void Start()
    {
        string path = Path.Combine(Application.streamingAssetsPath, "Intro.mp4");
        if (!File.Exists(path))
        {
            LoadLevel();
            return;
        }

        videoPlayer.url = path;
        videoPlayer.isLooping = false;
        videoPlayer.loopPointReached += OnVideoFinished;
        videoPlayer.errorReceived += OnVideoError;
        videoPlayer.Play();
    }

    void OnDestroy()
    {
        videoPlayer.loopPointReached -= OnVideoFinished;
        videoPlayer.errorReceived -= OnVideoError;
    }

    void OnVideoFinished(VideoPlayer source) => LoadLevel();
    void OnVideoError(VideoPlayer source, string message) => LoadLevel();

    void LoadLevel() => SceneManager.LoadScene("Level1 New");
}
