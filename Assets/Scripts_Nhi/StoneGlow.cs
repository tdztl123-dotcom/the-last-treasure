
using UnityEngine;

public class StoneGlow : MonoBehaviour
{
    public Light stoneLight;

    public float minLight = 1f;
    public float maxLight = 5f;
    public float glowSpeed = 2f;

    void Update()
    {
        if (stoneLight == null)
            return;

        float glow = Mathf.PingPong(
            Time.time * glowSpeed,
            1f
        );

        stoneLight.intensity = Mathf.Lerp(
            minLight,
            maxLight,
            glow
        );
    }
}
