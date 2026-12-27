using System;
using System.Linq;
using UnityEngine;

/// Logs the state of the running game twice a second when started with -telemetry.
public class Telemetry : MonoBehaviour
{
    float nextTime;
    int frames;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        if (!Environment.GetCommandLineArgs().Contains("-telemetry")) return;
        Application.runInBackground = true;
        new GameObject("Telemetry").AddComponent<Telemetry>();
    }

    void Update()
    {
        frames++;
        CarController car = CarController.Player;
        if (car == null || Time.unscaledTime < nextTime) return;
        nextTime = Time.unscaledTime + 0.5f;
        string sounds = string.Join(",", FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
            .Where(source => source.isPlaying && source.clip != null && source.volume > 0.02f)
            .Select(source => source.clip.name));
        Debug.Log(FormattableString.Invariant(
            $"TELEMETRY speed={car.SpeedKmh:F1} gear={car.Gear} throttle={car.Throttle:F2} z={car.transform.position.z:F1} frames={frames} sounds={sounds}"));
        frames = 0;
    }
}
