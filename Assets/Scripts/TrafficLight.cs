using UnityEngine;

/// One signal facing one approach; also detects the player crossing on red.
public class TrafficLight : MonoBehaviour
{
    const float Green = 12f, Yellow = 3f, AllRed = 2f;
    const float Phase = Green + Yellow + AllRed;
    // Distance from the edge of the crossing road to the stop line and to the pole.
    const float StopLine = 10.8f, PoleDistance = 10f;

    Vector3 center, direction, right;
    float offset, previousAlong, entryLine, laneEdge;
    Material redLamp, yellowLamp, greenLamp;

    public void Setup(Vector3 crossing, Vector3 travelDirection, float timeOffset, float roadHalf, float crossingHalf)
    {
        entryLine = -crossingHalf - StopLine + 2f;
        laneEdge = roadHalf;
        center = crossing;
        direction = travelDirection;
        right = Vector3.Cross(Vector3.up, direction);
        offset = timeOffset + (Mathf.Abs(direction.x) > 0.5f ? Phase : 0f);

        // The pole stands on the right; its lamps face approaching drivers.
        transform.position = center - direction * (crossingHalf + PoleDistance) + right * (roadHalf + 0.9f);
        transform.rotation = Quaternion.LookRotation(-direction);
        Material metal = Shapes.Lit(new Color(0.12f, 0.13f, 0.14f));
        Shapes.Make(PrimitiveType.Cylinder, transform, new Vector3(0, 1.7f, 0), new Vector3(0.14f, 1.7f, 0.14f), metal, true);
        Shapes.Make(PrimitiveType.Cube, transform, new Vector3(0, 3.7f, 0), new Vector3(0.45f, 1.3f, 0.3f), metal);
        redLamp = Lamp(4.1f);
        yellowLamp = Lamp(3.7f);
        greenLamp = Lamp(3.3f);
    }

    Material Lamp(float height)
    {
        Material material = Shapes.Emissive(Color.black, Color.black);
        Shapes.Make(PrimitiveType.Sphere, transform, new Vector3(0, height, 0.14f), new Vector3(0.3f, 0.3f, 0.15f), material);
        return material;
    }

    void Update()
    {
        float time = Mathf.Repeat(Time.time + offset, 2 * Phase);
        bool green = time < Green;
        bool yellow = (time >= Green && time < Green + Yellow) || time > 2 * Phase - 1.5f;
        bool red = time >= Green + Yellow;
        redLamp.SetColor("_EmissionColor", red ? new Color(4f, 0.15f, 0.1f) : Color.black);
        yellowLamp.SetColor("_EmissionColor", yellow ? new Color(3.5f, 2f, 0.1f) : Color.black);
        greenLamp.SetColor("_EmissionColor", green ? new Color(0.1f, 3.5f, 0.8f) : Color.black);

        CarController car = CarController.Player;
        if (car == null) return;
        Vector3 relative = car.transform.position - center;
        float along = Vector3.Dot(relative, direction);
        float across = Vector3.Dot(relative, right);
        bool crossed = previousAlong < entryLine && along >= entryLine && along < 0f;
        if (red && crossed && across > 0f && across < laneEdge) car.AddPenalty("Проезд на красный свет", 5);
        previousAlong = along;
    }
}
