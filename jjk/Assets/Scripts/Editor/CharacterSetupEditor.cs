using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Editor utilitário para configurar modelos de personagens do Mixamo.
/// Menu: JJK → Configurar Gojo
/// - Configura import dos FBX como Humanoid
/// - Cria AnimatorController com Blend Tree (Idle/Walk/Run) + Jump + Turns
/// </summary>
public class CharacterSetupEditor
{
    [MenuItem("JJK/Configurar Gojo")]
    public static void SetupGojo()
    {
        ReimportModels();
        CreateAnimatorController();
        Debug.Log("[JJK] Setup do Gojo concluído!");
    }

    // =========================================================
    // REIMPORT — configura FBX como Humanoid
    // =========================================================

    private static void ReimportModels()
    {
        string[] fbxPaths = {
            "Assets/Models/Gojo/Gojo.fbx",
            "Assets/Models/Gojo/Animations/Walking.fbx",
            "Assets/Models/Gojo/Animations/Fast Run.fbx",
            "Assets/Models/Gojo/Animations/Jumping.fbx",
            "Assets/Models/Gojo/Animations/Punch Combo.fbx",
            "Assets/Models/Gojo/Animations/Left Turn.fbx",
            "Assets/Models/Gojo/Animations/Right Turn.fbx",
        };

        foreach (string path in fbxPaths)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[JJK] FBX não encontrado: {path}");
                continue;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

            // Loop em locomoção e turns, sem loop em Punch e Jumping
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            bool shouldLoop = !path.Contains("Punch") && !path.Contains("Jumping");
            foreach (var clip in clips)
            {
                clip.loopTime = shouldLoop;
            }
            importer.clipAnimations = clips;

            importer.SaveAndReimport();
            Debug.Log($"[JJK] Importado como Humanoid: {path} (loop={shouldLoop})");
        }
    }

    // =========================================================
    // ANIMATOR CONTROLLER
    // =========================================================

    private static void CreateAnimatorController()
    {
        string controllerPath = "Assets/Animations/GojoAnimator.controller";

        if (!AssetDatabase.IsValidFolder("Assets/Animations"))
            AssetDatabase.CreateFolder("Assets", "Animations");

        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        // Parâmetros
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("TurnDirection", AnimatorControllerParameterType.Float);

        var rootStateMachine = controller.layers[0].stateMachine;

        // ---- Blend Tree 2D: locomoção + direção ----
        // Usa FreeformCartesian2D: Speed (frente/trás) x TurnDirection (esquerda/direita)
        BlendTree blendTree;
        var locomotionState = controller.CreateBlendTreeInController("Locomotion", out blendTree);
        blendTree.blendParameter = "Speed";
        blendTree.blendParameterY = "TurnDirection";
        blendTree.blendType = BlendTreeType.FreeformCartesian2D;

        var idleClip = LoadAnimationClip("Assets/Models/Gojo/Gojo.fbx");
        var walkClip = LoadAnimationClip("Assets/Models/Gojo/Animations/Walking.fbx");
        var runClip = LoadAnimationClip("Assets/Models/Gojo/Animations/Fast Run.fbx");
        var leftTurnClip = LoadAnimationClip("Assets/Models/Gojo/Animations/Left Turn.fbx");
        var rightTurnClip = LoadAnimationClip("Assets/Models/Gojo/Animations/Right Turn.fbx");

        // Centro: idle
        if (idleClip != null) blendTree.AddChild(idleClip, new Vector2(0f, 0f));
        // Frente: walk e run
        if (walkClip != null) blendTree.AddChild(walkClip, new Vector2(0.5f, 0f));
        if (runClip != null) blendTree.AddChild(runClip, new Vector2(1f, 0f));
        // Turns (enquanto anda)
        if (leftTurnClip != null)
        {
            blendTree.AddChild(leftTurnClip, new Vector2(0.3f, -0.5f));
        }
        if (rightTurnClip != null)
        {
            blendTree.AddChild(rightTurnClip, new Vector2(0.3f, 0.5f));
        }

        rootStateMachine.defaultState = locomotionState;

        // ---- Jump ----
        var jumpClip = LoadAnimationClip("Assets/Models/Gojo/Animations/Jumping.fbx");
        if (jumpClip != null)
        {
            var jumpState = rootStateMachine.AddState("Jump");
            jumpState.motion = jumpClip;

            // Locomotion → Jump (transição instantânea)
            var toJump = locomotionState.AddTransition(jumpState);
            toJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            toJump.hasExitTime = false;
            toJump.duration = 0f;

            // Jump → Locomotion (quando animação termina)
            var toLocomotion = jumpState.AddTransition(locomotionState);
            toLocomotion.hasExitTime = true;
            toLocomotion.exitTime = 0.8f;
            toLocomotion.duration = 0.1f;
        }

        AssetDatabase.SaveAssets();
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = controller;

        Debug.Log($"[JJK] AnimatorController criado: {controllerPath}");
    }

    private static AnimationClip LoadAnimationClip(string path)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        foreach (var asset in assets)
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        }
        Debug.LogWarning($"[JJK] Clip de animação não encontrado: {path}");
        return null;
    }
}
