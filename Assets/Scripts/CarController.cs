using System;
using UnityEngine;

/// Rear-wheel-drive car with a V8, clutch and four-speed manual or automatic gearbox.
public class CarController : MonoBehaviour
{
    const float IdleRpm = 850f, MaxRpm = 5800f, StallRpm = 450f;
    const float FinalDrive = 3.36f, PeakTorque = 400f, SpeedLimit = 60f;
    // Wheel slip at which a careful driver would start to ease off the throttle.
    const float SlipLimit = 0.35f;
    static readonly float[] Ratios = { 2.52f, 1.88f, 1.46f, 1f };

    public static CarController Player { get; private set; }

    // Order: front left, front right, rear left, rear right.
    public WheelCollider[] wheels;
    public Transform[] wheelVisuals;
    public Transform steeringWheel;
    public Light[] headlights;
    public Material brakeLamp, leftLamp, rightLamp;

    public event Action<float> Hit;

    public float Rpm { get; private set; } = IdleRpm;
    public float SpeedKmh { get; private set; }
    public float Skid { get; private set; }
    public float Throttle { get; private set; }
    public int Gear { get; private set; }
    public bool Automatic { get; private set; } = true;
    public bool EngineOn { get; private set; } = true;
    public bool Handbrake { get; private set; }
    public float ClutchPedal { get; private set; }
    public int PenaltyPoints { get; private set; }
    public string Message { get; private set; } = "";
    public bool LeftOn => indicator == -1 && Blink;
    public bool RightOn => indicator == 1 && Blink;

    Rigidbody body;
    float brake, steer, shiftDelay, messageUntil, speedingTime;
    int indicator;
    Vector3 startPosition;

    static bool Blink => Mathf.Repeat(Time.time, 0.8f) < 0.4f;

    /// Called by the factory once the wheels and lamps are assigned.
    public void Initialize(Rigidbody carBody)
    {
        body = carBody;
        // A sleeping body would ignore the first press of the throttle.
        body.sleepThreshold = 0f;
        startPosition = transform.position;
        Player = this;
    }

    void Update()
    {
        ReadPedals();
        ReadSwitches();
        UpdateVisuals();
        CheckSpeed();
        if (Time.time > messageUntil) Message = "";
    }

    void FixedUpdate() => Step(Time.fixedDeltaTime);

    void ReadPedals()
    {
        float dt = Time.deltaTime;
        float forward = Held(KeyCode.W, KeyCode.UpArrow);
        float back = Held(KeyCode.S, KeyCode.DownArrow);
        bool backPressed = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
        if (Automatic) SelectDirection(forward > 0f, backPressed);

        // In reverse the automatic swaps the pedals, so S keeps moving the car back.
        bool reverse = Automatic && Gear < 0;
        SetPedals(reverse ? back : forward, reverse ? forward : back, dt);

        float turn = Held(KeyCode.D, KeyCode.RightArrow) - Held(KeyCode.A, KeyCode.LeftArrow);
        float steerLimit = Mathf.Lerp(1f, 0.25f, SpeedKmh / 110f);
        steer = Mathf.MoveTowards(steer, turn * steerLimit, 1.8f * dt);
        Handbrake = Input.GetKey(KeyCode.Space);

        // The pedal drops quickly and is released slowly, for a smooth start.
        bool pressed = Input.GetKey(KeyCode.LeftShift);
        ClutchPedal = Mathf.MoveTowards(ClutchPedal, pressed ? 1f : 0f, (pressed ? 6f : 0.8f) * dt);
    }

    static float Held(KeyCode first, KeyCode second) => Input.GetKey(first) || Input.GetKey(second) ? 1f : 0f;

    /// Lets the automatic pick D or R by itself when the car is standing.
    public void SelectDirection(bool forward, bool backward)
    {
        if (SpeedKmh > 3f || !(forward || backward)) return;
        EngineOn = true;
        if (forward && Gear < 1) Gear = 1;
        else if (backward && Gear != -1) Gear = -1;
    }

    public void SetPedals(float gas, float braking, float dt)
    {
        Throttle = Mathf.MoveTowards(Throttle, gas, 2.5f * dt);
        brake = Mathf.MoveTowards(brake, braking, 3.5f * dt);
    }

    void ReadSwitches()
    {
        if (Input.GetKeyDown(KeyCode.E)) Shift(1);
        if (Input.GetKeyDown(KeyCode.Q)) Shift(-1);
        if (Input.GetKeyDown(KeyCode.Z)) indicator = indicator == -1 ? 0 : -1;
        if (Input.GetKeyDown(KeyCode.X)) indicator = indicator == 1 ? 0 : 1;
        if (Input.GetKeyDown(KeyCode.H)) SetHeadlights(!headlights[0].enabled);
        if (Input.GetKeyDown(KeyCode.T))
        {
            Automatic = !Automatic;
            Gear = 0;
            Show(Automatic ? "Автоматическая коробка" : "Механика: Shift, затем E и плавно газ");
        }
        if (Input.GetKeyDown(KeyCode.I))
        {
            EngineOn = !EngineOn;
            if (EngineOn) Rpm = IdleRpm;
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(startPosition, Quaternion.identity);
            Gear = 0;
        }
    }

    public void SetHeadlights(bool on)
    {
        foreach (Light lamp in headlights) lamp.enabled = on;
    }

    void Shift(int step)
    {
        if (!Automatic && ClutchPedal < 0.6f)
        {
            Show("Выжмите сцепление (левый Shift)");
            return;
        }
        // In automatic mode Q and E move the selector between R, N and D.
        int target = Automatic ? Mathf.Clamp(Mathf.Clamp(Gear, -1, 1) + step, -1, 1)
                               : Mathf.Clamp(Gear + step, -1, Ratios.Length);
        if (target == -1 && SpeedKmh > 5f)
        {
            Show("Сначала остановитесь");
            return;
        }
        Gear = target;
    }

    /// One physics step; the drive test calls it directly.
    public void Step(float dt)
    {
        SpeedKmh = body.linearVelocity.magnitude * 3.6f;
        if (Automatic) ShiftAutomatically(dt);

        float ratio = Gear == 0 ? 0f : Gear < 0 ? -2.6f : Ratios[Gear - 1];
        float wheelRpm = (wheels[2].rpm + wheels[3].rpm) / 2f;
        float drivenRpm = Mathf.Max(0f, wheelRpm * ratio * FinalDrive);
        float grip = Gear == 0 ? 0f : Automatic ? 1f : 1f - ClutchPedal;
        float freeRpm = EngineOn ? Mathf.Lerp(IdleRpm, MaxRpm * 0.75f, Throttle) : 0f;

        // An automatic keeps the engine at idle, like a torque converter.
        float coupledRpm = Automatic && EngineOn ? Mathf.Max(drivenRpm, IdleRpm + Throttle * 900f) : drivenRpm;
        Rpm = Mathf.Lerp(Rpm, Mathf.Lerp(freeRpm, coupledRpm, grip), 6f * dt);
        if (EngineOn && !Automatic && grip > 0.6f && Rpm < StallRpm)
        {
            EngineOn = false;
            Show("Двигатель заглох. Нажмите I");
        }

        float torque = 0f;
        if (EngineOn && Rpm < MaxRpm)
        {
            float curve = Mathf.Clamp01(1f - Mathf.Pow((Rpm - 3200f) / 4600f, 2f));
            float creep = drivenRpm < IdleRpm ? 0.12f : 0f;
            torque = PeakTorque * curve * Mathf.Max(Throttle, creep);
        }
        if (Throttle < 0.05f && drivenRpm > IdleRpm) torque = -25f * drivenRpm / MaxRpm;

        float wheelTorque = torque * ratio * FinalDrive * grip / 2f;
        float slip = 0f;
        for (int i = 0; i < wheels.Length; i++)
        {
            bool front = i < 2;
            bool grounded = wheels[i].GetGroundHit(out WheelHit ground);
            // Keys have no half-throttle, so excess torque fades as the wheel starts to spin.
            float traction = Mathf.Clamp(SlipLimit / Mathf.Max(Mathf.Abs(ground.forwardSlip), 0.01f), 0.25f, 1f);
            wheels[i].motorTorque = front ? 0f : wheelTorque * traction;
            wheels[i].brakeTorque = brake * (front ? 2700f : 1500f) + (!front && Handbrake ? 3500f : 0f);
            wheels[i].steerAngle = front ? steer * 34f : 0f;
            if (grounded)
                slip = Mathf.Max(slip, Mathf.Abs(ground.forwardSlip) - 0.45f, Mathf.Abs(ground.sidewaysSlip) - 0.25f);
        }
        Skid = SpeedKmh > 5f ? Mathf.Clamp01(slip * 3f) : 0f;
        body.AddForce(-body.linearVelocity * (body.linearVelocity.magnitude * 0.42f + 6f));
    }

    void ShiftAutomatically(float dt)
    {
        shiftDelay -= dt;
        if (Gear < 1 || shiftDelay > 0f) return;
        int previous = Gear;
        if (Rpm > Mathf.Lerp(2000f, 4900f, Throttle) && Gear < Ratios.Length) Gear++;
        else if (Rpm < Mathf.Lerp(1200f, 2200f, Throttle) && Gear > 1) Gear--;
        if (Gear != previous) shiftDelay = 0.9f;
    }

    void UpdateVisuals()
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            wheels[i].GetWorldPose(out Vector3 position, out Quaternion rotation);
            wheelVisuals[i].SetPositionAndRotation(position, rotation);
        }
        steeringWheel.localRotation = Quaternion.Euler(-20f, 0f, -steer * 400f);
        Color amber = new Color(4f, 1.6f, 0f);
        leftLamp.SetColor("_EmissionColor", LeftOn ? amber : Color.black);
        rightLamp.SetColor("_EmissionColor", RightOn ? amber : Color.black);
        brakeLamp.SetColor("_EmissionColor", new Color(brake > 0.05f ? 4f : 0.3f, 0f, 0f));
    }

    void CheckSpeed()
    {
        speedingTime = SpeedKmh > SpeedLimit + 5f ? speedingTime + Time.deltaTime : 0f;
        if (speedingTime < 3f) return;
        AddPenalty("Превышение скорости", 3);
        speedingTime = -7f;
    }

    void OnCollisionEnter(Collision collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < 1.5f || Mathf.Abs(collision.GetContact(0).normal.y) > 0.5f) return;
        Hit?.Invoke(speed);
        if (speed > 3f) AddPenalty("Столкновение", 5);
    }

    public void AddPenalty(string reason, int points)
    {
        PenaltyPoints += points;
        Show($"{reason}: +{points}");
    }

    void Show(string text)
    {
        Message = text;
        messageUntil = Time.time + 4f;
    }
}
