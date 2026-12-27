using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// Puts the Blender model of the district into the open scene with materials, colliders and lamps.
public static class CityImporter
{
    const string ModelPath = "Assets/City/ZarechyeCity.fbx";
    const string TextureFolder = "Assets/City/Textures/";
    const string MaterialFolder = "Assets/Resources/City/";

    public static void AddToScene()
    {
        Directory.CreateDirectory(MaterialFolder);
        AssetDatabase.Refresh();
        Dictionary<string, Material> materials = CreateMaterials();

        GameObject city = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
        city.name = "City";
        int solids = 0, lamps = 0;
        foreach (MeshRenderer renderer in city.GetComponentsInChildren<MeshRenderer>())
        {
            GameObject item = renderer.gameObject;
            if (item.name.StartsWith("COL_"))
            {
                item.AddComponent<BoxCollider>();
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(item.GetComponent<MeshFilter>());
                solids++;
                continue;
            }

            Material[] slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++) slots[i] = materials[slots[i].name];
            renderer.sharedMaterials = slots;
            if (item.name.StartsWith("Tree_")) item.layer = CityBuilder.TreeLayer;
            if (item.name.StartsWith("LAMPHEAD_"))
            {
                AddLamp(city.transform, renderer.bounds.center);
                lamps++;
            }
        }

        var ground = new GameObject("Ground").AddComponent<BoxCollider>();
        ground.size = new Vector3(900f, 1f, 900f);
        ground.center = new Vector3(0, -0.5f, 0);
        Debug.Log($"::notice title=City::colliders {solids}, street lamps {lamps}");
        if (solids == 0 || lamps == 0) throw new System.Exception("The city model was not imported correctly");
    }

    static void AddLamp(Transform city, Vector3 position)
    {
        var lamp = new GameObject(CityBuilder.LampName).AddComponent<Light>();
        lamp.transform.SetParent(city);
        lamp.transform.SetPositionAndRotation(position + Vector3.down * 0.1f, Quaternion.Euler(90f, 0, 0));
        lamp.type = LightType.Spot;
        lamp.spotAngle = 140f;
        lamp.innerSpotAngle = 60f;
        lamp.range = 22f;
        lamp.intensity = 70f;
        lamp.color = new Color(1f, 0.82f, 0.58f);
        lamp.enabled = false;
    }

    static Dictionary<string, Material> CreateMaterials()
    {
        var materials = new Dictionary<string, Material>();
        void Add(string name, string texture, float red, float green, float blue, float smoothness, float metallic = 0f)
        {
            materials[name] = CreateMaterial(name, texture, new Color(red, green, blue).gamma, smoothness, metallic);
        }

        Add("asphalt", "asphalt_02", 0.62f, 0.62f, 0.64f, 0.2f);
        Add("pavement", "concrete_pavement", 0.85f, 0.83f, 0.8f, 0.15f);
        Add("grass", "leafy_grass", 0.3f, 0.52f, 0.16f, 0.05f);
        Add("brick", "brick_wall_006", 1f, 0.93f, 0.88f, 0.1f);
        Add("plaster_ochre", "painted_plaster_wall", 0.95f, 0.74f, 0.46f, 0.1f);
        Add("plaster_cream", "plastered_wall_04", 1f, 0.95f, 0.84f, 0.1f);
        Add("plaster_blue", "grey_plaster_02", 0.68f, 0.8f, 0.88f, 0.1f);
        Add("concrete", "concrete_floor_02", 0.85f, 0.85f, 0.85f, 0.15f);
        Add("roof", "clay_roof_tiles_02", 0.9f, 0.8f, 0.75f, 0.2f);
        Add("bark", "bark_brown_02", 0.9f, 0.85f, 0.8f, 0.05f);
        Add("trim", null, 0.8f, 0.78f, 0.73f, 0.3f);
        Add("frame", null, 0.75f, 0.75f, 0.73f, 0.5f);
        Add("glass", null, 0.05f, 0.08f, 0.1f, 0.94f);
        Add("glass_lit", null, 0.07f, 0.09f, 0.1f, 0.92f);
        Add("metal", null, 0.05f, 0.055f, 0.06f, 0.6f, 0.6f);
        Add("wood", null, 0.25f, 0.12f, 0.05f, 0.4f);
        Add("paint", null, 0.75f, 0.75f, 0.72f, 0.3f);
        Add("leaves_a", null, 0.09f, 0.2f, 0.04f, 0.2f);
        Add("leaves_b", null, 0.16f, 0.27f, 0.06f, 0.2f);
        Add("sign_teal", null, 0.03f, 0.2f, 0.2f, 0.5f);
        Add("sign_wine", null, 0.28f, 0.04f, 0.06f, 0.5f);
        Add("lamp_glow", null, 0.95f, 0.9f, 0.75f, 0.6f);
        foreach (string leaves in new[] { "leaves_a", "leaves_b" })
        {
            materials[leaves].SetFloat("_Cull", 0f);
            materials[leaves].doubleSidedGI = true;
        }
        foreach (string glowing in new[] { "glass_lit", "lamp_glow" })
        {
            materials[glowing].EnableKeyword("_EMISSION");
            materials[glowing].globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            materials[glowing].SetColor("_EmissionColor", Color.black);
        }
        return materials;
    }

    static Material CreateMaterial(string name, string texture, Color tint, float smoothness, float metallic)
    {
        string path = MaterialFolder + name + ".mat";
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = tint, enableInstancing = true };
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        if (texture != null)
        {
            material.mainTexture = LoadTexture(texture + "_diff.jpg", TextureImporterType.Default);
            material.SetTexture("_BumpMap", LoadTexture(texture + "_nor.jpg", TextureImporterType.NormalMap));
            material.EnableKeyword("_NORMALMAP");
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Texture2D LoadTexture(string file, TextureImporterType type)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(TextureFolder + file);
        if (importer.textureType != type || importer.anisoLevel != 8)
        {
            importer.textureType = type;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + file);
    }
}
