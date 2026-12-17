using TMPro;
using UnityEngine;

public class ItemCounter: MonoBehaviour
{
    public TMP_Text countText;
    public int totalPresents = 5;

    //So other scripts can call and add presents
    public static ItemCounter PresentInstance {get; private set;}

    public int count;

    private void Add()
    {
        count++;
    }
    private void Update()
    {
        //Display as x/5 presents
        PresentInstance = this;
        countText.text = count + " / " + totalPresents;
    }


    
}
