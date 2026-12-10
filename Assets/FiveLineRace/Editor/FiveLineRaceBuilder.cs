using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FiveLineRace.EditorTools
{
    /// <summary>
    /// Настройка проекта и сборка билдов двумерного варианта.
    /// Меню: Five Line Race → ...
    /// Батч: Unity.exe -batchmode -quit -projectPath . -executeMethod FiveLineRace.EditorTools.FiveLineRaceBuilder.BuildAll
    /// </summary>
    public static class FiveLineRaceBuilder
    {
        public const string ScenePath = "Assets/Scenes/FiveLineRace.unity";
        const string ProjectRoot = "Assets/FiveLineRace";
        const string ResourcesDir = ProjectRoot + "/Resources";
        const string ArtDir = ProjectRoot + "/Art";
        const string IconPath = ArtDir + "/app-icon.png";
        const string IconBgPath = ArtDir + "/app-icon-bg.png";
        const string IconFgPath = ArtDir + "/app-icon-fg.png";
        const string MaterialPath = ResourcesDir + "/TurboUnlit.mat";
        const string SoftMaterialPath = ResourcesDir + "/TurboUnlitSoft.mat";
        const string WindowsBuildPath = "Builds/Windows/FiveLineRace.exe";
        const string AndroidBuildPath = "Builds/Android/FiveLineRace.apk";
        const string VersionFile = ResourcesDir + "/version.txt";

        // ---------------- Меню ----------------

        [MenuItem("Five Line Race/1. Настроить проект и открыть сцену", false, 10)]
        public static void SetupAndOpen()
        {
            SetupProject();
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        [MenuItem("Five Line Race/2. Собрать Windows (.exe)", false, 20)]
        public static void BuildWindows()
        {
            try
            {
                SetupProject();
                ApplyVersion(true, out _);
                BuildWindowsInternal();
                Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[FiveLineRace] Ошибка сборки Windows: " + e);
                Exit(1);
            }
        }

        [MenuItem("Five Line Race/3. Собрать Android (.apk)", false, 20)]
        public static void BuildAndroid()
        {
            try
            {
                SetupProject();
                string version;
                int code = ApplyVersion(true, out version);
                BuildAndroidInternal();
                CopyVersionedApk(version, code);
                Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[FiveLineRace] Ошибка сборки Android: " + e);
                Exit(1);
            }
        }

        [MenuItem("Five Line Race/4. Собрать всё (Windows + Android)", false, 30)]
        public static void BuildAll()
        {
            try
            {
                SetupProject();
                string version;
                int code = ApplyVersion(true, out version);
                BuildWindowsInternal();
                BuildAndroidInternal();
                CopyVersionedApk(version, code);
                Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[FiveLineRace] Ошибка сборки: " + e);
                Exit(1);
            }
        }

        [MenuItem("Five Line Race/Открыть папку сборок", false, 40)]
        public static void OpenBuildsFolder()
        {
            string path = Path.GetFullPath("Builds");
            Directory.CreateDirectory(path);
            EditorUtility.RevealInFinder(path);
        }

        // ---------------- Настройка ----------------

        public static void SetupProject()
        {
            EnsureFolders();
            ConfigurePlayer();
            EnsureMaterialAsset();
            EnsureAppIcon();
            EnsureScene();
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FiveLineRace] Проект настроен. Сцена: " + ScenePath);
        }

        static void EnsureFolders()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            if (!Directory.Exists(ResourcesDir)) Directory.CreateDirectory(ResourcesDir);
            if (!Directory.Exists(ArtDir)) Directory.CreateDirectory(ArtDir);
            if (!Directory.Exists("Builds")) Directory.CreateDirectory("Builds");
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Fallt Games";
            PlayerSettings.productName = "Five Line Race";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // Портретная ориентация.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Окно Windows-теста в пропорциях телефона.
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.falltgames.fiveline");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.falltgames.fiveline");

            // Android: IL2CPP + ARM64.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            EditorUserBuildSettings.buildAppBundle = false;
        }

        // ---------------- Версия ----------------

        /// <summary>
        /// Читает version.txt: первая строка — имя версии, вторая — код сборки.
        /// </summary>
        static void ReadVersion(out string versionName, out int versionCode)
        {
            versionName = "0.0.0";
            versionCode = 1;

            if (!File.Exists(VersionFile)) return;

            string[] lines = File.ReadAllLines(VersionFile);
            if (lines.Length > 0 && lines[0].Trim().Length > 0) versionName = lines[0].Trim();
            if (lines.Length > 1) int.TryParse(lines[1].Trim(), out versionCode);
            if (versionCode < 1) versionCode = 1;
        }

        /// <summary>
        /// Подставляет версию в настройки игрока. При bumpCode=true код сборки
        /// увеличивается и сохраняется в version.txt — без этого Android
        /// не поставит новый APK поверх установленного.
        /// </summary>
        static int ApplyVersion(bool bumpCode, out string versionName)
        {
            int versionCode;
            ReadVersion(out versionName, out versionCode);

            if (bumpCode) versionCode++;

            File.WriteAllLines(VersionFile, new[] { versionName, versionCode.ToString() });
            AssetDatabase.Refresh();

            PlayerSettings.bundleVersion = versionName;
            PlayerSettings.Android.bundleVersionCode = versionCode;

            Debug.Log(string.Format("[FiveLineRace] Версия {0} (код сборки {1})", versionName, versionCode));
            return versionCode;
        }

        /// <summary>Копия APK с версией в имени: FiveLineRace-0.6.0-6.apk.</summary>
        static void CopyVersionedApk(string versionName, int versionCode)
        {
            if (!File.Exists(AndroidBuildPath)) return;

            string folder = Path.GetDirectoryName(AndroidBuildPath);
            string target = Path.Combine(folder,
                string.Format("FiveLineRace-{0}-{1}.apk", versionName, versionCode));

            File.Copy(AndroidBuildPath, target, true);
            Debug.Log("[FiveLineRace] Версионированная копия APK: " + target);
        }

        /// <summary>
        /// Материал в Resources гарантирует, что URP Unlit попадёт в билд,
        /// хотя все материалы игра создаёт в рантайме.
        /// </summary>
        static void EnsureMaterialAsset()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                Debug.LogWarning("[FiveLineRace] Не найден unlit-шейдер URP.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null)
            {
                var material = new Material(shader);
                material.name = "TurboUnlit";
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                else material.color = Color.white;

                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            // Прозрачный вариант нужен для мягких теней, световых пятен
            // и градиентных отражений: он гарантированно попадает в билд.
            if (AssetDatabase.LoadAssetAtPath<Material>(SoftMaterialPath) == null)
            {
                var soft = new Material(shader);
                soft.name = "TurboUnlitSoft";
                if (soft.HasProperty("_BaseColor")) soft.SetColor("_BaseColor", Color.white);
                else soft.color = Color.white;

                soft.SetOverrideTag("RenderType", "Transparent");
                if (soft.HasProperty("_Surface")) soft.SetFloat("_Surface", 1f);
                if (soft.HasProperty("_Blend")) soft.SetFloat("_Blend", 0f);
                if (soft.HasProperty("_SrcBlend"))
                    soft.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (soft.HasProperty("_DstBlend"))
                    soft.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (soft.HasProperty("_ZWrite")) soft.SetFloat("_ZWrite", 0f);

                soft.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                soft.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                soft.DisableKeyword("_ALPHATEST_ON");
                soft.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

                AssetDatabase.CreateAsset(soft, SoftMaterialPath);
            }
        }

        // ---------------- Иконка приложения ----------------

        /// <summary>
        /// Рисует иконку по первой (оранжевой) машине из гаража:
        /// тёмная трасса с неоновыми краями и машиной «НЕОН» сверху.
        /// Заодно готовит слои адаптивной иконки Android.
        /// </summary>
        static void EnsureAppIcon()
        {
            WriteIcon(IconPath, 512, true, false, 0.66f);
            WriteIcon(IconBgPath, 432, false, false, 0f);
            WriteIcon(IconFgPath, 432, true, true, 0.58f);

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            Texture2D bg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconBgPath);
            Texture2D fg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFgPath);

            if (icon == null)
            {
                Debug.LogWarning("[FiveLineRace] Не удалось загрузить иконку приложения.");
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { icon }, IconKind.Application);

            // Windows ждёт набор из нескольких размеров: один и тот же
            // исходник Unity масштабирует под каждый слот.
            int standaloneSizes = 8;
            try
            {
                int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
                if (sizes != null && sizes.Length > 0) standaloneSizes = sizes.Length;
            }
            catch (Exception)
            {
                // Оставляем значение по умолчанию.
            }

            var standaloneIcons = new Texture2D[standaloneSizes];
            for (int i = 0; i < standaloneIcons.Length; i++) standaloneIcons[i] = icon;
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, standaloneIcons, IconKind.Application);

            if (bg != null && fg != null)
            {
                SetAdaptiveIcon(bg, fg);
            }
        }

        /// <summary>
        /// Android 8+ рисует иконку в маске; если платформа поддерживает
        /// адаптивные слои, подставляем фон и машину отдельно.
        /// </summary>
        static void SetAdaptiveIcon(Texture2D background, Texture2D foreground)
        {
            try
            {
                PlatformIconKind[] kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
                if (kinds == null) return;

                for (int i = 0; i < kinds.Length; i++)
                {
                    PlatformIconKind kind = kinds[i];
                    if (kind == null) continue;

                    string label = kind.ToString();
                    if (label.IndexOf("adaptive", StringComparison.OrdinalIgnoreCase) < 0) continue;

                    PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                    if (icons == null || icons.Length == 0) return;

                    for (int j = 0; j < icons.Length; j++)
                    {
                        icons[j].SetTextures(new[] { background, foreground });
                    }

                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FiveLineRace] Адаптивная иконка не настроена: " + e.Message);
            }
        }

        static void WriteIcon(string path, int size, bool withCar, bool transparent, float carFactor)
        {
            Texture2D texture = RenderIcon(size, withCar, transparent, carFactor);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        static Texture2D RenderIcon(int size, bool withCar, bool transparent, float carFactor)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "FiveLineRaceAppIcon";
            var pixels = new Color[size * size];

            Color bottom = new Color(0.008f, 0.012f, 0.035f);
            Color top = new Color(0.025f, 0.03f, 0.085f);

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);

                for (int x = 0; x < size; x++)
                {
                    int index = y * size + x;

                    if (transparent)
                    {
                        pixels[index] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }

                    float u = x / (float)(size - 1);
                    float dx = u - 0.5f;
                    float dy = v - 0.5f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);

                    // Тёплое свечение под машиной.
                    float glow = Mathf.Clamp01(1f - distance * 1.9f);
                    glow *= glow;

                    Color color = Color.Lerp(bottom, top, v);
                    color += new Color(1f, 0.33f, 0.12f) * (glow * 0.5f);

                    // Неоновые края трассы: бирюзовый слева, розовый справа.
                    float fade = Mathf.Clamp01(Mathf.Min(v, 1f - v) * 9f);
                    color += G2.Cyan * (NeonLine(u, 0.135f) * 0.55f * fade);
                    color += G2.Magenta * (NeonLine(u, 0.865f) * 0.55f * fade);

                    color.a = 1f;
                    pixels[index] = color;
                }
            }

            if (withCar)
            {
                DrawCar(pixels, size, carFactor);
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }

        /// <summary>Мягкая вертикальная неоновая линия: 1 в центре, 0 на краях.</summary>
        static float NeonLine(float u, float center)
        {
            float d = Mathf.Abs(u - center);
            return Mathf.Clamp01(1f - d / 0.016f);
        }

        static void DrawCar(Color[] pixels, int size, float carFactor)
        {
            List<VehiclePart> parts = G2VehicleArt.Build(G2Cars.All[0]);

            // 2.35 — примерная высота машины вместе с фарами.
            float scale = size * carFactor / 2.35f;
            float center = size * 0.5f;
            float outline = 3.5f;

            // Светлый контур, чтобы тёмные колёса читались на тёмном фоне.
            Color edge = new Color(0.23f, 0.27f, 0.38f, 0.95f);
            for (int i = 0; i < parts.Count; i++)
            {
                VehiclePart part = parts[i];
                FillRect(pixels, size,
                    center + part.X * scale, center + part.Y * scale,
                    part.W * scale + outline * 2f, part.H * scale + outline * 2f, edge);
            }

            for (int i = 0; i < parts.Count; i++)
            {
                VehiclePart part = parts[i];
                FillRect(pixels, size,
                    center + part.X * scale, center + part.Y * scale,
                    part.W * scale, part.H * scale, part.Color);
            }
        }

        static void FillRect(Color[] pixels, int size, float cx, float cy, float w, float h, Color color)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - w * 0.5f));
            int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + w * 0.5f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - h * 0.5f));
            int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + h * 0.5f));

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int index = y * size + x;
                    Color dst = pixels[index];

                    if (color.a >= 1f)
                    {
                        pixels[index] = color;
                        continue;
                    }

                    float a = color.a;
                    pixels[index] = new Color(
                        color.r * a + dst.r * (1f - a),
                        color.g * a + dst.g * (1f - a),
                        color.b * a + dst.b * (1f - a),
                        1f);
                }
            }
        }

        static void EnsureScene()
        {
            if (File.Exists(ScenePath)) return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Камера (ортографическая, вид строго сверху-вниз по плоскости XY) ---
            var cameraGO = new GameObject("Main Camera");
            cameraGO.tag = "MainCamera";
            var camera = cameraGO.AddComponent<Camera>();
            cameraGO.AddComponent<AudioListener>();
            cameraGO.AddComponent<CameraShake2D>();
            cameraGO.transform.position = new Vector3(0f, 0f, -10f);
            cameraGO.transform.rotation = Quaternion.identity;
            camera.orthographic = true;
            camera.orthographicSize = G2.OrthoSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = G2.Night;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;

            // --- Игра ---
            var game = new GameObject("Game");
            game.AddComponent<Game2Manager>();

            // Плоская графика: свет и туман не нужны.
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[FiveLineRace] Создана сцена " + ScenePath);
        }

        static void EnsureBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes;
            var cleaned = new List<EditorBuildSettingsScene>();

            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i] == null || string.IsNullOrEmpty(scenes[i].path)) continue;
                if (scenes[i].path == ScenePath) continue;
                if (!File.Exists(scenes[i].path)) continue;
                cleaned.Add(scenes[i]);
            }

            cleaned.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = cleaned.ToArray();
        }

        // ---------------- Сборка ----------------

        static void BuildWindowsInternal()
        {
            Directory.CreateDirectory("Builds/Windows");

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WindowsBuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            CheckReport(report, "Windows", WindowsBuildPath);
        }

        static void BuildAndroidInternal()
        {
            Directory.CreateDirectory("Builds/Android");

            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = AndroidBuildPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            CheckReport(report, "Android", AndroidBuildPath);
        }

        static void CheckReport(BuildReport report, string name, string path)
        {
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new Exception(string.Format(
                    "Сборка {0} завершилась с результатом {1} (ошибок: {2}). Смотри консоль/лог.",
                    name, summary.result, summary.totalErrors));
            }

            Debug.Log(string.Format("[FiveLineRace] Сборка {0} готова: {1} ({2:0.0} МБ)",
                name, path, summary.totalSize / (1024f * 1024f)));
        }

        static void Exit(int code)
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
        }

        // ---------------- Авто-настройка при первом открытии ----------------

        [InitializeOnLoadMethod]
        static void AutoSetup()
        {
            if (Application.isBatchMode) return;

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                {
                    EnsureBuildSettings();
                    return;
                }

                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

                SetupProject();

                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                {
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                }
            };
        }
    }
}
