using UnityEngine;

/// Assembles the game's own fictional hatchback from simple shapes.
public static class CarFactory
{
    public static CarController Create(Vector3 position)
    {
        var root = new GameObject("Player car");
        root.transform.position = position;
        Transform car = root.transform;

        var body = root.AddComponent<Rigidbody>();
        body.mass = 1150f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var hull = root.AddComponent<BoxCollider>();
        hull.center = new Vector3(0, 0.35f, 0);
        hull.size = new Vector3(1.7f, 0.7f, 4f);

        Material paint = Shapes.Lit(new Color(0.05f, 0.42f, 0.45f), 0.85f, 0.4f);
        Material dark = Shapes.Lit(new Color(0.05f, 0.05f, 0.06f), 0.3f);
        Material trim = Shapes.Lit(new Color(0.2f, 0.2f, 0.22f), 0.3f);

        Part(car, paint, 0, 0.3f, 0, 1.7f, 0.5f, 2.3f);
        Part(car, paint, 0, 0.42f, 1.5f, 1.66f, 0.4f, 1f);
        Part(car, paint, 0, 0.42f, -1.55f, 1.66f, 0.5f, 0.9f);
        Part(car, dark, 0, 0.2f, 2.02f, 1.68f, 0.25f, 0.12f);
        Part(car, dark, 0, 0.2f, -2.02f, 1.68f, 0.25f, 0.12f);
        Part(car, paint, 0, 1.24f, -0.4f, 1.4f, 0.06f, 1.7f);
        foreach (int side in new[] { -1, 1 })
        {
            Part(car, paint, side * 0.76f, 0.88f, 0.78f, 0.06f, 0.85f, 0.06f, -42f);
            Part(car, paint, side * 0.76f, 0.88f, -0.45f, 0.06f, 0.7f, 0.1f);
            Part(car, paint, side * 0.76f, 0.88f, -1.4f, 0.06f, 0.75f, 0.14f, 20f);
            Part(car, dark, side * 0.95f, 0.72f, 0.65f, 0.2f, 0.15f, 0.1f);
            Part(car, trim, side * 0.38f, 0.6f, -0.35f, 0.5f, 0.14f, 0.5f);
            Part(car, trim, side * 0.38f, 0.85f, -0.65f, 0.48f, 0.6f, 0.12f, -10f);
        }
        Part(car, dark, 0, 0.66f, 0.85f, 1.5f, 0.2f, 0.4f);

        var controller = root.AddComponent<CarController>();
        controller.steeringWheel = CreateSteeringWheel(car, dark);
        controller.brakeLamp = Shapes.Emissive(new Color(0.4f, 0, 0), Color.black);
        controller.leftLamp = Shapes.Emissive(new Color(0.5f, 0.25f, 0), Color.black);
        controller.rightLamp = Shapes.Emissive(new Color(0.5f, 0.25f, 0), Color.black);
        controller.headlights = new Light[2];
        Material headlamp = Shapes.Emissive(Color.white, new Color(0.6f, 0.6f, 0.55f));
        for (int i = 0; i < 2; i++)
        {
            int side = i * 2 - 1;
            Material signal = i == 0 ? controller.leftLamp : controller.rightLamp;
            Part(car, headlamp, side * 0.55f, 0.48f, 2f, 0.35f, 0.14f, 0.06f);
            Part(car, signal, side * 0.78f, 0.48f, 2f, 0.1f, 0.14f, 0.07f);
            Part(car, controller.brakeLamp, side * 0.6f, 0.52f, -2f, 0.26f, 0.2f, 0.06f);
            Part(car, signal, side * 0.78f, 0.52f, -2f, 0.1f, 0.2f, 0.07f);
            controller.headlights[i] = CreateHeadlight(car, side);
        }

        controller.wheels = new WheelCollider[4];
        controller.wheelVisuals = new Transform[4];
        for (int i = 0; i < 4; i++)
            CreateWheel(controller, i, new Vector3(i % 2 == 0 ? -0.76f : 0.76f, 0.15f, i < 2 ? 1.25f : -1.3f), dark, trim);
        body.centerOfMass = new Vector3(0, 0.05f, 0.1f);
        return controller;
    }

    static void Part(Transform car, Material material, float x, float y, float z,
        float width, float height, float length, float tilt = 0f)
    {
        GameObject part = Shapes.Make(PrimitiveType.Cube, car, new Vector3(x, y, z), new Vector3(width, height, length), material);
        part.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
    }

    static Transform CreateSteeringWheel(Transform car, Material material)
    {
        Transform pivot = new GameObject("Steering wheel").transform;
        pivot.SetParent(car, false);
        pivot.localPosition = new Vector3(-0.38f, 0.8f, 0.52f);
        const int segments = 20;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * 360f / segments;
            Vector3 place = Quaternion.Euler(0, 0, angle) * Vector3.up * 0.17f;
            Shapes.Make(PrimitiveType.Cube, pivot, place, new Vector3(0.06f, 0.025f, 0.025f), material)
                .transform.localRotation = Quaternion.Euler(0, 0, angle);
        }
        Shapes.Make(PrimitiveType.Cube, pivot, Vector3.zero, new Vector3(0.33f, 0.04f, 0.02f), material);
        return pivot;
    }

    static Light CreateHeadlight(Transform car, int side)
    {
        var lamp = new GameObject("Headlight").AddComponent<Light>();
        lamp.transform.SetParent(car, false);
        lamp.transform.localPosition = new Vector3(side * 0.55f, 0.5f, 2.1f);
        lamp.transform.localRotation = Quaternion.Euler(5f, 0, 0);
        lamp.type = LightType.Spot;
        lamp.range = 45f;
        lamp.spotAngle = 65f;
        lamp.intensity = 60f;
        lamp.enabled = false;
        return lamp;
    }

    static void CreateWheel(CarController controller, int index, Vector3 position, Material tyre, Material rim)
    {
        var holder = new GameObject("Wheel collider");
        holder.transform.SetParent(controller.transform, false);
        holder.transform.localPosition = position;
        var wheel = holder.AddComponent<WheelCollider>();
        wheel.radius = 0.31f;
        wheel.mass = 18f;
        wheel.suspensionDistance = 0.18f;
        wheel.forceAppPointDistance = 0.1f;
        wheel.suspensionSpring = new JointSpring { spring = 32000f, damper = 3500f, targetPosition = 0.5f };
        controller.wheels[index] = wheel;

        Transform visual = new GameObject("Wheel").transform;
        visual.SetParent(controller.transform, false);
        Quaternion sideways = Quaternion.Euler(0, 0, 90f);
        Shapes.Make(PrimitiveType.Cylinder, visual, Vector3.zero, new Vector3(0.62f, 0.1f, 0.62f), tyre)
            .transform.localRotation = sideways;
        Shapes.Make(PrimitiveType.Cylinder, visual, Vector3.zero, new Vector3(0.38f, 0.11f, 0.38f), rim)
            .transform.localRotation = sideways;
        controller.wheelVisuals[index] = visual;
    }
}
