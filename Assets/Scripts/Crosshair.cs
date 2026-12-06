using UnityEngine;
using TMPro;

// changes the crosshair colour based on available actions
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

    // check which action is available every frame
    private void Update()
    {
        // disc recall available
        if (discThrower.CanRecallDisc())
        {
            crosshairText.color = discColour;
        }

        // grapple available
        else if (grappling.CanGrapple())
        {
            crosshairText.color = grappleColour;
        }

        // no target available
        else
        {
            crosshairText.color = normalColour;
        }
    }
}
