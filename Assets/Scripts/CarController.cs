using UnityEngine;

/// Front-wheel-drive car with an engine, clutch and manual or automatic gearbox.
public class CarController : MonoBehaviour
{
    const float IdleRpm = 850f, MaxRpm = 6500f, StallRpm = 450f;
    const float FinalDrive = 3.9f, PeakTorque = 155f, SpeedLimit = 60f;
    static readonly float[] Ratios = { 3.6f, 2.05f, 1.35f, 0.98f, 0.78f };

    public static CarController Player { get; private set; }

    // Order: front left, front right, rear left, rear right.
    public WheelCollider[] wheels;
    public Transform[] wheelVisuals;
    public Transform steeringWheel;
    public Light[] headlights;
    public Material brakeLamp, leftLamp, rightLamp;

    public float Rpm { get; private set; }
    public float SpeedKmh { get; private set; }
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
    AudioSource engineSound;
    float throttle, brake, steer, shiftDelay, messageUntil, speedingTime;
    int indicator;
    Vector3 startPosition;

    static bool Blink => Mathf.Repeat(Time.time, 0.8f) < 0.4f;

    void Start()
    {
        Player = this;
        body = GetComponent<Rigidbody>();
        startPosition = transform.position;
        Rpm = IdleRpm;
        CreateEngineSound();
    }

    void Update()
    {
        ReadPedals();
        ReadSwitches();
        UpdateVisuals();
        CheckSpeed();
        if (Time.time > messageUntil) Message = "";
        engineSound.pitch = 0.5f + Rpm / 3000f;
        engineSound.volume = EngineOn ? 0.12f + 0.15f * throttle : 0f;
    }

    void ReadPedals()
    {
        float dt = Time.deltaTime;
        throttle = Mathf.MoveTowards(throttle, Held(KeyCode.W, KeyCode.UpArrow), 2.5f * dt);
        brake = Mathf.MoveTowards(brake, Held(KeyCode.S, KeyCode.DownArrow), 3.5f * dt);
        float turn = Held(KeyCode.D, KeyCode.RightArrow) - Held(KeyCode.A, KeyCode.LeftArrow);
        float steerLimit = Mathf.Lerp(1f, 0.25f, SpeedKmh / 110f);
        steer = Mathf.MoveTowards(steer, turn * steerLimit, 1.8f * dt);
        Handbrake = Input.GetKey(KeyCode.Space);

        // The pedal drops quickly and is released slowly, for a smooth start.
        bool pressed = Input.GetKey(KeyCode.LeftShift);
        ClutchPedal = Mathf.MoveTowards(ClutchPedal, pressed ? 1f : 0f, (pressed ? 6f : 0.8f) * dt);
    }

    static float Held(KeyCode first, KeyCode second) => Input.GetKey(first) || Input.GetKey(second) ? 1f : 0f;

    void ReadSwitches()
    {
        if (Input.GetKeyDown(KeyCode.E)) Shift(1);
        if (Input.GetKeyDown(KeyCode.Q)) Shift(-1);
        if (Input.GetKeyDown(KeyCode.Z)) indicator = indicator == -1 ? 0 : -1;
        if (Input.GetKeyDown(KeyCode.X)) indicator = indicator == 1 ? 0 : 1;
        if (Input.GetKeyDown(KeyCode.H))
            foreach (Light lamp in headlights) lamp.enabled = !lamp.enabled;
        if (Input.GetKeyDown(KeyCode.T))
        {
            Automatic = !Automatic;
            Show(Automatic ? "Автоматическая коробка" : "Механическая коробка");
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

    void FixedUpdate()
    {
        SpeedKmh = body.linearVelocity.magnitude * 3.6f;
        if (Automatic) ShiftAutomatically();

        float ratio = Gear == 0 ? 0f : Gear < 0 ? -3.4f : Ratios[Gear - 1];
        float wheelRpm = (wheels[0].rpm + wheels[1].rpm) / 2f;
        float drivenRpm = Mathf.Max(0f, wheelRpm * ratio * FinalDrive);
        float grip = Gear == 0 ? 0f : 1f - ClutchPedal;
        float freeRpm = EngineOn ? Mathf.Lerp(IdleRpm, MaxRpm * 0.75f, throttle) : 0f;

        // An automatic keeps the engine at idle, like a torque converter.
        float coupledRpm = Automatic && EngineOn ? Mathf.Max(drivenRpm, IdleRpm + throttle * 900f) : drivenRpm;
        Rpm = Mathf.Lerp(Rpm, Mathf.Lerp(freeRpm, coupledRpm, grip), 6f * Time.fixedDeltaTime);
        if (EngineOn && !Automatic && grip > 0.6f && Rpm < StallRpm)
        {
            EngineOn = false;
            Show("Двигатель заглох. Нажмите I");
        }

        float torque = 0f;
        if (EngineOn && Rpm < MaxRpm)
        {
            float curve = Mathf.Clamp01(1f - Mathf.Pow((Rpm - 3800f) / 5200f, 2f));
            float creep = drivenRpm < IdleRpm ? 0.12f : 0f;
            torque = PeakTorque * curve * Mathf.Max(throttle, creep);
        }
        if (throttle < 0.05f && drivenRpm > IdleRpm) torque = -25f * drivenRpm / MaxRpm;

        float wheelTorque = torque * ratio * FinalDrive * grip / 2f;
        for (int i = 0; i < wheels.Length; i++)
        {
            bool front = i < 2;
            wheels[i].motorTorque = front ? wheelTorque : 0f;
            wheels[i].brakeTorque = brake * (front ? 1900f : 1100f) + (!front && Handbrake ? 2500f : 0f) + 4f;
            wheels[i].steerAngle = front ? steer * 34f : 0f;
        }
        body.AddForce(-body.linearVelocity * body.linearVelocity.magnitude * 0.42f);
    }

    void ShiftAutomatically()
    {
        shiftDelay -= Time.fixedDeltaTime;
        if (Gear < 1 || shiftDelay > 0f) return;
        int previous = Gear;
        if (Rpm > Mathf.Lerp(2300f, 5400f, throttle) && Gear < Ratios.Length) Gear++;
        else if (Rpm < Mathf.Lerp(1300f, 2300f, throttle) && Gear > 1) Gear--;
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
        if (collision.relativeVelocity.magnitude > 3f && Mathf.Abs(collision.GetContact(0).normal.y) < 0.5f)
            AddPenalty("Столкновение", 5);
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

    void CreateEngineSound()
    {
        const int rate = 44100;
        var samples = new float[rate];
        for (int i = 0; i < rate; i++)
        {
            float phase = 2f * Mathf.PI * i / rate;
            samples[i] = 0.5f * Mathf.Sin(60f * phase) + 0.3f * Mathf.Sin(120f * phase) + 0.15f * Mathf.Sin(210f * phase);
        }
        AudioClip clip = AudioClip.Create("Engine", rate, 1, rate, false);
        clip.SetData(samples, 0);
        engineSound = gameObject.AddComponent<AudioSource>();
        engineSound.clip = clip;
        engineSound.loop = true;
        engineSound.Play();
    }
}
