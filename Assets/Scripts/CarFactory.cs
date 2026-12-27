using System.Collections.Generic;
using UnityEngine;

/// Sets up the game's own fictional muscle coupe, the Grom V8, from its Blender model.
public static class CarFactory
{
    const float WheelRadius = 0.335f;
    const float WheelHeight = 0.15f;
    const float SuspensionTravel = 0.18f;
    // Distance from the car's origin down to the ground when the suspension is at rest.
    const float GroundOffset = WheelHeight - SuspensionTravel / 2f - WheelRadius;

    public static CarController Create(Vector3 position)
    {
        var root = new GameObject("Player car");
        root.transform.position = position;
        Transform car = root.transform;

        var body = root.AddComponent<Rigidbody>();
        body.mass = 1550f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var hull = root.AddComponent<BoxCollider>();
        hull.center = new Vector3(0, 0.37f, -0.02f);
        hull.size = new Vector3(1.76f, 0.7f, 5.0f);

        var controller = root.AddComponent<CarController>();
        Dictionary<string, Material> materials = CreateMaterials();
        controller.brakeLamp = materials["lamp_brake"];
        controller.leftLamp = materials["lamp_left"];
        controller.rightLamp = materials["lamp_right"];

        // Blender's forward axis becomes -Z after import, so the model is turned around.
        GameObject model = Object.Instantiate(Resources.Load<GameObject>("Car/GromV8"), car);
        model.transform.localPosition = new Vector3(0, GroundOffset, 0);
        model.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
        {
            Material[] slots = part.sharedMaterials;
            for (int i = 0; i < slots.Length; i++) slots[i] = materials[slots[i].name];
            part.sharedMaterials = slots;
        }

        controller.steeringWheel = MountSteeringWheel(car, model.transform.Find("SteeringWheel"));
        controller.headlights = new[] { CreateHeadlight(car, -1), CreateHeadlight(car, 1) };
        controller.wheels = new WheelCollider[4];
        controller.wheelVisuals = new Transform[4];
        Transform wheelModel = model.transform.Find("Wheel");
        for (int i = 0; i < 4; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            CreateWheel(controller, i, new Vector3(side * 0.77f, WheelHeight, i < 2 ? 1.50f : -1.42f), wheelModel);
        }
        wheelModel.gameObject.SetActive(false);
        body.centerOfMass = new Vector3(0, 0.05f, 0.1f);
        controller.Initialize(body);
        root.AddComponent<CarAudio>();
        return controller;
    }

    static Dictionary<string, Material> CreateMaterials()
    {
        var glass = new Material(Resources.Load<Material>("BaseGlass")) { color = new Color(0.3f, 0.38f, 0.37f, 0.16f) };
        return new Dictionary<string, Material>
        {
            ["paint"] = Surface(0.008f, 0.035f, 0.13f, 0.86f, 0.35f),
            ["paint_roof"] = Surface(0.74f, 0.70f, 0.60f, 0.8f, 0.05f),
            ["chrome"] = Surface(0.75f, 0.76f, 0.78f, 0.88f, 1f),
            ["black"] = Surface(0.015f, 0.015f, 0.017f, 0.5f, 0f),
            ["rubber"] = Surface(0.022f, 0.022f, 0.024f, 0.15f, 0f),
            ["steel"] = Surface(0.38f, 0.39f, 0.41f, 0.65f, 0.8f),
            ["dash"] = Surface(0.035f, 0.033f, 0.032f, 0.35f, 0f),
            ["seat"] = Surface(0.16f, 0.055f, 0.025f, 0.4f, 0f),
            ["headliner"] = Surface(0.55f, 0.52f, 0.45f, 0.1f, 0f),
            ["plate"] = Surface(0.8f, 0.8f, 0.8f, 0.5f, 0f),
            ["glass"] = glass,
            ["dial"] = Shapes.Emissive(new Color(0.9f, 0.9f, 0.85f), new Color(0.45f, 0.45f, 0.38f)),
            ["needle"] = Shapes.Emissive(new Color(0.9f, 0.3f, 0.1f), new Color(0.7f, 0.1f, 0.02f)),
            ["lamp_head"] = Shapes.Emissive(new Color(0.93f, 0.94f, 0.93f), new Color(0.35f, 0.35f, 0.32f)),
            ["lamp_brake"] = Shapes.Emissive(new Color(0.7f, 0.05f, 0.05f), Color.black),
            ["lamp_left"] = Shapes.Emissive(new Color(0.88f, 0.5f, 0.06f), Color.black),
            ["lamp_right"] = Shapes.Emissive(new Color(0.88f, 0.5f, 0.06f), Color.black)
        };
    }

    // Takes the linear color values used in Blender.
    static Material Surface(float red, float green, float blue, float smoothness, float metallic)
    {
        return Shapes.Lit(new Color(red, green, blue).gamma, smoothness, metallic);
    }

    // The mount leans the column; the controller only turns the pivot inside it.
    static Transform MountSteeringWheel(Transform car, Transform wheelModel)
    {
        Transform mount = new GameObject("Steering column").transform;
        mount.SetParent(car, false);
        mount.position = wheelModel.position;
        Transform pivot = new GameObject("Steering wheel").transform;
        pivot.SetParent(mount, false);
        wheelModel.SetParent(pivot, true);
        mount.localRotation = Quaternion.Euler(42f, 0, 0);
        return pivot;
    }

    static Light CreateHeadlight(Transform car, int side)
    {
        var lamp = new GameObject("Headlight").AddComponent<Light>();
        lamp.transform.SetParent(car, false);
        lamp.transform.localPosition = new Vector3(side * 0.6f, 0.39f, 2.56f);
        lamp.transform.localRotation = Quaternion.Euler(5f, 0, 0);
        lamp.type = LightType.Spot;
        lamp.range = 45f;
        lamp.spotAngle = 65f;
        lamp.intensity = 60f;
        lamp.enabled = false;
        return lamp;
    }

    static void CreateWheel(CarController controller, int index, Vector3 position, Transform wheelModel)
    {
        var holder = new GameObject("Wheel collider");
        holder.transform.SetParent(controller.transform, false);
        holder.transform.localPosition = position;
        var wheel = holder.AddComponent<WheelCollider>();
        wheel.radius = WheelRadius;
        wheel.mass = 18f;
        wheel.suspensionDistance = SuspensionTravel;
        wheel.forceAppPointDistance = 0.1f;
        wheel.suspensionSpring = new JointSpring { spring = 45000f, damper = 4900f, targetPosition = 0.5f };
        controller.wheels[index] = wheel;

        Transform visual = new GameObject("Wheel").transform;
        visual.SetParent(controller.transform, false);
        Transform copy = Object.Instantiate(wheelModel.gameObject, wheelModel.parent).transform;
        copy.SetParent(visual, true);
        copy.localPosition = Vector3.zero;
        // The hubcap faces right in the model, so the left wheels are turned around.
        if (position.x < 0) copy.localRotation = Quaternion.Euler(0, 180f, 0) * copy.localRotation;
        controller.wheelVisuals[index] = visual;
    }
}
