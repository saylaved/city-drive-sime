using UnityEngine;

/// Generates the fictional district: a street grid, blocks, houses and traffic lights.
public static class CityBuilder
{
    const float Spacing = 80f;
    const float RoadWidth = 12f;
    const int Half = 2;
    const float Extent = Half * Spacing + RoadWidth / 2f;

    public static Material Windows { get; private set; }

    public static void Build()
    {
        Random.InitState(1207);
        Windows = Shapes.Emissive(new Color(0.18f, 0.25f, 0.32f), Color.black);
        var root = new GameObject("City").transform;

        Shapes.Make(PrimitiveType.Cube, root, new Vector3(0, -0.5f, 0), new Vector3(700, 1, 700),
            Shapes.Lit(new Color(0.25f, 0.36f, 0.2f)), true);
        Shapes.Make(PrimitiveType.Cube, root, new Vector3(0, 0.005f, 0), new Vector3(2 * Extent, 0.02f, 2 * Extent),
            Shapes.Lit(new Color(0.13f, 0.13f, 0.14f), 0.35f));

        BuildMarkings(root);
        BuildBlocks(root);
        StaticBatchingUtility.Combine(root.gameObject);
        BuildTrafficLights();
    }

    static void BuildMarkings(Transform root)
    {
        Material paint = Shapes.Lit(new Color(0.85f, 0.85f, 0.82f));
        for (int road = -Half; road <= Half; road++)
        for (int section = -Half; section < Half; section++)
        {
            float line = road * Spacing;
            float middle = (section + 0.5f) * Spacing;
            for (float offset = -26f; offset <= 26f; offset += 6.5f)
                Paint(root, paint, line, middle + offset, 0.15f, 3f);
            foreach (int side in new[] { -1, 1 })
            {
                float end = middle + side * 31f;
                Paint(root, paint, line - side * 3f, end - side * 1.5f, 5.4f, 0.4f);
                for (float stripe = -5f; stripe <= 5f; stripe += 1.25f)
                    Paint(root, paint, line + stripe, end + side * 1.2f, 0.6f, 2.6f);
            }
        }
    }

    // Paints the same mark on a north-south road and on the matching east-west road.
    static void Paint(Transform root, Material paint, float across, float along, float width, float length)
    {
        Shapes.Make(PrimitiveType.Cube, root, new Vector3(across, 0.02f, along), new Vector3(width, 0.012f, length), paint);
        Shapes.Make(PrimitiveType.Cube, root, new Vector3(along, 0.02f, -across), new Vector3(length, 0.012f, width), paint);
    }

    static void BuildBlocks(Transform root)
    {
        Material pavement = Shapes.Lit(new Color(0.48f, 0.47f, 0.45f));
        Material grass = Shapes.Lit(new Color(0.24f, 0.4f, 0.2f));
        Material trunk = Shapes.Lit(new Color(0.3f, 0.2f, 0.13f));
        Material leaves = Shapes.Lit(new Color(0.2f, 0.38f, 0.16f));
        Material[] walls =
        {
            Shapes.Lit(new Color(0.72f, 0.52f, 0.38f)), Shapes.Lit(new Color(0.78f, 0.74f, 0.64f)),
            Shapes.Lit(new Color(0.45f, 0.55f, 0.6f)), Shapes.Lit(new Color(0.62f, 0.64f, 0.52f))
        };
        float size = Spacing - RoadWidth;

        for (int x = -Half; x < Half; x++)
        for (int z = -Half; z < Half; z++)
        {
            var center = new Vector3((x + 0.5f) * Spacing, 0, (z + 0.5f) * Spacing);
            Shapes.Make(PrimitiveType.Cube, root, center + Vector3.up * 0.07f, new Vector3(size, 0.14f, size), pavement, true);
            Shapes.Make(PrimitiveType.Cube, root, center + Vector3.up * 0.15f, new Vector3(size - 9, 0.04f, size - 9), grass);

            bool park = x == 0 && z == 0;
            for (int a = -1; a <= 1; a += 2)
            for (int b = -1; b <= 1; b += 2)
            {
                if (!park)
                    BuildHouse(root, center + new Vector3(a * 15f, 0.14f, b * 15f), walls[Random.Range(0, walls.Length)]);
                BuildTree(root, center + new Vector3(a * 28f, 0.14f, b * 8f), trunk, leaves);
                BuildTree(root, center + new Vector3(a * 8f, 0.14f, b * 28f), trunk, leaves);
                if (park) BuildTree(root, center + new Vector3(a * 14f, 0.14f, b * 14f), trunk, leaves);
            }
        }
    }

    static void BuildHouse(Transform root, Vector3 position, Material wall)
    {
        int floors = Random.Range(3, 10);
        float height = floors * 3f + 1f;
        float width = Random.Range(16f, 21f);
        float depth = Random.Range(14f, 20f);
        Shapes.Make(PrimitiveType.Cube, root, position + Vector3.up * height / 2, new Vector3(width, height, depth), wall, true);
        for (int floor = 0; floor < floors; floor++)
        {
            Vector3 level = position + Vector3.up * (floor * 3f + 2f);
            for (float w = -width / 2 + 2f; w <= width / 2 - 2f; w += 3.2f)
                Shapes.Make(PrimitiveType.Cube, root, level + Vector3.right * w, new Vector3(1.5f, 1.5f, depth + 0.1f), Windows);
            for (float d = -depth / 2 + 2f; d <= depth / 2 - 2f; d += 3.2f)
                Shapes.Make(PrimitiveType.Cube, root, level + Vector3.forward * d, new Vector3(width + 0.1f, 1.5f, 1.5f), Windows);
        }
    }

    static void BuildTree(Transform root, Vector3 position, Material trunk, Material leaves)
    {
        float height = Random.Range(3f, 4.5f);
        Shapes.Make(PrimitiveType.Cylinder, root, position + Vector3.up * height / 2, new Vector3(0.3f, height / 2, 0.3f), trunk, true);
        Shapes.Make(PrimitiveType.Sphere, root, position + Vector3.up * (height + 0.8f), new Vector3(3.2f, 3.6f, 3.2f), leaves);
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
