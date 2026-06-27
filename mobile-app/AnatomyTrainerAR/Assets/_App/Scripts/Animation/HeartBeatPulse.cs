using UnityEngine;

public class HeartBeatPulse : MonoBehaviour
{
    [Header("Beat")]
    [SerializeField] private float bpm = 72f;

    // How big the pulse is (0.04–0.10 looks natural)
    [SerializeField, Range(0f, 0.3f)]
    private float intensity = 0.06f;

    // Controls how sharp the beat looks
    [SerializeField, Range(1f, 6f)]
    private float sharpness = 2.2f;

    // Smoothness of scaling
    [SerializeField] private float scaleLerp = 25f;

    private Vector3 restScale;
    private float phase;

    private void OnEnable()
    {
        // Lock the original scale once
        restScale = transform.localScale;
        phase = 0f;
    }

    private void Update()
    {
        // Beats per second
        float bps = Mathf.Max(0.01f, bpm / 60f);

        // Update phase
        phase += Time.deltaTime * bps;
        float t = phase % 1f;

        // Smooth heartbeat curve: 0 → 1 → 0
        float beat = Mathf.Pow(Mathf.Sin(t * Mathf.PI), sharpness);

        // Target scale
        Vector3 target = restScale * (1f + beat * intensity);

        // Smoothly scale
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            target,
            Time.deltaTime * scaleLerp
        );
    }
}