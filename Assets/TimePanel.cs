using UnityEditor;
using System.Collections;
using UnityEngine;


public class TimePanel : MonoBehaviour
{
    public float displayDuration = 3.0f;

    private static bool hasShown = false;

    void Start()
    {
        //if already displayd 
        if (hasShown){
            //Don't show
            gameObject.SetActive(false);
        }
        //Else show if player is found 
        //Uncomment when running with elf manager
        //if(ElfManager.playerFound == true)
        //{
            hasShown = true;
            StartCoroutine(HideAfterDelay());
        //}
    }
    public IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        gameObject.SetActive(false);
    }
}
