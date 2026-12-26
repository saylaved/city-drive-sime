using UnityEngine;
using UnityEngine.Rendering;

/// Builds the whole game world when the scene starts.
public class GameBootstrap : MonoBehaviour
{
    Light sun;
    Camera view;
    bool night;

    void Start()
    {
        sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;

        CityBuilder.Build();
        CarController car = CarFactory.Create(new Vector3(3f, 0.8f, -50f));

        var cameraObject = new GameObject("Camera");
        view = cameraObject.AddComponent<Camera>();
        view.nearClipPlane = 0.08f;
        view.farClipPlane = 600f;
        view.clearFlags = CameraClearFlags.SolidColor;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<CarCamera>().target = car;
        gameObject.AddComponent<Hud>().car = car;

        ApplyTime();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.N))
        {
            night = !night;
            ApplyTime();
        }
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
    }

    void ApplyTime()
    {
        Color sky = night ? new Color(0.02f, 0.03f, 0.07f) : new Color(0.55f, 0.7f, 0.85f);
        sun.transform.rotation = Quaternion.Euler(night ? 60f : 38f, -35f, 0f);
        sun.intensity = night ? 0.12f : 1.4f;
        sun.color = night ? new Color(0.6f, 0.7f, 1f) : new Color(1f, 0.94f, 0.84f);
        view.backgroundColor = sky;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = night ? new Color(0.08f, 0.09f, 0.14f) : new Color(0.42f, 0.46f, 0.52f);
        RenderSettings.fog = false;
        CityBuilder.Windows.SetColor("_EmissionColor", night ? new Color(1.6f, 1.1f, 0.5f) : Color.black);
    }
}

/// Helpers for simple geometry and materials.
public static class Shapes
{
    public static Material Lit(Color color, float smoothness = 0.2f, float metallic = 0f)
    {
        var material = new Material(Resources.Load<Material>("BaseLit")) { color = color };
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        return material;
    }

    public static Material Emissive(Color color, Color emission)
    {
        var material = new Material(Resources.Load<Material>("BaseEmissive")) { color = color };
        material.SetColor("_EmissionColor", emission);
        return material;
    }

    public static GameObject Make(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale,
        Material material, bool solid = false)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position;
        shape.transform.localScale = scale;
        shape.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(shape.GetComponent<Collider>());
        return shape;
    }
}
