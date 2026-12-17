using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] ScreenFader fader;
    [SerializeField] float fadeDuration = 1f;
    [SerializeField] string gameSceneName = "GameScene";

    bool busy; // stops double presses

    public void StartGame()
    {
        if (busy) return;
        busy = true;
        StartCoroutine(LoadGame());
    }

    public void QuitGame()
    {
        if (busy) return;
        busy = true;
        StartCoroutine(Quit());
    }

    IEnumerator LoadGame()
    {
        // Load in the background while fading, but don't switch until black
        AsyncOperation load = SceneManager.LoadSceneAsync(gameSceneName);
        load.allowSceneActivation = false;

        yield return fader.FadeTo(1f, fadeDuration);
        load.allowSceneActivation = true;
    }

    IEnumerator Quit()
    {
        yield return fader.FadeTo(1f, fadeDuration);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
