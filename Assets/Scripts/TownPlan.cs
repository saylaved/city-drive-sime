using System;
using UnityEngine;

/// Street plan written by blender/build_map.py together with the model.
[Serializable]
public class TownPlan
{
    public float[] lines;
    public float avenueX, avenueY, streetWidth, avenueWidth, median, riverLow, riverHigh, roundaboutRadius;

    public static TownPlan Load() => JsonUtility.FromJson<TownPlan>(Resources.Load<TextAsset>("map").text);

    /// Half the width of a road; vertical roads run along Z.
    public float HalfWidth(float line, bool vertical)
    {
        bool avenue = Mathf.Approximately(line, vertical ? avenueX : avenueY);
        return (avenue ? avenueWidth : streetWidth) / 2f;
    }

    public bool IsRoundabout(float x, float z) => Mathf.Approximately(x, avenueX) && Mathf.Approximately(z, avenueY);
}
