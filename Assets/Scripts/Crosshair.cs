using UnityEngine;
using TMPro;

public class Crosshair : MonoBehaviour
{
    [Header("References")]
    public Grappling grappling;
    public PlayerDiscThrower discThrower;
    public TextMeshProUGUI crosshairText;

    [Header("Colours")]
    public Color normalColour = Color.white;
    public Color grappleColour = Color.cyan;
    public Color discColour = Color.yellow;

    private void Update()
    {
        // Disc recall available
        if (discThrower.CanRecallDisc())
        {
            crosshairText.color = discColour;
        }

        // Grapple available
        else if (grappling.CanGrapple())
        {
            crosshairText.color = grappleColour;
        }

        // No target available
        else
        {
            crosshairText.color = normalColour;
        }
    }
}
