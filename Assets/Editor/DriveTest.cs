using System;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Drives the real car on a flat road before every build and stops the build if it does not move.
public static class DriveTest
{
    const float StepTime = 0.02f;

    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var ground = new GameObject("Ground").AddComponent<BoxCollider>();
        ground.size = new Vector3(100f, 1f, 2000f);
        ground.center = new Vector3(0, -0.5f, 0);
        CarController car = CarFactory.Create(new Vector3(0, 0.8f, 0));

        SimulationMode previousMode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        Physics.SyncTransforms();

        Simulate(car, 2f, 0f, 0f);
        float restHeight = car.transform.position.y;
        float restDrift = Mathf.Abs(car.transform.position.z);

        car.SelectDirection(true, false);
        Simulate(car, 8f, 1f, 0f);
        float distance = car.transform.position.z;
        float topSpeed = car.SpeedKmh;
        int topGear = car.Gear;

        Simulate(car, 6f, 0f, 1f);
        float stopSpeed = car.SpeedKmh;

        float beforeReverse = car.transform.position.z;
        car.SelectDirection(false, true);
        Simulate(car, 4f, 1f, 0f);
        float reversed = beforeReverse - car.transform.position.z;
        float tilt = Vector3.Angle(car.transform.up, Vector3.up);
        Physics.simulationMode = previousMode;

        string result = FormattableString.Invariant(
            $"height {restHeight:F2} m, drift {restDrift:F2} m, 8 s forward {distance:F1} m, {topSpeed:F0} km/h, gear {topGear}, after braking {stopSpeed:F1} km/h, reverse {reversed:F1} m, tilt {tilt:F0} deg");
        bool passed = distance > 30f && topSpeed > 35f && stopSpeed < 3f && reversed > 3f && tilt < 10f
                      && restHeight > 0.1f && restHeight < 0.4f;
        Debug.Log($"::{(passed ? "notice" : "error")} title=Drive test::{result}");
        if (!passed) throw new Exception("Drive test failed: " + result);
    }

    static void Simulate(CarController car, float seconds, float gas, float braking)
    {
        for (float time = 0f; time < seconds; time += StepTime)
        {
            car.SetPedals(gas, braking, StepTime);
            car.Step(StepTime);
            Physics.Simulate(StepTime);
        }
    }
}
