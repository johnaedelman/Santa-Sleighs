using UnityEngine;
using UnityEngine.UI;

public class OptionsMenu : MonoBehaviour
{
    public GameObject optionsPanel;
    public GameObject instructionPanel;
    public Slider volumeSlider;


    public void Start()
    {
        
        //Defaults to full volume when menu is loaded if no other value is saved
        float saved = PlayerPrefs.GetFloat("VolumeKey", 1f);
        volumeSlider.SetValueWithoutNotify(saved);
        AudioListener.volume = saved;
        //On start options and instruction panel don't show
        optionsPanel.SetActive(false);
        instructionPanel.SetActive(false);
    }

    public void OpenOptions()
    {
        optionsPanel.SetActive(true);
    }

    public void CloseOptions(){
        optionsPanel.SetActive(false);
    }
    public void OpenControls(){
        instructionPanel.SetActive(true);

    }
    public void CloseControls(){
        instructionPanel.SetActive(false);

    }
    public void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("VolumeKey", value);
    }
}
