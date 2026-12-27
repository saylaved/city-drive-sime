using UnityEngine;

/// Plays the recorded sounds according to the state of the car.
public class CarAudio : MonoBehaviour
{
    const float IdleLoopRpm = 850f, DriveLoopRpm = 3000f;

    CarController car;
    AudioSource idle, drive, road, skid, shots;
    AudioClip start, shift, brakeOn, brakeOff, tickOn, tickOff, horn, crash;
    bool engineWasOn, handbrakeWasOn, indicatorWasOn;
    int previousGear;
    float engineBlend;

    void Start()
    {
        car = GetComponent<CarController>();
        idle = Loop("engine_idle");
        drive = Loop("engine_drive");
        road = Loop("road");
        skid = Loop("skid");
        shots = gameObject.AddComponent<AudioSource>();
        start = Clip("engine_start");
        shift = Clip("shift");
        brakeOn = Clip("handbrake_on");
        brakeOff = Clip("handbrake_off");
        tickOn = Clip("indicator_on");
        tickOff = Clip("indicator_off");
        horn = Clip("horn");
        crash = Clip("crash");
        car.Hit += speed => shots.PlayOneShot(crash, Mathf.Clamp01(speed / 12f));
    }

    static AudioClip Clip(string name) => Resources.Load<AudioClip>("Audio/" + name);

    AudioSource Loop(string name)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = Clip(name);
        source.loop = true;
        source.volume = 0f;
        source.Play();
        return source;
    }

    void Update()
    {
        if (car.EngineOn && !engineWasOn) shots.PlayOneShot(start, 0.6f);
        if (car.Gear != previousGear) shots.PlayOneShot(shift, car.Automatic ? 0.2f : 0.5f);
        if (car.Handbrake != handbrakeWasOn) shots.PlayOneShot(car.Handbrake ? brakeOn : brakeOff, 0.6f);
        bool indicatorOn = car.LeftOn || car.RightOn;
        if (indicatorOn != indicatorWasOn) shots.PlayOneShot(indicatorOn ? tickOn : tickOff, 0.35f);
        if (Input.GetKeyDown(KeyCode.G)) shots.PlayOneShot(horn, 0.8f);
        engineWasOn = car.EngineOn;
        previousGear = car.Gear;
        handbrakeWasOn = car.Handbrake;
        indicatorWasOn = indicatorOn;

        // The idle recording gives way to the driving one as the revs rise.
        engineBlend = Mathf.MoveTowards(engineBlend, car.EngineOn ? 1f : 0f, 1.5f * Time.deltaTime);
        float mix = Mathf.InverseLerp(1100f, 2100f, car.Rpm);
        idle.volume = engineBlend * 0.55f * Mathf.Cos(mix * Mathf.PI / 2f);
        idle.pitch = Mathf.Clamp(car.Rpm / IdleLoopRpm, 0.7f, 2.2f);
        drive.volume = engineBlend * Mathf.Sin(mix * Mathf.PI / 2f) * Mathf.Lerp(0.3f, 0.7f, car.Throttle);
        drive.pitch = Mathf.Clamp(car.Rpm / DriveLoopRpm, 0.5f, 1.9f);

        float speed = Mathf.Clamp01(car.SpeedKmh / 100f);
        road.volume = 0.55f * speed;
        road.pitch = 0.75f + 0.45f * speed;
        skid.volume = Mathf.MoveTowards(skid.volume, 0.6f * car.Skid, 4f * Time.deltaTime);
    }
}
