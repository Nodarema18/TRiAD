using System.IO;
using Triad.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Triad.EditorTools
{
    /// <summary>
    /// Creates the scene, balance asset and base materials. Runs by itself the first
    /// time the project opens, and is available from the TRIAD menu afterwards.
    /// </summary>
    [InitializeOnLoad]
    public static class TriadProjectSetup
    {
        private const string ScenePath = "Assets/_TRIAD/Scenes/BLACKSITE13.unity";
        private const string ResourceFolder = "Assets/_TRIAD/Resources";

        static TriadProjectSetup()
        {
            EditorApplication.delayCall += RunOnce;
        }

        [MenuItem("TRIAD/Set Up Project")]
        public static void Run()
        {
            EnsureFolder("Assets/_TRIAD/Scenes");
            EnsureFolder(ResourceFolder);
            CreateConfig();
            CreateMaterial(MaterialLibrary.SurfaceName, false, false);
            CreateMaterial(MaterialLibrary.GlowName, true, false);
            CreateMaterial(MaterialLibrary.TexturedName, false, true);
            ApplyPlayerSettings();
            CreateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("TRIAD is set up. Open " + ScenePath + " and press Play.");
        }

        [MenuItem("TRIAD/Select Balance Config")]
        public static void SelectConfig()
        {
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameConfigAsset>(ConfigPath);
        }

        private static string ConfigPath
        {
            get { return ResourceFolder + "/" + GameConfigAsset.ResourceName + ".asset"; }
        }

        private static void RunOnce()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || IsUpToDate())
            {
                return;
            }

            Run();
        }

        /// <summary>Also false for a 2.0 project, which lacks the textured base material.</summary>
        private static bool IsUpToDate()
        {
            string textured = ResourceFolder + "/" + MaterialLibrary.TexturedName + ".mat";
            return File.Exists(ScenePath) && File.Exists(textured);
        }

        private static void CreateConfig()
        {
            if (AssetDatabase.LoadAssetAtPath<GameConfigAsset>(ConfigPath) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameConfigAsset>(), ConfigPath);
            }
        }

        private static void CreateMaterial(string materialName, bool glow, bool textured)
        {
            string path = ResourceFolder + "/" + materialName + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            {
                return;
            }

            Material material = new Material(MaterialLibrary.FindLitShader());
            material.color = Color.gray;
            if (glow)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", Color.white);
            }

            if (textured)
            {
                // Makes sure the normal-mapped shader variant is part of Windows builds.
                material.EnableKeyword("_NORMALMAP");
            }

            AssetDatabase.CreateAsset(material, path);
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "TRIAD Hunt or Hide";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // The game reads keys through the built-in Input Manager (0 = old, 1 = new, 2 = both).
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length == 0)
            {
                return;
            }

            SerializedObject settings = new SerializedObject(assets[0]);
            SerializedProperty handler = settings.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue == 1)
            {
                handler.intValue = 0;
                settings.ApplyModifiedProperties();
                Debug.LogWarning("TRIAD switched Active Input Handling to Input Manager. Restart the Unity editor once before pressing Play.");
            }
        }

        private static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("TRIAD Bootstrap").AddComponent<TriadBootstrap>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            EditorBuildSettings.scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }
    }
}
