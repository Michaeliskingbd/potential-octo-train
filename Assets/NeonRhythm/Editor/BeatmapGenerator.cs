using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NeonRhythm.Editor
{
    public static class BeatmapGenerator
    {
        private struct SectionTransition
        {
            public float time;
            public int themeIndex;
        }

        // Exact k % 3 == 2 downbeat transitions for Dandelions (117 BPM, 0.4402s phase)
        private static readonly SectionTransition[] DandelionsSections =
        {
            new SectionTransition { time = 24.543f, themeIndex = 1 },  // Verse 1 drums enter -> Electric Cyan + Grid
            new SectionTransition { time = 49.158f, themeIndex = 3 },  // Chorus 1 -> Solar Cyan + Grid
            new SectionTransition { time = 86.081f, themeIndex = 2 },  // Verse 2 -> Neon Violet
            new SectionTransition { time = 123.004f, themeIndex = 1 }, // Chorus 2 -> Electric Cyan + Grid
            new SectionTransition { time = 159.927f, themeIndex = 4 }, // Bridge -> Indigo Pulse
            new SectionTransition { time = 173.774f, themeIndex = 5 }, // Final Chorus -> Cyber Hyper + Grid
            new SectionTransition { time = 210.697f, themeIndex = 0 }  // Piano Outro -> Neon Emerald
        };

        public static SongChartData GenerateChart(
            string assetPath,
            AudioClip clip,
            string songId,
            string title,
            string artist,
            float bpm,
            float forwardSpeed,
            float trackHalfWidth,
            float? beatOffsetOverride = null)
        {
            SongChartData chart = AssetDatabase.LoadAssetAtPath<SongChartData>(assetPath);
            if (chart == null)
            {
                chart = ScriptableObject.CreateInstance<SongChartData>();
                AssetDatabase.CreateAsset(chart, assetPath);
            }

            chart.songId = songId;
            chart.songTitle = title;
            chart.artist = artist;
            chart.audioClip = clip;
            chart.bpm = bpm;
            chart.forwardSpeed = forwardSpeed;
            chart.trackHalfWidth = trackHalfWidth;
            chart.themes = new List<NeonTheme>(NeonTheme.CreateDefaultThemes());

            float beatOffset = beatOffsetOverride.HasValue ? beatOffsetOverride.Value : 0.4402f;
            float[] frameEnergies = null;
            float[] onsetFlux = null;
            float frameRate = 86.0f;

            if (clip != null)
            {
                float detectedOffset;
                frameEnergies = ExtractEnergyEnvelope(clip, frameRate, out detectedOffset, bpm, out onsetFlux);
                if (!beatOffsetOverride.HasValue)
                {
                    beatOffset = detectedOffset;
                }
            }

            chart.firstBeatOffset = beatOffset;
            chart.notes = BuildNotesFromAudio(
                songId,
                clip != null ? clip.length : 228.8f,
                bpm,
                beatOffset,
                frameEnergies,
                onsetFlux,
                frameRate);

            EditorUtility.SetDirty(chart);
            AssetDatabase.SaveAssets();
            return chart;
        }

        private static float[] ExtractEnergyEnvelope(
            AudioClip clip,
            float targetFrameRate,
            out float bestOffset,
            float bpm,
            out float[] onsetFlux)
        {
            bestOffset = 0.25f;
            onsetFlux = null;
            int totalSamples = clip.samples;
            int channels = clip.channels;
            int sampleRate = clip.frequency;
            if (totalSamples <= 0 || sampleRate <= 0)
            {
                return null;
            }

            float[] samples = new float[totalSamples * channels];
            if (!clip.GetData(samples, 0))
            {
                Debug.LogWarning("BeatmapGenerator: Could not read PCM samples from clip; ensure DecompressOnLoad is enabled.");
                return null;
            }

            int hopSize = Mathf.Max(256, Mathf.RoundToInt(sampleRate / targetFrameRate));
            int frameCount = totalSamples / hopSize;
            float[] energy = new float[frameCount];
            float[] hpEnergy = new float[frameCount];
            onsetFlux = new float[frameCount];

            float maxEnergy = 0.0001f;
            float maxHp = 0.0001f;
            float prevMono = 0f;

            for (int f = 0; f < frameCount; f++)
            {
                int startSample = f * hopSize;
                float sumSq = 0f;
                float hpSumSq = 0f;
                for (int s = 0; s < hopSize; s++)
                {
                    int idx = (startSample + s) * channels;
                    float mono = 0f;
                    for (int c = 0; c < channels; c++)
                    {
                        mono += samples[idx + c];
                    }

                    mono /= channels;
                    float hp = mono - 0.85f * prevMono;
                    prevMono = mono;

                    sumSq += mono * mono;
                    hpSumSq += hp * hp;
                }

                float rms = Mathf.Sqrt(sumSq / hopSize);
                float hpRms = Mathf.Sqrt(hpSumSq / hopSize);
                energy[f] = rms;
                hpEnergy[f] = hpRms;
                if (rms > maxEnergy) maxEnergy = rms;
                if (hpRms > maxHp) maxHp = hpRms;
            }

            float maxFlux = 0.0001f;
            for (int f = 0; f < frameCount; f++)
            {
                energy[f] /= maxEnergy;
                hpEnergy[f] /= maxHp;
                float flux = f > 0 ? Mathf.Max(0f, hpEnergy[f] - hpEnergy[f - 1]) : 0f;
                onsetFlux[f] = flux;
                if (flux > maxFlux) maxFlux = flux;
            }

            for (int f = 0; f < frameCount; f++)
            {
                onsetFlux[f] /= maxFlux;
            }

            // Fine 60-bin beat phase sweep across the whole song (5s..210s)
            float beatDur = 60f / Mathf.Max(40f, bpm);
            float scanStart = Mathf.Min(5.0f, clip.length * 0.1f);
            float scanEnd = Mathf.Min(210.0f, clip.length - 1.0f);
            float bestScore = -1f;

            for (int step = 0; step < 60; step++)
            {
                float candidateOffset = (step / 60f) * beatDur;
                float score = 0f;
                int kStart = Mathf.CeilToInt((scanStart - candidateOffset) / beatDur);
                for (int k = kStart; ; k++)
                {
                    float t = candidateOffset + k * beatDur;
                    if (t >= scanEnd) break;
                    int fIdx = Mathf.Clamp(Mathf.RoundToInt(t * targetFrameRate), 1, frameCount - 1);
                    float localFlux = Mathf.Max(onsetFlux[fIdx], onsetFlux[fIdx - 1]);
                    score += localFlux * 1.6f + energy[fIdx] * 0.25f;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestOffset = candidateOffset;
                }
            }

            return energy;
        }

        private static List<TileNote> BuildNotesFromAudio(
            string songId,
            float duration,
            float bpm,
            float offset,
            float[] energy,
            float[] onsetFlux,
            float frameRate)
        {
            List<TileNote> notes = new List<TileNote>();
            float beatDur = 60f / Mathf.Max(40f, bpm);
            float lastTime = Mathf.Max(offset + 2f, duration - 2.5f);

            bool isDandelions = string.Equals(songId, "dandelions", StringComparison.OrdinalIgnoreCase);
            int nextSectionIdx = 0;
            int currentTheme = 0;
            float currentLane = 0f;
            float targetDirection = 1f;

            // Start on an exact integer beat index without distorting phase!
            int k = offset < 0.15f ? 1 : 0;

            while (true)
            {
                float currentTime = offset + k * beatDur;
                if (currentTime > lastTime)
                {
                    break;
                }

                float localEnergy = SampleArray(energy, frameRate, currentTime, 0.45f);
                float halfBeatFlux = SampleArray(onsetFlux, frameRate, currentTime + beatDur * 0.5f, 0f);

                bool isStart = notes.Count == 0;
                bool isOutro = currentTime >= 210.69f || currentTime > duration - 18f;

                TileType type = TileType.Normal;
                float arcMult = 1.0f;
                int stepBeats = 1;

                if (isDandelions && nextSectionIdx < DandelionsSections.Length)
                {
                    SectionTransition nextSec = DandelionsSections[nextSectionIdx];
                    if (currentTime >= nextSec.time - beatDur * 0.35f)
                    {
                        type = TileType.WidePhaseSwitch;
                        currentTheme = nextSec.themeIndex;
                        nextSectionIdx++;
                    }
                }
                else if (!isDandelions && k > 0 && k % 64 == 0)
                {
                    type = TileType.WidePhaseSwitch;
                    currentTheme = (currentTheme + 1) % 6;
                }

                // Outro settles onto 3-beat piano chord downbeats (6/8 feel)
                if (isOutro && type == TileType.Normal && (k % 3 == 2) && currentTime + beatDur * 3f <= lastTime)
                {
                    stepBeats = 3;
                    arcMult = 1.25f;
                }
                // Energetic chorus BoostSwirl jump over 2 beats (only if clear of upcoming section switch)
                else if (type == TileType.Normal &&
                         !isOutro &&
                         currentTime > 26f &&
                         localEnergy > 0.60f &&
                         (k % 3 == 2) &&
                         (k % 18 == 14) &&
                         currentTime + beatDur * 2.5f <= lastTime &&
                         (!isDandelions || nextSectionIdx >= DandelionsSections.Length ||
                          currentTime + beatDur * 2.5f < DandelionsSections[nextSectionIdx].time))
                {
                    type = TileType.BoostSwirl;
                    stepBeats = 2;
                    arcMult = 1.55f;
                }

                currentLane = ComputeLaneX(notes, isStart, type, currentTime, k, ref currentLane, ref targetDirection);

                notes.Add(new TileNote
                {
                    time = currentTime,
                    laneX = currentLane,
                    tileType = type,
                    themeIndex = currentTheme,
                    arcHeightMultiplier = arcMult
                });

                // Optional half-beat accent tile on energetic fills (integer beat grid k+1 remains unchanged!)
                if (type == TileType.Normal &&
                    stepBeats == 1 &&
                    !isOutro &&
                    currentTime > 48f &&
                    localEnergy > 0.64f &&
                    halfBeatFlux > 0.42f &&
                    (k % 6 == 4) &&
                    currentTime + beatDur <= lastTime)
                {
                    float halfTime = currentTime + beatDur * 0.5f;
                    float halfLane = ComputeLaneX(notes, false, TileType.Normal, halfTime, k, ref currentLane, ref targetDirection);
                    notes.Add(new TileNote
                    {
                        time = halfTime,
                        laneX = halfLane,
                        tileType = TileType.Normal,
                        themeIndex = currentTheme,
                        arcHeightMultiplier = 0.85f
                    });
                }

                k += stepBeats;
            }

            return notes;
        }

        private static float ComputeLaneX(
            List<TileNote> notes,
            bool isStart,
            TileType type,
            float currentTime,
            int beatIndex,
            ref float currentLane,
            ref float targetDirection)
        {
            if (isStart || type == TileType.WidePhaseSwitch)
            {
                return 0f;
            }

            float prevTime = notes[notes.Count - 1].time;
            float dt = Mathf.Max(0.15f, currentTime - prevTime);
            float maxSafeDelta = Mathf.Min(0.82f, dt * 1.15f);

            float wave = Mathf.Sin(beatIndex * 0.42f) * 0.70f;
            if (beatIndex % 6 == 0)
            {
                targetDirection = -targetDirection;
            }

            float desired = Mathf.Clamp(wave + targetDirection * 0.24f, -0.85f, 0.85f);
            float delta = Mathf.Clamp(desired - currentLane, -maxSafeDelta, maxSafeDelta);
            return Mathf.Clamp(currentLane + delta, -0.85f, 0.85f);
        }

        private static float SampleArray(float[] arr, float frameRate, float time, float fallback)
        {
            if (arr == null || arr.Length == 0)
            {
                return fallback;
            }

            int idx = Mathf.Clamp(Mathf.RoundToInt(time * frameRate), 0, arr.Length - 1);
            return arr[idx];
        }
    }

    public class BeatmapGeneratorWindow : EditorWindow
    {
        private AudioClip _audioClip;
        private string _songId = "custom_song";
        private string _songTitle = "Custom Song";
        private string _artist = "Artist";
        private float _bpm = 120f;
        private float _forwardSpeed = 16f;
        private float _trackHalfWidth = 3.2f;

        [MenuItem("LitRhythm/Beatmap Generator Window")]
        public static void ShowWindow()
        {
            GetWindow<BeatmapGeneratorWindow>("Lit Rhythm Beatmap Generator");
        }

        private void OnGUI()
        {
            GUILayout.Label("Generate SongChartData from AudioClip", EditorStyles.boldLabel);
            _audioClip = (AudioClip)EditorGUILayout.ObjectField("Audio Clip", _audioClip, typeof(AudioClip), false);
            _songId = EditorGUILayout.TextField("Song ID", _songId);
            _songTitle = EditorGUILayout.TextField("Song Title", _songTitle);
            _artist = EditorGUILayout.TextField("Artist", _artist);
            _bpm = EditorGUILayout.FloatField("BPM", _bpm);
            _forwardSpeed = EditorGUILayout.FloatField("Forward Speed", _forwardSpeed);
            _trackHalfWidth = EditorGUILayout.FloatField("Track Half Width", _trackHalfWidth);

            EditorGUI.BeginDisabledGroup(_audioClip == null);
            if (GUILayout.Button("Generate Chart Asset", GUILayout.Height(34)))
            {
                string path = "Assets/NeonRhythm/Charts/" + _songId + "Chart.asset";
                SongChartData chart = BeatmapGenerator.GenerateChart(path, _audioClip, _songId, _songTitle, _artist, _bpm, _forwardSpeed, _trackHalfWidth);
                Selection.activeObject = chart;
                EditorGUIUtility.PingObject(chart);
                Debug.Log("Generated chart at " + path + " with " + chart.notes.Count + " tiles.");
            }
            EditorGUI.EndDisabledGroup();
        }
    }
}
