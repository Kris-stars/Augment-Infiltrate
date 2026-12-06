using UnityEngine;
using UnityEngine.EventSystems;

// plays sounds for ui buttons
public class ButtonSOunds : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    // audio source and button sounds
    public AudioSource audioSource;

    public AudioClip hoverSound;
    public AudioClip clickSound;

    // play sound when the mouse enters the button
    public void OnPointerEnter(PointerEventData eventData)
    {
        audioSource.PlayOneShot(hoverSound);
    }

    // play sound when the button is clicked
    public void OnPointerClick(PointerEventData eventData)
    {
        audioSource.PlayOneShot(clickSound);
    }
}
