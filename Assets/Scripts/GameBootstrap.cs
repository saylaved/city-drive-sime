using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Starts the game: light, sky, city, car, camera and ambient sound.
public class GameBootstrap : MonoBehaviour
{
    const float DetailDistance = 180f;

    Light sun;
    Material sky;
    ReflectionProbe reflections;
    AudioSource dayAmbience, nightAmbience;
    CarController car;
    bool night;

    void Start()
    {
        sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sky = new Material(Resources.Load<Material>("Sky"));
        RenderSettings.skybox = sky;
        RenderSettings.sun = sun;

        CityBuilder.Build();
        car = CarFactory.Create(new Vector3(-222f, 0.6f, -195f));
        CreateCamera(car);
        CreatePostProcessing();
        CreateReflections();
        gameObject.AddComponent<Hud>().car = car;
        dayAmbience = CreateAmbience("city_day");
        nightAmbience = CreateAmbience("city_night");
        ApplyTime();
    }

    void CreateCamera(CarController car)
    {
        var cameraObject = new GameObject("Camera");
        var view = cameraObject.AddComponent<Camera>();
        view.nearClipPlane = 0.08f;
        cameraObject.tag = "MainCamera";
        view.farClipPlane = 1300f;
        view.clearFlags = CameraClearFlags.Skybox;
        var distances = new float[32];
        distances[CityBuilder.DetailLayer] = DetailDistance;
        view.layerCullDistances = distances;
        view.layerCullSpherical = true;
        view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<CarCamera>().target = car;
    }

    static void CreatePostProcessing()
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 1.1f;
        bloom.intensity.value = 0.3f;
        profile.Add<ColorAdjustments>(true).postExposure.value = 0.35f;
        var volume = new GameObject("Post processing").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.profile = profile;
    }

    void CreateReflections()
    {
        reflections = new GameObject("Reflections").AddComponent<ReflectionProbe>();
        reflections.transform.position = new Vector3(0, 6f, 0);
        reflections.size = new Vector3(1000f, 200f, 1000f);
        reflections.mode = ReflectionProbeMode.Realtime;
        reflections.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        reflections.resolution = 128;
        reflections.farClipPlane = 300f;
    }

    AudioSource CreateAmbience(string clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = Resources.Load<AudioClip>("Audio/" + clip);
        source.loop = true;
        source.volume = 0f;
        source.Play();
        return source;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.N))
        {
            night = !night;
            ApplyTime();
        }
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
        dayAmbience.volume = Mathf.MoveTowards(dayAmbience.volume, night ? 0f : 0.5f, 0.3f * Time.deltaTime);
        nightAmbience.volume = Mathf.MoveTowards(nightAmbience.volume, night ? 0.6f : 0f, 0.3f * Time.deltaTime);
    }

    void ApplyTime()
    {
        sun.transform.rotation = Quaternion.Euler(night ? 55f : 40f, -35f, 0f);
        sun.intensity = night ? 0.08f : 1.6f;
        sun.color = night ? new Color(0.6f, 0.7f, 1f) : new Color(1f, 0.94f, 0.84f);
        sky.SetFloat("_Exposure", night ? 0.05f : 1.15f);

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = night ? new Color(0.12f, 0.14f, 0.22f) : new Color(0.5f, 0.58f, 0.7f);
        RenderSettings.ambientEquatorColor = night ? new Color(0.1f, 0.1f, 0.15f) : new Color(0.42f, 0.44f, 0.46f);
        RenderSettings.ambientGroundColor = night ? new Color(0.02f, 0.02f, 0.03f) : new Color(0.24f, 0.22f, 0.2f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0013f;
        RenderSettings.fogColor = night ? new Color(0.02f, 0.025f, 0.045f) : new Color(0.66f, 0.74f, 0.82f);
        CityBuilder.SetNight(night);
        car.SetHeadlights(night);
        reflections.RenderProbe();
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
