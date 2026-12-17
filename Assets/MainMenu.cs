using System.Collections;
using UnityEngine; 
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    //Fade overlay for when player starts game
    public CanvasGroup fadeOverlay;
    //Variable to hold background image
    public RectTransform background;
    //Duration of fade effect
    public float fadeDuration = 2f;
    //If loading
    public bool loading;

    public void PlayGame()
    {
        //Don't want to run more than twice, stops if already loading
        if(loading == true) {
            return;
        }
        //Sample scene is the name of the scene for game
        //Potentially have to change based on what others ended up naming it
        StartCoroutine(FadeAndLoad("Santa-Sleighs"));
    }

    public IEnumerator FadeAndLoad(string sceneName)
    {
        //Loading into game true
        loading = true;
        //Time elapsed measured
        float elapsed = 0f;

        //While elapsed has not surpassed duration
        while( elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            //Fade between 1 and 0 using elapsed/faseDuration
            fadeOverlay.alpha = Mathf.Lerp(0f, 1f, elapsed/fadeDuration);
            yield return null;
        }
        //Load Scene
        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        Debug.Log("Quit pressed");
        #if UNITY_EDITOR    
            UnityEditor.EditorApplication.isPlaying = false;
        #else 
            Application.Quit();
        #endif
    }

}
