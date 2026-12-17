#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using Lumen.Networking;
using Lumen.Runtime;
using Lumen.World;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SessionState = UnityEditor.SessionState;

namespace Lumen.Editor
{
    public sealed class IntelXeSSBuildNotices : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64) return;
            string source = Path.Combine(Application.dataPath, "Plugins", "XeSS");
            if (!File.Exists(Path.Combine(source, "XeSSRenderingPlugin.dll"))) return;

            string destination = Path.Combine(Path.GetDirectoryName(report.summary.outputPath), "ThirdPartyNotices", "Intel-XeSS");
            Directory.CreateDirectory(destination);
            foreach (string notice in new[] { "Intel-Unity-Plugin-LICENSE.txt", "Intel-XeSS-SDK-LICENSE.txt", "Intel-XeSS-SDK-Third-Party.txt" })
                File.Copy(Path.Combine(source, notice), Path.Combine(destination, notice), true);
        }
    }

    [InitializeOnLoad]
    public static class LumenProjectBuilder
    {
        public const string ScenePath = "Assets/Lumen/Generated/Academy.unity";
        public const string PrefabPath = "Assets/Lumen/Resources/Generated/Explorer.prefab";
        private const string PreparedKey = "Lumen.Native.Prepared";

        static LumenProjectBuilder() { EditorApplication.delayCall += AutoPrepare; }

        private static void AutoPrepare()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(PreparedKey, false) || File.Exists(ScenePath)) return;
            SessionState.SetBool(PreparedKey, true);
            try { Prepare(); }
            catch (Exception exception) { Debug.LogException(exception); SessionState.SetBool(PreparedKey, false); }
        }

        [MenuItem("Numerion/Prepare Academy")]
        public static void Prepare()
        {
            EnsureFolder("Assets/Lumen/Generated"); EnsureFolder("Assets/Lumen/Resources/Generated");
            HDRPProjectSetup.Configure();
            SyntyAcademySetup.Configure();
            NativeXRSetup.Configure();
            ConfigurePlayer();
            GameObject prefab = PreparePrefab();
            var previousScene = SceneManager.GetActiveScene();
            bool replaceScene = Application.isBatchMode || (string.IsNullOrEmpty(previousScene.path) && !previousScene.isDirty);
            if (!replaceScene && string.IsNullOrEmpty(previousScene.path))
                throw new InvalidOperationException("Pred prípravou akadémie ulož svoju rozpracovanú scénu.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, replaceScene ? NewSceneMode.Single : NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var root = new GameObject("LUMEN · Akadémia objavov");
            root.AddComponent<LumenGame>().ExplorerPrefab = prefab;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (!replaceScene) EditorSceneManager.CloseScene(scene, true);
            if (!replaceScene && previousScene.IsValid()) SceneManager.SetActiveScene(previousScene);
            if (!replaceScene && !Application.isBatchMode && previousScene.IsValid() && !previousScene.isDirty)
                EditorSceneManager.OpenScene(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("LUMEN_READY: Academy scene, registered network prefab, HDRP, DXR and 4K import settings prepared.");
        }

        private static GameObject PreparePrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null && existing.GetComponent<NetworkObject>() != null && existing.GetComponent<NetworkExplorer>() != null)
            { ExplorerPhysics.Configure(existing.GetComponent<CharacterController>()); ValidateAndSavePrefabHash(existing); return existing; }
            var go = new GameObject("Lumen Network Explorer");
            var capsule = go.AddComponent<CharacterController>();
            ExplorerPhysics.Configure(capsule);
            go.AddComponent<NetworkObject>(); go.AddComponent<NetworkExplorer>();
            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            ValidateAndSavePrefabHash(prefab); return prefab;
        }

        private static void ValidateAndSavePrefabHash(GameObject prefab)
        {
            var networkObject = prefab.GetComponent<NetworkObject>();
            // NGO's real validator derives the hash from the imported prefab GUID and stable local file ID.
            var validate = typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (validate == null) throw new InvalidOperationException("NGO prefab validator is unavailable.");
            validate.Invoke(networkObject, null);
            var serialized = new SerializedObject(networkObject);
            var hash = serialized.FindProperty("GlobalObjectIdHash");
            if (hash == null || hash.longValue == 0) throw new InvalidOperationException("The imported player prefab has no valid NGO hash.");
            EditorUtility.SetDirty(networkObject); PrefabUtility.SavePrefabAsset(prefab); AssetDatabase.SaveAssets();
            Debug.Log("LUMEN_PREFAB_HASH: " + hash.longValue);
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Lumen Academy";
            PlayerSettings.productName = "Numerion";
            PlayerSettings.bundleVersion = "0.66.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "sk.lumen.academy");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.runInBackground = true;
            // OnlineAcademyClient permits plain HTTP only for loopback and private LAN addresses.
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // OpenXR requires the Input System; do not rely on the obsolete Input manager.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = settings.FindProperty("activeInputHandler");
            if (input != null) { input.intValue = 1; settings.ApplyModifiedPropertiesWithoutUndo(); }
            QualitySettings.vSyncCount = 0;
            Time.fixedDeltaTime = 1f / NetworkMovement.SimulationRate;
        }

        [MenuItem("Numerion/Build Windows Player")]
        public static void BuildWindows()
        {
            LobbyLaneValidation.Run();
            Validate();
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Windows"));
            Directory.CreateDirectory(root);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath }, locationPathName = Path.Combine(root, "LumenAcademy.exe"),
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("LUMEN build failed: " + report.summary.result + ", errors: " + report.summary.totalErrors);
            Debug.Log("LUMEN_BUILD_SUCCEEDED: " + root);
        }

        [MenuItem("Numerion/Validate Academy")]
        public static void Validate()
        {
            CurriculumValidation.Run();
            TeacherGradebookValidation.Run();
            Prepare();
            WardrobeValidation.Run();
            ProfileValidation.Run();
            AvatarCraftValidation.Run();
            SurveyorCraftValidation.Run();
            SharedPeerPlaybackValidation.Run();
            OnlineInterfaceValidation.Run();
            OfflineFieldExpeditionValidation.Run();
            SimpleUiValidation.Run();
            OfflineTrainerValidation.Run();
            OfflineJourneyValidation.Run();
            EmoteExperienceValidation.Run();
            ValidateImmersion();
            ValidatePetExperience();
            PersistenceValidation.Run();
            UiLayoutValidation.Run();
            ChatValidation.Run();
            ScrollValidation.Run();
            ValidateSocialCampus();
            NavigationValidation.Run();
            ValidateLivingCampus();
            var layout = AcademyWorld.Build(true);
            WorldPlacementValidation.Validate(layout);
            AcademyRouteValidation.Validate(layout);
            CloudRaceValidation.Run();
            TargetRangeValidation.Run();
            ValidateActivityZones();
            KartAudioValidation.Run();
            ActivityScoreValidation.Run();
            MapValidation.Validate(layout);
            if (layout.Root.GetComponentsInChildren<Renderer>(true).Length != 0)
                throw new InvalidOperationException("Headless world allocated renderers.");
            if (layout.Stations.Count < 12 || layout.Collectibles.Count < 18 || layout.ParkourPlatforms.Count != 9)
                throw new InvalidOperationException("Academy content is incomplete.");
            var controller = new GameObject("Physics validator").AddComponent<CharacterController>();
            ExplorerPhysics.Configure(controller);
            controller.transform.position = layout.SpawnPosition + Vector3.up;
            Physics.SyncTransforms();
            if (!Physics.Raycast(controller.transform.position, Vector3.down, 4))
                throw new InvalidOperationException("No physical floor beneath the spawn.");
            UnityEngine.Object.DestroyImmediate(controller.gameObject);
            UnityEngine.Object.DestroyImmediate(layout.Root);
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<NetworkExplorer>())
                throw new InvalidOperationException("Network prefab is missing its player behaviour.");
            Debug.Log("LUMEN_VALIDATION_PASSED: headless colliders, six subjects, collectibles, course and network prefab.");
        }

        public static void ValidateActivityZones()
        {
            PulseArenaWorldValidation.Run();
            PulseArenaGameplayValidation.Run();
            WildWorldValidation.Run();
        }

        [MenuItem("Numerion/Validate Living Campus and First Steps")]
        public static void ValidateLivingCampus()
        {
            var failures = new System.Collections.Generic.List<Exception>();
            foreach (Action check in new Action[] { NpcLifeValidation.Run, WorldLifeValidation.Run, TutorialValidation.Run, CameraCollisionValidation.Run, ModalFocusValidation.Run })
            {
                try { check(); }
                catch (Exception error) { failures.Add(error); Debug.LogException(error); }
            }
            if (failures.Count > 0) throw new AggregateException("Living campus validation failed.", failures);
        }

        [MenuItem("Numerion/Validate Speech, Map and Expedition Interactions")]
        public static void ValidateSocialCampus()
        {
            var failures=new System.Collections.Generic.List<Exception>();
            foreach(Action check in new Action[]{ScrollInteractionValidation.Run,ExpeditionJournalValidation.Run,
                ExpeditionUiValidation.Run,MapExperienceValidation.Run,MapPlacesUiValidation.Run,NpcSpeechValidation.Run})
            {
                try{check();}catch(Exception error){failures.Add(error);Debug.LogException(error);}
            }
            if(failures.Count>0)throw new AggregateException("Social campus validation failed.",failures);
        }

        [MenuItem("Numerion/Validate Companion Life, Battles and Mobile Controls")]
        public static void ValidatePetExperience()
        {
            var failures=new System.Collections.Generic.List<Exception>();
            foreach(Action check in new Action[]{WildlifeValidation.Run,CompanionLifeValidation.Run,BattlePresentationValidation.Run,MobileControlValidation.Run})
            {
                try{check();}catch(Exception error){failures.Add(error);Debug.LogException(error);}
            }
            if(failures.Count>0)throw new AggregateException("Companion experience validation failed.",failures);
        }

        [MenuItem("Numerion/Validate World, Residents and Presentation")]
        public static void ValidateImmersion()
        {
            var failures=new System.Collections.Generic.List<Exception>();
            foreach(Action check in new Action[]{PetAnimationValidation.Run,BattleEffectsValidation.Run,AtmosphereValidation.Run,ResidentAudioValidation.Run,MobileExperienceValidation.Run})
            {
                try{check();}catch(Exception error){failures.Add(error);Debug.LogException(error);}
            }
            if(failures.Count>0)throw new AggregateException("World presentation validation failed.",failures);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
#endif
