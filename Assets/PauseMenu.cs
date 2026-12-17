
using UnityEngine;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    public GameObject optionsPanel;
    public GameObject instructionPanel;
    public Slider volumeSlider;

    public bool paused = false;
    public CursorLockMode previousLockState;
    public bool previousCursorVisible;

    public void Start()
    {
        //Start at normal speed
        Time.timeScale = 1f;
        //Same as options menu, load saved volume from previous adjustment
        //else just load as full volume
        //"VolumeKey" is shared across MainMenu scene and sample scene
        float saved = PlayerPrefs.GetFloat("VolumeKey", 1f);
        volumeSlider.SetValueWithoutNotify(saved);
        AudioListener.volume = saved;
        //When opened options panel and instruction panel is not showing; has to be enabled
        optionsPanel.SetActive(false);

    }

    public void TogglePause()
    {
        //If paused, pressing the options button will allow to resume
        if (paused == true) Resume();
        //Else pressing it will cause the game to pause
        else Pause();
    }

    public void Pause()
    {
        paused = true;
        //If using Delta time it will stop the player from moving
        Time.timeScale = 0f;
        //Cursor is unlocked and visible during pause
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        optionsPanel.SetActive(true);
    }

    public void Resume()
    {
        //No longer paused
        paused = false;
        Time.timeScale = 1f;
        optionsPanel.SetActive(false);
    }

    public void OpenControls()
    {
        instructionPanel.SetActive(true);
    }
    public void CloseControls()
    {
        instructionPanel.SetActive(false);
    }

    public void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("VolumeKey",value);
    }

    public void QuitToMenu()
    {
        Time.timeScale = 1f;
        //If for testing and gameplay
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}