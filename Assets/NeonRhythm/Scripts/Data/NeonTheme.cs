using System;
using UnityEngine;

namespace NeonRhythm
{
    [Serializable]
    public struct NeonTheme
    {
        public string themeName;
        public Color primaryColor;
        public Color secondaryColor;
        public Color fogColor;
        [Range(0f, 1f)] public float gridOpacity;
        public Color beamLeftColor;
        public Color beamCenterColor;
        public Color beamRightColor;

        public static NeonTheme[] CreateDefaultThemes()
        {
            return new NeonTheme[]
            {
                new NeonTheme
                {
                    themeName = "Neon Emerald",
                    primaryColor = new Color(0.15f, 1.0f, 0.45f, 1f),
                    secondaryColor = new Color(0.55f, 1.0f, 0.25f, 1f),
                    fogColor = new Color(0.02f, 0.10f, 0.05f, 1f),
                    gridOpacity = 0.0f,
                    beamLeftColor = new Color(1.0f, 0.90f, 0.15f, 1f),
                    beamCenterColor = new Color(0.25f, 1.0f, 0.45f, 1f),
                    beamRightColor = new Color(0.15f, 0.88f, 1.0f, 1f)
                },
                new NeonTheme
                {
                    themeName = "Electric Cyan",
                    primaryColor = new Color(0.10f, 0.85f, 1.0f, 1f),
                    secondaryColor = new Color(0.25f, 0.48f, 1.0f, 1f),
                    fogColor = new Color(0.02f, 0.06f, 0.16f, 1f),
                    gridOpacity = 1.0f,
                    beamLeftColor = new Color(0.20f, 0.70f, 1.0f, 1f),
                    beamCenterColor = new Color(0.45f, 1.0f, 0.95f, 1f),
                    beamRightColor = new Color(0.35f, 0.40f, 1.0f, 1f)
                },
                new NeonTheme
                {
                    themeName = "Neon Violet",
                    primaryColor = new Color(0.88f, 0.22f, 1.0f, 1f),
                    secondaryColor = new Color(1.0f, 0.30f, 0.70f, 1f),
                    fogColor = new Color(0.09f, 0.02f, 0.14f, 1f),
                    gridOpacity = 0.35f,
                    beamLeftColor = new Color(0.75f, 0.20f, 1.0f, 1f),
                    beamCenterColor = new Color(1.0f, 0.35f, 0.85f, 1f),
                    beamRightColor = new Color(0.30f, 0.85f, 1.0f, 1f)
                },
                new NeonTheme
                {
                    themeName = "Solar Cyan",
                    primaryColor = new Color(0.15f, 0.95f, 0.88f, 1f),
                    secondaryColor = new Color(1.0f, 0.85f, 0.22f, 1f),
                    fogColor = new Color(0.02f, 0.09f, 0.13f, 1f),
                    gridOpacity = 1.0f,
                    beamLeftColor = new Color(1.0f, 0.85f, 0.20f, 1f),
                    beamCenterColor = new Color(0.20f, 1.0f, 0.65f, 1f),
                    beamRightColor = new Color(0.15f, 0.85f, 1.0f, 1f)
                },
                new NeonTheme
                {
                    themeName = "Indigo Pulse",
                    primaryColor = new Color(0.45f, 0.42f, 1.0f, 1f),
                    secondaryColor = new Color(1.0f, 0.28f, 0.65f, 1f),
                    fogColor = new Color(0.04f, 0.03f, 0.14f, 1f),
                    gridOpacity = 0.6f,
                    beamLeftColor = new Color(0.45f, 0.35f, 1.0f, 1f),
                    beamCenterColor = new Color(1.0f, 0.35f, 0.75f, 1f),
                    beamRightColor = new Color(0.25f, 0.90f, 1.0f, 1f)
                },
                new NeonTheme
                {
                    themeName = "Cyber Hyper",
                    primaryColor = new Color(1.0f, 0.24f, 0.66f, 1f),
                    secondaryColor = new Color(0.15f, 0.95f, 1.0f, 1f),
                    fogColor = new Color(0.11f, 0.02f, 0.10f, 1f),
                    gridOpacity = 1.0f,
                    beamLeftColor = new Color(1.0f, 0.25f, 0.65f, 1f),
                    beamCenterColor = new Color(1.0f, 0.85f, 0.30f, 1f),
                    beamRightColor = new Color(0.18f, 0.95f, 1.0f, 1f)
                }
            };
        }
    }
}
