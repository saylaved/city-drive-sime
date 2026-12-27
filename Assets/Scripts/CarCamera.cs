using UnityEngine;

/// Driver's seat view and chase view. C switches; hold the right mouse button to look around.
public class CarCamera : MonoBehaviour
{
    public CarController target;

    bool inside = true;
    float yaw, pitch;
    Camera view;

    void Start() => view = GetComponent<Camera>();

    void LateUpdate()
    {
        if (Input.GetKeyDown(KeyCode.C)) inside = !inside;
        if (Input.GetMouseButton(1))
        {
            yaw = Mathf.Clamp(yaw + Input.GetAxis("Mouse X") * 3f, -150f, 150f);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2f, -30f, 40f);
        }
        else
        {
            yaw = Mathf.Lerp(yaw, 0f, 6f * Time.deltaTime);
            pitch = Mathf.Lerp(pitch, 0f, 6f * Time.deltaTime);
        }

        Transform car = target.transform;
        if (inside)
        {
            view.fieldOfView = 70f;
            transform.position = car.TransformPoint(-0.36f, 0.93f, -0.27f);
            transform.rotation = car.rotation * Quaternion.Euler(pitch + 3f, yaw, 0f);
            return;
        }
        view.fieldOfView = 58f;
        Quaternion orbit = Quaternion.Euler(pitch + 12f, car.eulerAngles.y + yaw, 0f);
        Vector3 focus = car.position + Vector3.up * 1.1f;
        Vector3 wanted = focus - orbit * Vector3.forward * 6.5f;
        transform.position = Vector3.Lerp(transform.position, wanted, 1f - Mathf.Exp(-10f * Time.deltaTime));
        transform.LookAt(focus);
    }
}
