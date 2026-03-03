using UnityEngine;

public class CameraShake : MonoBehaviour
{
    private float trauma = 0f;
    private float shakeAmount = 0f;
    public float traumaExponent = 2f; // Higher = more violent shake
    public float shakeSpeed = 15f;
    public float maxTranslation = 0.5f;
    public float maxRoll = 5f;

    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    void LateUpdate()
    {
        if (trauma > 0)
        {
            trauma = Mathf.Clamp01(trauma - Time.deltaTime);
            shakeAmount = Mathf.Pow(trauma, traumaExponent);

            // Use Perlin Noise for smooth, non-jittery "organic" shaking
            float roll = maxRoll * shakeAmount * (Mathf.PerlinNoise(0, Time.time * shakeSpeed) - 0.5f);
            float offsetX = maxTranslation * shakeAmount * (Mathf.PerlinNoise(1, Time.time * shakeSpeed) - 0.5f);
            float offsetY = maxTranslation * shakeAmount * (Mathf.PerlinNoise(2, Time.time * shakeSpeed) - 0.5f);

            // Apply as an OFFSET rather than overriding the whole rotation
            transform.localPosition = new Vector3(offsetX, offsetY, 0);
            transform.localRotation = Quaternion.Euler(0, 0, roll);
        }
        else
        {
            // Smoothly return to zero when shake is over
            transform.localPosition = Vector3.Lerp(transform.localPosition, Vector3.zero, Time.deltaTime * 5f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.identity, Time.deltaTime * 5f);
        }
    }
}