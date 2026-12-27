using System.Linq;
using UnityEngine;

/// Brings the modelled district to life: traffic lights, street lamps and lit windows.
public static class CityBuilder
{
    public const int TreeLayer = 8;
    public const string LampName = "Street lamp light";
    const float Spacing = 80f;
    const int Half = 2;

    static Light[] lamps;
    static Material windows, lampGlow;

    public static void Build()
    {
        lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(lamp => lamp.name == LampName).ToArray();
        windows = Resources.Load<Material>("City/glass_lit");
        lampGlow = Resources.Load<Material>("City/lamp_glow");
        BuildTrafficLights();
    }

    public static void SetNight(bool night)
    {
        foreach (Light lamp in lamps) lamp.enabled = night;
        windows.SetColor("_EmissionColor", night ? new Color(1.5f, 1f, 0.45f) : Color.black);
        lampGlow.SetColor("_EmissionColor", night ? new Color(4f, 3f, 1.8f) : Color.black);
    }

    static void BuildTrafficLights()
    {
        var root = new GameObject("Traffic lights").transform;
        for (int x = -Half + 1; x < Half; x++)
        for (int z = -Half + 1; z < Half; z++)
        foreach (Vector3 direction in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
        {
            var light = new GameObject("Traffic light").AddComponent<TrafficLight>();
            light.transform.SetParent(root);
            light.Setup(new Vector3(x * Spacing, 0, z * Spacing), direction, (x + z) * 4f);
        }
    }
}
