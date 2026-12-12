using UnityEngine;

/// Engine sound for a tuktuk. Put it on the same object as TukTukController.
/// Plays only while the tuktuk is being ridden; pitch and volume rise with speed.
public class TukTukEngineSound : MonoBehaviour
{
    [Tooltip("A short engine loop (idle/running sound).")]
    public AudioClip engineClip;

    [Range(0f, 1f)] public float idleVolume = 0.25f;
    [Range(0f, 1f)] public float maxVolume = 0.6f;
    public float idlePitch = 0.8f;
    public float maxPitch = 1.8f;
    [Tooltip("Speed (m/s) at which the engine sounds fully revved.")]
    public float topSpeed = 15f;

    AudioSource source;
    Rigidbody body;
    Behaviour controller;

    void Awake()
    {
        controller = GetComponent<TukTukController>();
        body = GetComponentInParent<Rigidbody>();

        // Our own AudioSource, so it doesn't clash with the music player's
        source = gameObject.AddComponent<AudioSource>();
        source.clip = engineClip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 3D: quieter when far away
        source.volume = idleVolume;
        source.pitch = idlePitch;
    }

    void Update()
    {
        bool riding = controller != null && controller.enabled;

        if (riding && !source.isPlaying) source.Play();
        if (!riding && source.isPlaying) source.Stop();
        if (!riding) return;

        float speed = 0f;
        if (body != null)
        {
            Vector3 v = body.linearVelocity;
            speed = new Vector3(v.x, 0f, v.z).magnitude;
        }

        float t = Mathf.Clamp01(speed / topSpeed);
        float dt = Time.deltaTime * 5f; // smooth changes
        source.pitch = Mathf.Lerp(source.pitch, Mathf.Lerp(idlePitch, maxPitch, t), dt);
        source.volume = Mathf.Lerp(source.volume, Mathf.Lerp(idleVolume, maxVolume, t), dt);
    }
}