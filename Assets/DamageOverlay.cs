using UnityEngine;
using System.Collections;

//MUST BE TESTED WITH PLAYER SCRIPT WHEN PLAYER TAKES DAMAGE
public class DamageOverlay : MonoBehaviour
{
    //hold the overlay image object
    public CanvasGroup overlay;
    public float maxStrength = 0.5f;
    public float fadeDuration = 1.0f;

    public IEnumerator ShowDamage()
    {
        //Start red screen overlay with full strengtg
        //opacity
        overlay.alpha = maxStrength;
        float timer = 0f; 
        while(timer < fadeDuration)
        {
            timer += Time.deltaTime;
            overlay.alpha = Mathf.Lerp(maxStrength, 0f, timer/fadeDuration);
            yield return null;
        }
        overlay.alpha = 0f;
    }
}
