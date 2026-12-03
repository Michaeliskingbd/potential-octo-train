using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRhythm.Editor
{
    public static class NeonRhythmProjectBuilder
    {
        private const string RootPath = "Assets/NeonRhythm";
        private const string AudioPath = RootPath + "/Audio/Dandelions.mp3";
        private const string ChartPath = RootPath + "/Charts/DandelionsChart.asset";
        private const string GameplayScenePath = RootPath + "/Scenes/Gameplay.unity";
        private const string MainMenuScenePath = RootPath + "/Scenes/MainMenu.unity";

        private static TMP_FontAsset _cachedFont;
        private static Sprite _cachedRoundedSprite;
        private static Sprite _cachedDiamondSprite;

        [MenuItem("LitRhythm/1. Setup Project & Build Game")]
        public static void SetupProjectAndBuildGame()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                string pkgPath = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
                if (File.Exists(pkgPath))
                {
                    Debug.Log("Lit Rhythm: Importing TMP Essential Resources...");
                    AssetDatabase.importPackageCompleted -= OnTmpPackageImported;
                    AssetDatabase.importPackageCompleted += OnTmpPackageImported;
                    UnityEditor.AssetPackage.Package.Import(pkgPath, false);
                    return;
                }
                else
                {
                    Debug.LogWarning("Lit Rhythm: Could not find TMP Essential Resources.unitypackage at " + pkgPath);
                }
            }

            RunFullSetup();
        }

        private static void OnTmpPackageImported(string packageName)
        {
            AssetDatabase.importPackageCompleted -= OnTmpPackageImported;
            AssetDatabase.Refresh();
            RunFullSetup();
        }

        [MenuItem("LitRhythm/2. Regenerate Dandelions Beatmap")]
        public static void RegenerateBeatmapMenu()
        {
            ConfigureAudioImporter();
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath);
            if (clip == null)
            {
                Debug.LogError("Lit Rhythm: Missing audio clip at " + AudioPath);
                return;
            }

            SongChartData chart = BeatmapGenerator.GenerateChart(ChartPath, clip, "dandelions", "Dandelions", "Ruth B.", 117f, 16f, 3.2f, 0.4402f);
            Selection.activeObject = chart;
            Debug.Log("Lit Rhythm: Regenerated DandelionsChart.asset with " + chart.notes.Count + " tiles.");
        }

        [MenuItem("LitRhythm/3. Open Gameplay Scene")]
        public static void OpenGameplayScene()
        {
            if (File.Exists(GameplayScenePath))
            {
                EditorSceneManager.OpenScene(GameplayScenePath);
            }
            else
            {
                Debug.LogWarning("Lit Rhythm: Gameplay.unity not found yet. Run 'LitRhythm > 1. Setup Project & Build Game' first.");
            }
        }

        [MenuItem("LitRhythm/4. Open MainMenu Scene")]
        public static void OpenMainMenuScene()
        {
            if (File.Exists(MainMenuScenePath))
            {
                EditorSceneManager.OpenScene(MainMenuScenePath);
            }
            else
            {
                Debug.LogWarning("Lit Rhythm: MainMenu.unity not found yet. Run 'LitRhythm > 1. Setup Project & Build Game' first.");
            }
        }

        [MenuItem("LitRhythm/5. Switch Build Target to Android")]
        public static void SwitchToAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                Debug.Log("Lit Rhythm: Switched active build target to Android.");
            }
            else
            {
                Debug.Log("Lit Rhythm: Active build target is already Android.");
            }
        }

        private static void RunFullSetup()
        {
            _cachedFont = null;
            _cachedRoundedSprite = null;
            _cachedDiamondSprite = null;

            ConfigureProjectSettings();
            ConfigureAudioImporter();
            EnsureUiSprites();

            // Meshes
            Mesh tileMesh = ProceduralMeshFactory.CreateOrLoadTileMesh(RootPath + "/Meshes/RoundedTileMesh.asset");
            Mesh quadMesh = ProceduralMeshFactory.CreateOrLoadQuadMesh(RootPath + "/Meshes/NeonQuadMesh.asset");
            Mesh shardMesh = ProceduralMeshFactory.CreateOrLoadCrystalShardMesh(RootPath + "/Meshes/CrystalShardMesh.asset");
            Mesh[] mountainMeshes = new Mesh[3];
            for (int i = 0; i < 3; i++)
            {
                mountainMeshes[i] = ProceduralMeshFactory.CreateOrLoadCrystalMountainMesh(RootPath + "/Meshes/CrystalMountain_" + i + ".asset", 101 + i * 37);
            }

            // Materials & Volume Profile
            Material tileMat = CreateOrUpdateMaterial(RootPath + "/Materials/NeonTileMat.mat", "NeonRhythm/NeonTile");
            Material floorMat = CreateOrUpdateMaterial(RootPath + "/Materials/NeonFloorMat.mat", "NeonRhythm/NeonFloorGrid");
            Material mountainMat = CreateOrUpdateMaterial(RootPath + "/Materials/NeonMountainMat.mat", "NeonRhythm/NeonCrystalMountain");
            Material additiveMat = CreateOrUpdateMaterial(RootPath + "/Materials/NeonAdditiveMat.mat", "NeonRhythm/NeonAdditive");
            Material ballMat = CreateOrUpdateBallMaterial(RootPath + "/Materials/NeonBallMat.mat");
            Material railMat = CreateOrUpdateRailMaterial(RootPath + "/Materials/NeonRailMat.mat");
            VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile(RootPath + "/Materials/NeonVolumeProfile.asset");

            // Prefabs
            TileView tilePrefab = CreateOrUpdateTilePrefab(RootPath + "/Prefabs/NeonTile.prefab", tileMesh, tileMat);
            GameObject[] mountainPrefabs = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                mountainPrefabs[i] = CreateOrUpdateMountainPrefab(RootPath + "/Prefabs/CrystalMountain_" + i + ".prefab", mountainMeshes[i], mountainMat);
            }

            // Song Chart
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath);
            SongChartData chart = BeatmapGenerator.GenerateChart(ChartPath, clip, "dandelions", "Dandelions", "Ruth B.", 117f, 16f, 3.2f, 0.4402f);

            // Scenes
            BuildMainMenuScene(chart, floorMat, railMat, mountainPrefabs, volumeProfile);
            BuildGameplayScene(chart, tilePrefab, quadMesh, shardMesh, mountainPrefabs, floorMat, railMat, additiveMat, ballMat, mountainMat, volumeProfile);

            // Build Settings & Template Cleanup
            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameplayScenePath, true)
            };

            CleanupTemplateClutter();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(GameplayScenePath);
            Debug.Log("Lit Rhythm: Setup complete! Built MainMenu.unity, Gameplay.unity, and DandelionsChart.asset (" + chart.notes.Count + " tiles). Set Game View to Portrait (1080x1920) and press Play!");
        }

        private static void ConfigureProjectSettings()
        {
            PlayerSettings.productName = "Lit Rhythm";
            PlayerSettings.companyName = "LitRhythmStudio";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.litrhythm.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.litrhythm.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            // Low-latency DSP buffer for Android rhythm sync
            UnityEngine.Object[] audioAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset");
            if (audioAssets != null && audioAssets.Length > 0)
            {
                SerializedObject so = new SerializedObject(audioAssets[0]);
                SerializedProperty dspProp = so.FindProperty("m_RequestedDSPBufferSize");
                if (dspProp != null)
                {
                    dspProp.intValue = 512;
                    so.ApplyModifiedProperties();
                }
            }
        }

        private static void ConfigureAudioImporter()
        {
            AudioImporter importer = AssetImporter.GetAtPath(AudioPath) as AudioImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(AudioPath, ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(AudioPath) as AudioImporter;
            }

            if (importer != null)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.7f;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.SetOverrideSampleSettings("Android", settings);
                importer.SaveAndReimport();
            }
        }

        private static void CleanupTemplateClutter()
        {
            if (AssetDatabase.IsValidFolder("Assets/TutorialInfo"))
            {
                AssetDatabase.DeleteAsset("Assets/TutorialInfo");
            }

            if (File.Exists("Assets/Readme.asset"))
            {
                AssetDatabase.DeleteAsset("Assets/Readme.asset");
            }
        }

        private static Material CreateOrUpdateMaterial(string path, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("Lit Rhythm: Shader not found: " + shaderName);
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateBallMaterial(string path)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            // HDR bright white so URP Bloom gives the ball a crisp glowing halo
            Color hdrWhite = new Color(2.4f, 2.4f, 2.6f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdrWhite);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdrWhite);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateRailMaterial(string path)
        {
            Material mat = CreateOrUpdateMaterial(path, "NeonRhythm/NeonAdditive");
            mat.SetColor("_Color", new Color(0.9f, 1f, 1f, 0.9f));
            mat.SetFloat("_EmissionIntensity", 2.8f);
            mat.SetFloat("_Mode", 0f);
            mat.SetFloat("_UseGlobalTheme", 1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile(string path)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            Bloom bloom;
            if (!profile.TryGet(out bloom))
            {
                bloom = profile.Add<Bloom>(false);
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.active = true;
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.62f);
            bloom.scatter.Override(0.58f);
            bloom.highQualityFiltering.Override(false);

            Tonemapping tonemap;
            if (!profile.TryGet(out tonemap))
            {
                tonemap = profile.Add<Tonemapping>(false);
                AssetDatabase.AddObjectToAsset(tonemap, profile);
            }
            tonemap.active = true;
            tonemap.mode.Override(TonemappingMode.ACES);

            Vignette vignette;
            if (!profile.TryGet(out vignette))
            {
                vignette = profile.Add<Vignette>(false);
                AssetDatabase.AddObjectToAsset(vignette, profile);
            }
            vignette.active = true;
            vignette.intensity.Override(0.24f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static TileView CreateOrUpdateTilePrefab(string path, Mesh tileMesh, Material tileMat)
        {
            GameObject go = new GameObject("NeonTile");
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = tileMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = tileMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            TileView tv = go.AddComponent<TileView>();
            tv.ConfigureRenderer(mr);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<TileView>();
        }

        private static GameObject CreateOrUpdateMountainPrefab(string path, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject("CrystalMountain");
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static void BuildGameplayScene(
            SongChartData chart,
            TileView tilePrefab,
            Mesh quadMesh,
            Mesh shardMesh,
            GameObject[] mountainPrefabs,
            Material floorMat,
            Material railMat,
            Material additiveMat,
            Material ballMat,
            Material shardMat,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.08f, 0.05f, 1f);
            cam.fieldOfView = 56f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 120f;
            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            FollowCamera followCam = camObj.AddComponent<FollowCamera>();

            // Global Volume
            GameObject volObj = new GameObject("Global Volume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            // Directional Light (subtle fill)
            GameObject lightObj = new GameObject("Directional Light");
            Light dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 0.6f;
            dirLight.color = new Color(0.8f, 0.9f, 1f, 1f);
            lightObj.transform.rotation = Quaternion.Euler(45f, -20f, 0f);
            lightObj.AddComponent<UniversalAdditionalLightData>();

            // Core Managers
            GameObject sysObj = new GameObject("NeonRhythmSystems");
            GameManager gm = sysObj.AddComponent<GameManager>();
            RhythmConductor conductor = sysObj.AddComponent<RhythmConductor>();
            AudioSource musicSource = sysObj.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.clip = chart != null ? chart.audioClip : null;
            conductor.Configure(musicSource, chart);

            InputController input = sysObj.AddComponent<InputController>();
            ScoreManager scoreManager = sysObj.AddComponent<ScoreManager>();
            ProceduralSfx sfx = sysObj.AddComponent<ProceduralSfx>();
            AudioSource sfxSource = sysObj.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            sfx.Configure(sfxSource);

            ThemeController themeCtrl = sysObj.AddComponent<ThemeController>();
            themeCtrl.Configure(cam, conductor);

            // Tile Spawner
            GameObject spawnerObj = new GameObject("TileSpawner");
            TileSpawner spawner = spawnerObj.AddComponent<TileSpawner>();
            spawner.Configure(tilePrefab, conductor);

            // VFX Pool
            GameObject vfxObj = new GameObject("NeonVfxPool");
            NeonVfxPool vfxPool = vfxObj.AddComponent<NeonVfxPool>();
            vfxPool.Configure(quadMesh, shardMesh, additiveMat, shardMat);

            // Ball
            GameObject ballObj = new GameObject("PlayerBall");
            BallController ball = ballObj.AddComponent<BallController>();
            GameObject ballVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballVisual.name = "BallVisual";
            ballVisual.transform.SetParent(ballObj.transform, false);
            UnityEngine.Object.DestroyImmediate(ballVisual.GetComponent<Collider>());
            MeshRenderer ballMr = ballVisual.GetComponent<MeshRenderer>();
            ballMr.sharedMaterial = ballMat;
            ballMr.shadowCastingMode = ShadowCastingMode.Off;

            // Soft glow halo around ball
            GameObject haloObj = new GameObject("BallHalo");
            haloObj.transform.SetParent(ballVisual.transform, false);
            haloObj.transform.localScale = Vector3.one * 1.9f;
            haloObj.AddComponent<MeshFilter>().sharedMesh = quadMesh;
            MeshRenderer haloMr = haloObj.AddComponent<MeshRenderer>();
            Material haloMat = CreateOrUpdateMaterial(RootPath + "/Materials/NeonBallHaloMat.mat", "NeonRhythm/NeonAdditive");
            haloMat.SetColor("_Color", new Color(0.75f, 1f, 0.9f, 0.55f));
            haloMat.SetFloat("_EmissionIntensity", 2.0f);
            haloMat.SetFloat("_Mode", 0f);
            haloMat.SetFloat("_UseGlobalTheme", 1f);
            EditorUtility.SetDirty(haloMat);
            haloMr.sharedMaterial = haloMat;

            Material trailMat = CreateOrUpdateMaterial(RootPath + "/Materials/NeonBallTrailMat.mat", "NeonRhythm/NeonAdditive");
            trailMat.SetColor("_Color", new Color(0.8f, 1f, 1f, 0.45f));
            trailMat.SetFloat("_EmissionIntensity", 1.8f);
            trailMat.SetFloat("_Mode", 0f);
            trailMat.SetFloat("_UseGlobalTheme", 1f);
            EditorUtility.SetDirty(trailMat);

            ball.Configure(conductor, input, spawner, ballVisual.transform, trailMat);
            followCam.Configure(ball, conductor, cam);

            // Track Environment
            GameObject envObj = new GameObject("TrackEnvironment");
            TrackEnvironment env = envObj.AddComponent<TrackEnvironment>();

            GameObject floorObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floorObj.name = "RunwayFloor";
            floorObj.transform.SetParent(envObj.transform, false);
            floorObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            floorObj.transform.localScale = new Vector3(14f, 110f, 1f);
            UnityEngine.Object.DestroyImmediate(floorObj.GetComponent<Collider>());
            floorObj.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            GameObject leftRail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftRail.name = "LeftRail";
            leftRail.transform.SetParent(envObj.transform, false);
            leftRail.transform.localScale = new Vector3(0.08f, 0.06f, 110f);
            UnityEngine.Object.DestroyImmediate(leftRail.GetComponent<Collider>());
            leftRail.GetComponent<MeshRenderer>().sharedMaterial = railMat;

            GameObject rightRail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightRail.name = "RightRail";
            rightRail.transform.SetParent(envObj.transform, false);
            rightRail.transform.localScale = new Vector3(0.08f, 0.06f, 110f);
            UnityEngine.Object.DestroyImmediate(rightRail.GetComponent<Collider>());
            rightRail.GetComponent<MeshRenderer>().sharedMaterial = railMat;

            MeshRenderer[] beams = new MeshRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject beamObj = new GameObject("HorizonBeam_" + i);
                beamObj.transform.SetParent(envObj.transform, false);
                beamObj.AddComponent<MeshFilter>().sharedMesh = quadMesh;
                MeshRenderer bmr = beamObj.AddComponent<MeshRenderer>();
                bmr.sharedMaterial = additiveMat;
                bmr.shadowCastingMode = ShadowCastingMode.Off;
                beams[i] = bmr;
            }

            env.Configure(ball, conductor, themeCtrl, floorObj.transform, leftRail.transform, rightRail.transform, beams, mountainPrefabs, chart.trackHalfWidth);

            // HUD Canvas + EventSystem
            GameplayHUD hud = BuildGameplayHudCanvas(gm, conductor);
            CreateEventSystem();

            gm.WireReferences(conductor, input, ball, spawner, themeCtrl, vfxPool, scoreManager, sfx, followCam, hud, chart);

            EditorSceneManager.SaveScene(scene, GameplayScenePath);
        }

        private static GameplayHUD BuildGameplayHudCanvas(GameManager gm, RhythmConductor conductor)
        {
            Canvas canvas = CreatePortraitCanvas("GameplayCanvas");
            RectTransform safeArea = CreateSafeAreaRoot(canvas.transform);
            GameplayHUD hud = canvas.gameObject.AddComponent<GameplayHUD>();

            // Score text at top center
            TMP_Text scoreTxt = CreateTmpText(safeArea, "ScoreText", "0", 88f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetRect(scoreTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(500f, 110f));

            // Progress Bar
            GameObject progBg = CreatePanel(safeArea, "ProgressBarBg", new Color(0.15f, 0.18f, 0.25f, 0.75f), _cachedRoundedSprite);
            RectTransform progBgRect = progBg.GetComponent<RectTransform>();
            SetRect(progBgRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(560f, 20f));

            GameObject progFillObj = CreatePanel(progBgRect, "ProgressFill", new Color(0.25f, 0.95f, 1.0f, 1.0f), _cachedRoundedSprite);
            Image progFillImg = progFillObj.GetComponent<Image>();
            progFillImg.type = Image.Type.Filled;
            progFillImg.fillMethod = Image.FillMethod.Horizontal;
            progFillImg.fillAmount = 0f;
            StretchFill(progFillObj.GetComponent<RectTransform>(), 2f);

            Image[] topStars = new Image[3];
            float[] starAnchors = { 0.35f, 0.68f, 0.96f };
            for (int i = 0; i < 3; i++)
            {
                GameObject starObj = CreatePanel(progBgRect, "StarMarker_" + i, new Color(0.25f, 0.28f, 0.36f, 0.9f), _cachedDiamondSprite);
                RectTransform sr = starObj.GetComponent<RectTransform>();
                sr.anchorMin = new Vector2(starAnchors[i], 0.5f);
                sr.anchorMax = new Vector2(starAnchors[i], 0.5f);
                sr.pivot = new Vector2(0.5f, 0.5f);
                sr.anchoredPosition = Vector2.zero;
                sr.sizeDelta = new Vector2(36f, 36f);
                topStars[i] = starObj.GetComponent<Image>();
            }

            // Pause button top-right
            Button pauseBtn = CreateNeonButton(safeArea, "PauseButton", "| |", new Color(0.16f, 0.20f, 0.30f, 0.85f), 34f);
            SetRect(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-42f, -42f), new Vector2(104f, 104f));

            // Center Callouts (GREAT / PERFECT / X2 / 20%)
            TMP_Text judgTxt = CreateTmpText(safeArea, "JudgmentText", "PERFECT", 78f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.36f, 0.88f, 1f));
            SetRect(judgTxt.rectTransform, new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 110f));
            judgTxt.gameObject.SetActive(false);

            TMP_Text strkTxt = CreateTmpText(safeArea, "StreakText", "X1", 52f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.25f, 1f));
            SetRect(strkTxt.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 70f));
            strkTxt.gameObject.SetActive(false);

            TMP_Text mileTxt = CreateTmpText(safeArea, "MilestoneText", "20%", 64f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetRect(mileTxt.rectTransform, new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 85f));
            mileTxt.gameObject.SetActive(false);

            // Start Prompt Panel
            GameObject startPanel = CreatePanel(safeArea, "StartPromptPanel", new Color(0f, 0f, 0f, 0.25f), null);
            StretchFill(startPanel.GetComponent<RectTransform>(), 0f);
            startPanel.GetComponent<Image>().raycastTarget = false;

            TMP_Text dragLabel = CreateTmpText(startPanel.transform, "DragLabel", "DRAG LEFT & RIGHT TO HOP", 44f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetRect(dragLabel.rectTransform, new Vector2(0.5f, 0.26f), new Vector2(0.5f, 0.26f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 90f));

            GameObject dragBar = CreatePanel(startPanel.transform, "DragTrack", new Color(1f, 1f, 1f, 0.2f), _cachedRoundedSprite);
            SetRect(dragBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 14f));
            dragBar.GetComponent<Image>().raycastTarget = false;

            GameObject dragKnob = CreatePanel(dragBar.transform, "DragKnob", new Color(0.25f, 0.95f, 1f, 1f), _cachedDiamondSprite);
            RectTransform dragKnobRect = dragKnob.GetComponent<RectTransform>();
            SetRect(dragKnobRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f));
            dragKnob.GetComponent<Image>().raycastTarget = false;

            // Pause Panel
            GameObject pausePanel = CreateOverlayCard(safeArea, "PausePanel", "PAUSED");
            RectTransform pauseCard = pausePanel.transform.GetChild(0) as RectTransform;
            Button resBtn = CreateNeonButton(pauseCard, "ResumeBtn", "RESUME", new Color(0.14f, 0.85f, 0.55f, 1f), 40f);
            SetRect(resBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 108f));
            Button pRestartBtn = CreateNeonButton(pauseCard, "RestartBtn", "RESTART", new Color(0.16f, 0.68f, 0.95f, 1f), 40f);
            SetRect(pRestartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 108f));
            Button pSettingsBtn = CreateNeonButton(pauseCard, "SettingsBtn", "SETTINGS", new Color(0.32f, 0.34f, 0.52f, 1f), 38f);
            SetRect(pSettingsBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 108f));
            Button pMenuBtn = CreateNeonButton(pauseCard, "MenuBtn", "MAIN MENU", new Color(0.24f, 0.24f, 0.32f, 1f), 38f);
            SetRect(pMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 100f));
            pausePanel.SetActive(false);

            // Fail Panel
            GameObject failPanel = CreateOverlayCard(safeArea, "FailPanel", "MISSED THE BEAT");
            RectTransform failCard = failPanel.transform.GetChild(0) as RectTransform;
            TMP_Text fScoreTxt = CreateTmpText(failCard, "FailScore", "0", 96f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.25f, 0.95f, 1f, 1f));
            SetRect(fScoreTxt.rectTransform, new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 120f));
            TMP_Text fProgTxt = CreateTmpText(failCard, "FailProgress", "0% COMPLETED", 38f, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.85f, 0.88f, 0.95f, 1f));
            SetRect(fProgTxt.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 70f));
            Button fRetryBtn = CreateNeonButton(failCard, "RetryBtn", "TRY AGAIN", new Color(0.14f, 0.85f, 0.55f, 1f), 42f);
            SetRect(fRetryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 114f));
            Button fMenuBtn = CreateNeonButton(failCard, "FailMenuBtn", "MAIN MENU", new Color(0.25f, 0.27f, 0.36f, 1f), 38f);
            SetRect(fMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 100f));
            failPanel.SetActive(false);

            // Results Panel
            GameObject resultsPanel = CreateOverlayCard(safeArea, "ResultsPanel", "TRACK COMPLETE");
            RectTransform resultsCard = resultsPanel.transform.GetChild(0) as RectTransform;
            Image[] rStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject rs = CreatePanel(resultsCard, "ResultStar_" + i, new Color(0.25f, 0.28f, 0.36f, 1f), _cachedDiamondSprite);
                SetRect(rs.GetComponent<RectTransform>(), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 120f, 0f), new Vector2(88f, 88f));
                rStars[i] = rs.GetComponent<Image>();
            }
            TMP_Text rScoreTxt = CreateTmpText(resultsCard, "ResultsScore", "0", 92f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetRect(rScoreTxt.rectTransform, new Vector2(0.5f, 0.57f), new Vector2(0.5f, 0.57f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 110f));
            TMP_Text rBestBadge = CreateTmpText(resultsCard, "NewBestBadge", "NEW BEST SCORE!", 34f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.22f, 1f));
            SetRect(rBestBadge.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 50f));
            TMP_Text rDetailsTxt = CreateTmpText(resultsCard, "ResultsDetails", "", 30f, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.82f, 0.86f, 0.95f, 1f));
            SetRect(rDetailsTxt.rectTransform, new Vector2(0.5f, 0.37f), new Vector2(0.5f, 0.37f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 110f));
            Button rReplayBtn = CreateNeonButton(resultsCard, "ReplayBtn", "PLAY AGAIN", new Color(0.14f, 0.85f, 0.55f, 1f), 42f);
            SetRect(rReplayBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.21f), new Vector2(0.5f, 0.21f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 110f));
            Button rMenuBtn = CreateNeonButton(resultsCard, "ResultsMenuBtn", "MAIN MENU", new Color(0.25f, 0.27f, 0.36f, 1f), 38f);
            SetRect(rMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 96f));
            resultsPanel.SetActive(false);

            // Settings Panel
            SettingsPanelUI settingsPanel = CreateSettingsPanel(safeArea);

            hud.WireReferences(
                gm, conductor, settingsPanel,
                scoreTxt, progFillImg, topStars, pauseBtn,
                judgTxt, strkTxt, mileTxt,
                startPanel, dragKnobRect,
                pausePanel, resBtn, pRestartBtn, pSettingsBtn, pMenuBtn,
                failPanel, fScoreTxt, fProgTxt, fRetryBtn, fMenuBtn,
                resultsPanel, rScoreTxt, rDetailsTxt, rBestBadge, rStars, rReplayBtn, rMenuBtn);

            return hud;
        }

        private static void BuildMainMenuScene(
            SongChartData chart,
            Material floorMat,
            Material railMat,
            GameObject[] mountainPrefabs,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.05f, 0.14f, 1f);
            cam.fieldOfView = 58f;
            camObj.transform.position = new Vector3(0f, 4.5f, -6f);
            camObj.transform.LookAt(new Vector3(0f, 1.5f, 20f));
            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            GameObject volObj = new GameObject("Global Volume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            GameObject floorObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floorObj.name = "MenuFloor";
            floorObj.transform.position = new Vector3(0f, 0f, 30f);
            floorObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            floorObj.transform.localScale = new Vector3(16f, 100f, 1f);
            UnityEngine.Object.DestroyImmediate(floorObj.GetComponent<Collider>());
            floorObj.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            for (int i = 0; i < 4; i++)
            {
                if (mountainPrefabs != null && mountainPrefabs.Length > 0)
                {
                    GameObject mL = (GameObject)PrefabUtility.InstantiatePrefab(mountainPrefabs[i % mountainPrefabs.Length]);
                    mL.transform.position = new Vector3(-5.5f, -0.2f, 6f + i * 11f);
                    mL.transform.localScale = Vector3.one * 2.1f;

                    GameObject mR = (GameObject)PrefabUtility.InstantiatePrefab(mountainPrefabs[(i + 1) % mountainPrefabs.Length]);
                    mR.transform.position = new Vector3(5.5f, -0.2f, 8f + i * 11f);
                    mR.transform.localScale = Vector3.one * 2.1f;
                }
            }

            Canvas canvas = CreatePortraitCanvas("MainMenuCanvas");
            RectTransform safeArea = CreateSafeAreaRoot(canvas.transform);
            MainMenuUI menuUi = canvas.gameObject.AddComponent<MainMenuUI>();

            TMP_Text logoTxt = CreateTmpText(safeArea, "TitleLogo", "LIT RHYTHM", 104f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.25f, 0.95f, 1f, 1f));
            SetRect(logoTxt.rectTransform, new Vector2(0.5f, 0.84f), new Vector2(0.5f, 0.84f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 140f));

            TMP_Text subTxt = CreateTmpText(safeArea, "Subtitle", "TAP & HOP TO THE BEAT", 32f, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.85f, 0.88f, 1f, 0.85f));
            SetRect(subTxt.rectTransform, new Vector2(0.5f, 0.77f), new Vector2(0.5f, 0.77f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 60f));

            // Song Card
            GameObject card = CreatePanel(safeArea, "SongCard", new Color(0.06f, 0.09f, 0.18f, 0.92f), _cachedRoundedSprite);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            SetRect(cardRect, new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 520f));

            TMP_Text songTitleTxt = CreateTmpText(cardRect, "SongTitle", "DANDELIONS", 68f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetRect(songTitleTxt.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 95f));

            TMP_Text songMetaTxt = CreateTmpText(cardRect, "SongMeta", "Ruth B.  •  117 BPM  •  3:48", 34f, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.45f, 0.92f, 1f, 1f));
            SetRect(songMetaTxt.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 60f));

            Image[] bestStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject st = CreatePanel(cardRect, "BestStar_" + i, new Color(0.25f, 0.28f, 0.36f, 1f), _cachedDiamondSprite);
                SetRect(st.GetComponent<RectTransform>(), new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 108f, 0f), new Vector2(76f, 76f));
                bestStars[i] = st.GetComponent<Image>();
            }

            TMP_Text bestScoreTxt = CreateTmpText(cardRect, "BestScore", "BEST SCORE: 0", 36f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.25f, 1f));
            SetRect(bestScoreTxt.rectTransform, new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 65f));

            Button playBtn = CreateNeonButton(safeArea, "PlayButton", "PLAY", new Color(0.14f, 0.88f, 0.58f, 1f), 54f);
            SetRect(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.23f), new Vector2(0.5f, 0.23f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 136f));

            Button settingsBtn = CreateNeonButton(safeArea, "SettingsButton", "SETTINGS", new Color(0.22f, 0.26f, 0.42f, 1f), 38f);
            SetRect(settingsBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 96f));

            SettingsPanelUI settingsPanel = CreateSettingsPanel(safeArea);
            menuUi.WireReferences(chart, songTitleTxt, songMetaTxt, bestScoreTxt, bestStars, playBtn, settingsBtn, settingsPanel);

            CreateEventSystem();
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static SettingsPanelUI CreateSettingsPanel(Transform parent)
        {
            GameObject overlay = CreateOverlayCard(parent, "SettingsPanel", "SETTINGS");
            RectTransform card = overlay.transform.GetChild(0) as RectTransform;
            SettingsPanelUI ui = overlay.AddComponent<SettingsPanelUI>();

            Slider offsetSlider;
            TMP_Text offsetVal;
            CreateLabeledSlider(card, "AudioOffset", "AUDIO OFFSET", new Vector2(0.5f, 0.72f), out offsetSlider, out offsetVal);

            Slider sensSlider;
            TMP_Text sensVal;
            CreateLabeledSlider(card, "Sensitivity", "DRAG SENSITIVITY", new Vector2(0.5f, 0.57f), out sensSlider, out sensVal);

            Slider musicSlider;
            TMP_Text musicVal;
            CreateLabeledSlider(card, "MusicVol", "MUSIC VOLUME", new Vector2(0.5f, 0.42f), out musicSlider, out musicVal);

            Slider sfxSlider;
            TMP_Text sfxVal;
            CreateLabeledSlider(card, "SfxVol", "SFX VOLUME", new Vector2(0.5f, 0.27f), out sfxSlider, out sfxVal);

            Button closeBtn = CreateNeonButton(card, "CloseSettingsBtn", "DONE", new Color(0.16f, 0.72f, 0.96f, 1f), 40f);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.10f), new Vector2(0.5f, 0.10f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 100f));

            ui.Wire(overlay, offsetSlider, offsetVal, sensSlider, sensVal, musicSlider, musicVal, sfxSlider, sfxVal, closeBtn);
            overlay.SetActive(false);
            return ui;
        }

        private static void CreateLabeledSlider(Transform card, string id, string label, Vector2 anchorPos, out Slider slider, out TMP_Text valText)
        {
            TMP_Text lbl = CreateTmpText(card, id + "Label", label, 28f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.85f, 0.9f, 1f, 1f));
            SetRect(lbl.rectTransform, anchorPos, anchorPos, new Vector2(0.5f, 0.5f), new Vector2(-120f, 34f), new Vector2(420f, 44f));

            valText = CreateTmpText(card, id + "Value", "0", 28f, FontStyles.Bold, TextAlignmentOptions.Right, new Color(0.25f, 0.95f, 1f, 1f));
            SetRect(valText.rectTransform, anchorPos, anchorPos, new Vector2(0.5f, 0.5f), new Vector2(180f, 34f), new Vector2(260f, 44f));

            GameObject sliderGo = new GameObject(id + "Slider");
            sliderGo.transform.SetParent(card, false);
            RectTransform sliderRect = sliderGo.AddComponent<RectTransform>();
            SetRect(sliderRect, anchorPos, anchorPos, new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(640f, 44f));

            GameObject bg = CreatePanel(sliderRect, "Background", new Color(0.16f, 0.20f, 0.30f, 1f), _cachedRoundedSprite);
            SetRect(bg.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, -24f));

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderRect, false);
            RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
            StretchFill(fillAreaRect, 0f);

            GameObject fill = CreatePanel(fillAreaRect, "Fill", new Color(0.25f, 0.95f, 1f, 1f), _cachedRoundedSprite);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            SetRect(fillRect, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderRect, false);
            RectTransform handleAreaRect = handleArea.AddComponent<RectTransform>();
            StretchFill(handleAreaRect, 10f);

            GameObject handle = CreatePanel(handleAreaRect, "Handle", Color.white, _cachedDiamondSprite);
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(46f, 46f);

            slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle.GetComponent<Image>();
        }

        private static Canvas CreatePortraitCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static RectTransform CreateSafeAreaRoot(Transform canvasTransform)
        {
            GameObject go = new GameObject("SafeArea");
            go.transform.SetParent(canvasTransform, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            StretchFill(rt, 0f);
            go.AddComponent<SafeAreaFitter>();
            return rt;
        }

        private static GameObject CreateOverlayCard(Transform parent, string name, string title)
        {
            GameObject backdrop = CreatePanel(parent, name, new Color(0.01f, 0.02f, 0.06f, 0.78f), null);
            StretchFill(backdrop.GetComponent<RectTransform>(), 0f);

            GameObject card = CreatePanel(backdrop.transform, "Card", new Color(0.06f, 0.08f, 0.16f, 0.96f), _cachedRoundedSprite);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            SetRect(cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 920f));

            TMP_Text titleTxt = CreateTmpText(cardRect, "Header", title, 56f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetRect(titleTxt.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 90f));

            return backdrop;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite == _cachedRoundedSprite ? Image.Type.Sliced : Image.Type.Simple;
            }
            return go;
        }

        private static Button CreateNeonButton(Transform parent, string name, string label, Color bgColor, float fontSize)
        {
            GameObject go = CreatePanel(parent, name, bgColor, _cachedRoundedSprite);
            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = Color.Lerp(bgColor, Color.white, 0.2f);
            cb.pressedColor = Color.Lerp(bgColor, Color.black, 0.25f);
            btn.colors = cb;

            TMP_Text txt = CreateTmpText(go.transform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            StretchFill(txt.rectTransform, 10f);
            txt.raycastTarget = false;
            return btn;
        }

        private static TMP_Text CreateTmpText(Transform parent, string name, string text, float fontSize, FontStyles style, TextAlignmentOptions align, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = FindDefaultTmpFont();
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static TMP_FontAsset FindDefaultTmpFont()
        {
            if (_cachedFont != null) return _cachedFont;

            string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            if (guids.Length == 0)
            {
                guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            }

            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                _cachedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (_cachedFont != null)
                {
                    return _cachedFont;
                }
            }

            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                _cachedFont = TMP_Settings.defaultFontAsset;
                return _cachedFont;
            }

            return null;
        }

        private static void EnsureUiSprites()
        {
            string uiFolder = RootPath + "/UI";
            if (!AssetDatabase.IsValidFolder(uiFolder))
            {
                AssetDatabase.CreateFolder(RootPath, "UI");
            }

            string roundedPath = uiFolder + "/NeonRoundedRect.png";
            if (!File.Exists(roundedPath))
            {
                WriteRoundedRectPng(roundedPath, 64, 16);
                AssetDatabase.ImportAsset(roundedPath, ImportAssetOptions.ForceSynchronousImport);
                ConfigureSpriteImporter(roundedPath, new Vector4(18f, 18f, 18f, 18f));
            }
            _cachedRoundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(roundedPath);

            string diamondPath = uiFolder + "/NeonDiamond.png";
            if (!File.Exists(diamondPath))
            {
                WriteDiamondPng(diamondPath, 64);
                AssetDatabase.ImportAsset(diamondPath, ImportAssetOptions.ForceSynchronousImport);
                ConfigureSpriteImporter(diamondPath, Vector4.zero);
            }
            _cachedDiamondSprite = AssetDatabase.LoadAssetAtPath<Sprite>(diamondPath);
        }

        private static void ConfigureSpriteImporter(string assetPath, Vector4 border)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spriteBorder = border;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }

        private static void WriteRoundedRectPng(string path, int size, int radius)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float b = half - radius - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half);
                    float py = Mathf.Abs((y + 0.5f) - half);
                    float qx = Mathf.Max(px - b, 0f);
                    float qy = Mathf.Max(py - b, 0f);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - radius;
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void WriteDiamondPng(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half) / half;
                    float py = Mathf.Abs((y + 0.5f) - half) / half;
                    float d = (px + py) - 0.88f;
                    float a = Mathf.Clamp01(1f - d * 18f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void CreateEventSystem()
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void StretchFill(RectTransform rt, float padding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }
    }
}
