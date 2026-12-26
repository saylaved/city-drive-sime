using UnityEngine;

/// Speed, engine, gear, penalties and the controls list.
public class Hud : MonoBehaviour
{
    const string Controls =
        "ЗАРЕЧЬЕ\n\nW / S  газ / тормоз\nA / D  руль\nE / Q  передача выше / ниже\n" +
        "Shift  сцепление\nПробел  ручник\nT  автомат / механика\nI  двигатель\n" +
        "Z / X  поворотники\nH  фары\nC  камера\nN  день / ночь\nR  вернуться на старт\nF1  скрыть подсказку";

    public CarController car;
    bool showControls = true;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) showControls = !showControls;
    }

    void OnGUI()
    {
        float scale = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;
        var text = new GUIStyle(GUI.skin.label) { fontSize = 24, richText = true };
        var large = new GUIStyle(text) { fontSize = 52, alignment = TextAnchor.MiddleCenter };

        GUI.Box(new Rect(width / 2 - 260, 920, 520, 135), "");
        GUI.Label(new Rect(width / 2 - 250, 925, 200, 80), $"{car.SpeedKmh:0}", large);
        GUI.Label(new Rect(width / 2 - 185, 1000, 120, 40), "км/ч", text);
        GUI.Label(new Rect(width / 2 - 50, 925, 100, 80), GearName(), large);
        GUI.Label(new Rect(width / 2 + 70, 935, 180, 40), $"{car.Rpm:0} об/мин", text);
        GUI.Label(new Rect(width / 2 + 70, 970, 180, 40), $"Штраф: {car.PenaltyPoints}", text);
        string state = !car.EngineOn ? "Двигатель выкл." : car.Handbrake ? "Ручник" : car.Automatic ? "Автомат" : "Механика";
        GUI.Label(new Rect(width / 2 + 70, 1005, 180, 40), state, text);
        if (car.LeftOn) GUI.Label(new Rect(width / 2 - 330, 950, 60, 70), "<color=#ffb020><</color>", large);
        if (car.RightOn) GUI.Label(new Rect(width / 2 + 270, 950, 60, 70), "<color=#ffb020>></color>", large);
        if (car.Message != "") GUI.Label(new Rect(width / 2 - 600, 120, 1200, 80), car.Message, large);

        if (!showControls) return;
        GUI.Box(new Rect(20, 20, 400, 510), "");
        GUI.Label(new Rect(40, 30, 370, 490), Controls, text);
    }

    string GearName()
    {
        if (car.Gear < 0) return "R";
        if (car.Gear == 0) return "N";
        return car.Automatic ? $"D{car.Gear}" : car.Gear.ToString();
    }
}
