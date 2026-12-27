using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// Puts the Blender model of the town into the open scene with materials, colliders, LODs and lamps.
public static class CityImporter
{
    const string ModelPath = "Assets/City/ZarechyeMap.fbx";
    const string TextureFolder = "Assets/City/Textures/";
    const string MaterialFolder = "Assets/Resources/City/";
    const float WorldSize = 900f, TownEdge = 392f;

    static readonly string[] SmallThings = { "Bench_", "Bin_", "Sign_", "Stop_", "Pole_", "LAMPHEAD_" };

    public static void AddToScene()
    {
        Directory.CreateDirectory(MaterialFolder);
        AssetDatabase.Refresh();
        Dictionary<string, Material> materials = CreateMaterials();

        GameObject city = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
        city.name = "City";
        // Blender's Y axis becomes Unity's Z after this turn, so both maps share coordinates.
        city.transform.rotation = Quaternion.Euler(0, 180f, 0);
        // Unity groups every "_LOD" object into one set by itself; the sets are made per block below.
        foreach (LODGroup group in city.GetComponentsInChildren<LODGroup>()) Object.DestroyImmediate(group);

        int solids = 0, lamps = 0;
        var trees = new List<MeshRenderer>();
        var lightTrees = new List<MeshRenderer>();
        var blocks = new Dictionary<string, MeshRenderer>();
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

            if (item.name.StartsWith("Block_")) blocks[item.name] = renderer;
            else if (item.name.StartsWith("Tree_")) trees.Add(renderer);
            else if (item.name.EndsWith("_LOD1")) lightTrees.Add(renderer);
            else if (item.name.StartsWith("FarTree_") || item.name == "Hills") renderer.shadowCastingMode = ShadowCastingMode.Off;
            else if (SmallThings.Any(item.name.StartsWith)) item.layer = CityBuilder.DetailLayer;

            if (item.name.StartsWith("LAMPHEAD_"))
            {
                var lamp = new GameObject(CityBuilder.LampName).transform;
                lamp.SetParent(city.transform);
                lamp.position = renderer.bounds.center + Vector3.down * 0.1f;
                lamps++;
            }
        }

        GroupBlocks(blocks);
        GroupTrees(trees, lightTrees);
        AddGround();
        Debug.Log($"::notice title=City::colliders {solids}, street lamps {lamps}, blocks {blocks.Count / 2}, trees {trees.Count}");
        if (solids == 0 || lamps == 0 || blocks.Count != 50 || trees.Count == 0 || lightTrees.Count != 3)
            throw new System.Exception("The city model was not imported correctly");
    }

    static void GroupBlocks(Dictionary<string, MeshRenderer> blocks)
    {
        foreach (string name in blocks.Keys.Where(key => key.EndsWith("_LOD0")))
        {
            MeshRenderer full = blocks[name], light = blocks[name.Replace("_LOD0", "_LOD1")];
            var group = new GameObject(name.Replace("_LOD0", "")).AddComponent<LODGroup>();
            group.transform.SetParent(full.transform.parent, false);
            full.transform.SetParent(group.transform, true);
            light.transform.SetParent(group.transform, true);
            group.SetLODs(new[] { new LOD(0.48f, new Renderer[] { full }), new LOD(0.01f, new Renderer[] { light }) });
            group.RecalculateBounds();
        }
    }

    static void GroupTrees(List<MeshRenderer> trees, List<MeshRenderer> lightTrees)
    {
        float Size(Component item) => item.GetComponent<MeshFilter>().sharedMesh.bounds.size.magnitude;
        foreach (MeshRenderer tree in trees)
        {
            float size = Size(tree);
            MeshRenderer match = lightTrees.OrderBy(candidate => Mathf.Abs(Size(candidate) - size)).First();
            var light = new GameObject("Light version");
            light.transform.SetParent(tree.transform, false);
            light.AddComponent<MeshFilter>().sharedMesh = match.GetComponent<MeshFilter>().sharedMesh;
            var lightRenderer = light.AddComponent<MeshRenderer>();
            lightRenderer.sharedMaterials = match.sharedMaterials;
            var group = tree.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.24f, new Renderer[] { tree }), new LOD(0.02f, new Renderer[] { lightRenderer }) });
            group.RecalculateBounds();
        }
        foreach (MeshRenderer light in lightTrees) Object.DestroyImmediate(light.gameObject);
    }

    static void AddGround()
    {
        TownPlan plan = TownPlan.Load();
        var ground = new GameObject("Ground");
        AddBox(ground, -WorldSize, -WorldSize, WorldSize, plan.riverLow, -1f, 0f);
        AddBox(ground, -WorldSize, plan.riverHigh, WorldSize, WorldSize, -1f, 0f);
        AddBox(ground, -WorldSize, plan.riverLow, WorldSize, plan.riverHigh, -6f, -4f);
        foreach (float line in plan.lines)
        {
            float half = plan.HalfWidth(line, true) + 2.6f;
            AddBox(ground, line - half, plan.riverLow - 1f, line + half, plan.riverHigh + 1f, -1f, 0f);
        }
        // Invisible walls keep the car on the map.
        AddBox(ground, -TownEdge - 2f, -TownEdge, -TownEdge, TownEdge, -5f, 12f);
        AddBox(ground, TownEdge, -TownEdge, TownEdge + 2f, TownEdge, -5f, 12f);
        AddBox(ground, -TownEdge, -TownEdge - 2f, TownEdge, -TownEdge, -5f, 12f);
        AddBox(ground, -TownEdge, TownEdge, TownEdge, TownEdge + 2f, -5f, 12f);
    }

    static void AddBox(GameObject owner, float x0, float z0, float x1, float z1, float bottom, float top)
    {
        var box = owner.AddComponent<BoxCollider>();
        box.center = new Vector3((x0 + x1) / 2f, (bottom + top) / 2f, (z0 + z1) / 2f);
        box.size = new Vector3(x1 - x0, top - bottom, z1 - z0);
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
        Add("panel", "grey_plaster_02", 0.9f, 0.88f, 0.84f, 0.1f);
        Add("panel_warm", "plastered_wall_04", 0.95f, 0.78f, 0.62f, 0.1f);
        Add("concrete", "concrete_floor_02", 0.85f, 0.85f, 0.85f, 0.15f);
        Add("roof", "clay_roof_tiles_02", 0.9f, 0.8f, 0.75f, 0.2f);
        Add("bark", "bark_brown_02", 0.9f, 0.85f, 0.8f, 0.05f);
        Add("trim", null, 0.8f, 0.78f, 0.73f, 0.3f);
        Add("frame", null, 0.75f, 0.75f, 0.73f, 0.5f);
        Add("glass", null, 0.05f, 0.08f, 0.1f, 0.94f);
        Add("glass_lit", null, 0.07f, 0.09f, 0.1f, 0.92f);
        Add("tower_glass", null, 0.09f, 0.16f, 0.2f, 0.95f, 0.3f);
        Add("tower_lit", null, 0.11f, 0.17f, 0.2f, 0.93f, 0.3f);
        Add("metal", null, 0.05f, 0.055f, 0.06f, 0.6f, 0.6f);
        Add("steel_pole", null, 0.4f, 0.41f, 0.42f, 0.6f, 0.7f);
        Add("wood", null, 0.25f, 0.12f, 0.05f, 0.4f);
        Add("paint", null, 0.75f, 0.75f, 0.72f, 0.3f);
        Add("white", null, 0.8f, 0.8f, 0.78f, 0.5f);
        Add("water", null, 0.03f, 0.09f, 0.1f, 0.96f);
        Add("red", null, 0.5f, 0.03f, 0.02f, 0.5f);
        Add("yellow", null, 0.75f, 0.42f, 0.03f, 0.5f);
        Add("blue", null, 0.03f, 0.14f, 0.42f, 0.5f);
        Add("pitch", null, 0.05f, 0.2f, 0.07f, 0.1f);
        Add("flowers", null, 0.55f, 0.08f, 0.2f, 0.1f);
        Add("hedge", null, 0.05f, 0.14f, 0.03f, 0.05f);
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
        foreach (string glowing in CityBuilder.NightMaterials)
        {
            materials[glowing].EnableKeyword("_EMISSION");
            materials[glowing].globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            materials[glowing].SetColor("_EmissionColor", Color.black);
        }
        return materials;
    }

    static Material CreateMaterial(string name, string texture, Color tint, float smoothness, float metallic)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = tint, enableInstancing = true };
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        if (texture != null)
        {
            material.mainTexture = LoadTexture(texture + "_diff.jpg", TextureImporterType.Default);
            material.SetTexture("_BumpMap", LoadTexture(texture + "_nor.jpg", TextureImporterType.NormalMap));
            material.EnableKeyword("_NORMALMAP");
        }
        AssetDatabase.CreateAsset(material, MaterialFolder + name + ".mat");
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
