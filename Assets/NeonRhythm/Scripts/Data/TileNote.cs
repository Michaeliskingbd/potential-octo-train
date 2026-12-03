using System;
using UnityEngine;

namespace NeonRhythm
{
    [Serializable]
    public struct TileNote
    {
        public float time;
        [Range(-1f, 1f)] public float laneX;
        public TileType tileType;
        public int themeIndex;
        public float arcHeightMultiplier;
    }
}
