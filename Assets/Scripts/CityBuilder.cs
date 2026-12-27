using System.Linq;
using UnityEngine;

/// Brings the modelled town to life: traffic lights, street lamps and lit windows.
public static class CityBuilder
{
    public const int DetailLayer = 8;
    public const string LampName = "Street lamp light";
    public static readonly string[] NightMaterials = { "glass_lit", "tower_lit", "lamp_glow" };

    static StreetLamps lamps;

    public static void Build()
    {
        Vector3[] positions = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(item => item.name == LampName).Select(item => item.position).ToArray();
        lamps = new GameObject("Street lamps").AddComponent<StreetLamps>();
        lamps.Setup(positions);
        BuildTrafficLights(TownPlan.Load());
    }

    public static void SetNight(bool night)
    {
        lamps.SetNight(night);
        foreach (string name in NightMaterials)
        {
            Color glow = name == "lamp_glow" ? new Color(4f, 3f, 1.8f) : new Color(1.5f, 1f, 0.45f);
            Resources.Load<Material>("City/" + name).SetColor("_EmissionColor", night ? glow : Color.black);
        }
    }

    static void BuildTrafficLights(TownPlan plan)
    {
        var root = new GameObject("Traffic lights").transform;
        for (int column = 1; column < plan.lines.Length - 1; column++)
        for (int row = 1; row < plan.lines.Length - 1; row++)
        {
            float x = plan.lines[column], z = plan.lines[row];
            if (plan.IsRoundabout(x, z)) continue;
            foreach (Vector3 direction in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
            {
                bool vertical = Mathf.Abs(direction.z) > 0.5f;
                float ownHalf = plan.HalfWidth(vertical ? x : z, vertical);
                float crossHalf = plan.HalfWidth(vertical ? z : x, !vertical);
                var light = new GameObject("Traffic light").AddComponent<TrafficLight>();
                light.transform.SetParent(root);
                light.Setup(new Vector3(x, 0, z), direction, (column + row) * 4f, ownHalf, crossHalf);
            }
        }
    }
}

/// A small set of real lights that always stands at the lamps nearest to the camera.
public class StreetLamps : MonoBehaviour
{
    const int Count = 28;

    Vector3[] positions;
    Light[] lights;
    float nextTime;
    bool night;

    public void Setup(Vector3[] lampPositions)
    {
        positions = lampPositions;
        lights = new Light[Mathf.Min(Count, positions.Length)];
        for (int i = 0; i < lights.Length; i++)
        {
            Light lamp = new GameObject("Lamp light").AddComponent<Light>();
            lamp.transform.SetParent(transform);
            lamp.transform.rotation = Quaternion.Euler(90f, 0, 0);
            lamp.type = LightType.Spot;
            lamp.spotAngle = 140f;
            lamp.innerSpotAngle = 60f;
            lamp.range = 24f;
            lamp.intensity = 170f;
            lamp.color = new Color(1f, 0.82f, 0.58f);
            lamp.enabled = false;
            lights[i] = lamp;
        }
    }

    public void SetNight(bool isNight)
    {
        night = isNight;
        nextTime = 0f;
        foreach (Light lamp in lights) lamp.enabled = night;
    }

    void LateUpdate()
    {
        if (!night || Time.time < nextTime || Camera.main == null) return;
        nextTime = Time.time + 0.4f;
        Transform view = Camera.main.transform;
        // The point ahead matters more than the lamps left behind.
        Vector3 focus = view.position + view.forward * 35f;
        Vector3[] nearest = positions.OrderBy(place => (place - focus).sqrMagnitude).Take(lights.Length).ToArray();
        for (int i = 0; i < lights.Length; i++) lights[i].transform.position = nearest[i];
    }
}
