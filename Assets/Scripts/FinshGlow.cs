using UnityEngine;

public class FinshGlow : MonoBehaviour
{
    public float pulseSpeed = 2f;
    public float minGlow = 1f;
    public float maxGlow = 5f;

    public Color glowColor = Color.green;

    private Material mat;

    private void Start()
    {
        mat = GetComponent<Renderer>().material;
    }

    private void Update()
    {
        float pulse = (Mathf.Sin(Time.time * pulseSpeed) + 1f) / 2f;

        float glow = Mathf.Lerp(minGlow, maxGlow, pulse);

        mat.SetColor("_EmissionColor", glowColor * glow);
    }
}
