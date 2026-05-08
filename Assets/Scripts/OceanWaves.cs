using UnityEngine;

/// <summary>
/// Animates ocean wave strips with sine wave motion.
/// </summary>
public class OceanWaves : MonoBehaviour
{
    float[] phases;
    float[] speeds;
    float[] amplitudes;
    Transform[] waveTransforms;

    void Start()
    {
        int count = transform.childCount;
        waveTransforms = new Transform[count];
        phases = new float[count];
        speeds = new float[count];
        amplitudes = new float[count];

        for (int i = 0; i < count; i++)
        {
            waveTransforms[i] = transform.GetChild(i);
            phases[i] = i * 1.2f;
            speeds[i] = 0.5f + i * 0.2f;
            amplitudes[i] = 0.06f - i * 0.015f;
        }
    }

    void Update()
    {
        for (int i = 0; i < waveTransforms.Length; i++)
        {
            phases[i] += speeds[i] * Time.deltaTime;
            var pos = waveTransforms[i].localPosition;
            float baseY = -0.1f - i * 0.15f;
            pos.y = baseY + Mathf.Sin(phases[i]) * amplitudes[i];
            pos.x = Mathf.Sin(phases[i] * 0.3f) * 0.1f;
            waveTransforms[i].localPosition = pos;
        }
    }
}
