#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Herramienta de editor de la tarea "Extensión del Player Character".
/// Menú Tarea > Configurar personaje Teto:
///  1. Importa a Teto y sus animaciones como Humanoid.
///  2. Crea los materiales URP con las texturas de Teto.
///  3. Construye la máquina de estados del Animator (PlayerCharacter.controller).
///  4. Coloca a Teto en el PlayerCharacter de la escena y asigna las referencias.
/// </summary>
public static class TetoSetup
{
    const string Root = "Assets/Character/Teto";
    const string ModelPath = Root + "/Teto_Clean.fbx";   // limpiado en Blender (1 malla, materiales unidos)
    // FBX original de Mixamo: tiene la pose de reposo correcta y la misma jerarquía de huesos
    // que los FBX de animación, así que sirve de avatar de origen para los clips.
    const string SourceRigPath = Root + "/Teto.fbx";
    const string AnimDir = Root + "/Animations";
    const string TexDir = Root + "/Textures";
    const string MatDir = Root + "/Materials";
    const string ControllerPath = "Assets/Character/ANimator/PlayerCharacter.controller";
    const string InputPath = "Assets/InputCharacter.inputactions";
    const string ScenePath = "Assets/Scenes/SampleScene.unity";

    struct MatInfo
    {
        public string tex; public Color col;
        public MatInfo(string t, float r, float g, float b) { tex = t; col = new Color(r, g, b, 1f); }
    }

    // Material i del modelo original (glTF) -> textura y color base (espacio lineal).
    static readonly MatInfo[] Mats =
    {
        new MatInfo(null, 0.00972f, 0.00972f, 0.01444f),
        new MatInfo(null, 0.05127f, 0.05448f, 0.07227f),
        new MatInfo(null, 0.03434f, 0.03071f, 0.04374f),
        new MatInfo(null, 0.90466f, 0.12744f, 0.2705f),
        new MatInfo(null, 0.7454f, 0.10224f, 0.22323f),
        new MatInfo(null, 0.42869f, 0.03689f, 0.09084f),
        new MatInfo("TwinDrill_0", 1.0f, 1.0f, 1.0f),
        new MatInfo(null, 0.45641f, 0.04092f, 0.11954f),
        new MatInfo(null, 0.03955f, 0.04374f, 0.05781f),
        new MatInfo(null, 0.01681f, 0.0185f, 0.02624f),
        new MatInfo("Skirt_Rose_1", 1.0f, 1.0f, 1.0f),
        new MatInfo("Skirt_Rose_1", 1.0f, 1.0f, 1.0f),
        new MatInfo("Skirt_Rose_1", 1.0f, 1.0f, 1.0f),
        new MatInfo("Skirt_Rose_1", 1.0f, 1.0f, 1.0f),
        new MatInfo(null, 0.02217f, 0.02416f, 0.0356f),
        new MatInfo("Coat_Color_2", 1.0f, 1.0f, 1.0f),
        new MatInfo("Coat_Color_2", 1.0f, 1.0f, 1.0f),
        new MatInfo(null, 0.97345f, 0.7913f, 0.73791f),
        new MatInfo("Coat_Color_2", 1.0f, 1.0f, 1.0f),
        new MatInfo("Coat_Color_2", 1.0f, 1.0f, 1.0f),
        new MatInfo("Coat_Color_2", 1.0f, 1.0f, 1.0f),
        new MatInfo("Coat_Color_2", 1.0f, 1.0f, 1.0f),
        new MatInfo("Coat_Color_2", 1.0f, 1.0f, 1.0f),
        new MatInfo("Arm_0401_3", 1.0f, 1.0f, 1.0f),
        new MatInfo(null, 0.97345f, 0.7913f, 0.73791f),
        new MatInfo(null, 0.02217f, 0.02122f, 0.0319f),
        new MatInfo(null, 0.7454f, 0.10224f, 0.22323f),
        new MatInfo(null, 0.00857f, 0.00857f, 0.0137f),
        new MatInfo(null, 0.7454f, 0.10224f, 0.22323f),
        new MatInfo(null, 0.52712f, 0.05951f, 0.13843f),
        new MatInfo("SafetyShorts_4", 1.0f, 1.0f, 1.0f),
        new MatInfo("Face_5", 1.0f, 1.0f, 1.0f),
        new MatInfo("Iris_6", 1.0f, 1.0f, 1.0f),
        new MatInfo(null, 0.997f, 0.951f, 0.914f),
        new MatInfo(null, 0.91f, 0.851f, 0.836f),
        new MatInfo("Jaw_7", 1.0f, 1.0f, 1.0f),
        new MatInfo("Face_5", 0.97345f, 0.94314f, 0.95084f),
        new MatInfo("Hair_Color_8", 1.0f, 1.0f, 1.0f),
        new MatInfo("Hair_Color_8", 1.0f, 1.0f, 1.0f),
        new MatInfo("Hair_Color_8", 1.0f, 1.0f, 1.0f),
        new MatInfo("Hands_Rose_9", 1.0f, 1.0f, 1.0f),
        new MatInfo("Headphones_10", 1.0f, 1.0f, 1.0f),
    };

    // Clips: archivo, nombre del clip, loop
    static readonly (string file, string clip, bool loop)[] Anims =
    {
        ("Teto_Idle.fbx", "Idle", true),
        ("Teto_Walking.fbx", "Walking", true),
        ("Teto_FastRun.fbx", "Running", true),
        ("Teto_Jump.fbx", "Jump", false),
    };

    static readonly System.Text.StringBuilder LogSb = new System.Text.StringBuilder();
    static void L(string msg)
    {
        Debug.Log("[TetoSetup] " + msg);
        LogSb.AppendLine(msg);
        Directory.CreateDirectory("Capturas");
        File.WriteAllText("Capturas/TetoSetup_log.txt", LogSb.ToString());
    }

    [MenuItem("Tarea/Configurar personaje Teto")]
    public static void SetupAll()
    {
        LogSb.Clear();
        ConfigureModel();
        ConfigureMaterials();
        var clips = ConfigureAnimations();
        var ctrl = BuildAnimator(clips);
        SetupScene(ctrl);
        L(" Listo: modelo, materiales, animaciones, Animator y escena configurados.");
    }

    // ---------------- 1. Modelo Humanoid ----------------
    static void ConfigureModel()
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importAnimation = false;
        mi.importCameras = false;   // el FBX trae una cámara que tapaba la cámara del juego
        mi.importLights = false;    // y una luz extra
        mi.SaveAndReimport();
        var avatar = GetAvatar();
        L($" Avatar de Teto: {(avatar != null ? avatar.name : "null")} valid={avatar != null && avatar.isValid} human={avatar != null && avatar.isHuman}");
    }

    // El CharacterController flota "skinWidth" sobre el suelo (medido: 8 cm).
    // Bajamos el modelo esa distancia, dejando 1,5 cm de margen para que en el punto
    // más bajo de la caminata la bota toque el suelo sin atravesarlo.
    const float WalkMargin = 0.015f;
    static Vector3 ModelOffset(CharacterController cc) => new Vector3(0f, -cc.skinWidth + WalkMargin, 0f);

    static Avatar GetAvatar() =>
        AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();

    // Avatar Humanoid del Teto.fbx original de Mixamo (solo se usa como referencia de los clips).
    static Avatar GetSourceAvatar()
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(SourceRigPath);
        if (mi.animationType != ModelImporterAnimationType.Human || mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel
            || mi.importCameras || mi.importLights || mi.importAnimation)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = false; mi.importCameras = false; mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(SourceRigPath).OfType<Avatar>().FirstOrDefault();
    }

    // ---------------- 2. Materiales ----------------
    static int GltfIndex(string fbxName)
    {
        if (fbxName == "material") return 0;
        if (fbxName.StartsWith("material_") && int.TryParse(fbxName.Substring(9), out int n)) return n;
        if (fbxName == "0401") return 23;
        if (fbxName == "face") return 31;
        if (fbxName == "eye") return 32;
        return -1;
    }

    // Orden de materiales de cada malla en el modelo original (glTF):
    // malla "Body" = materiales 0..30 y 37..41, malla "Face" = materiales 31..36.
    static readonly int[] BodyOrder = { 0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,37,38,39,40,41 };
    static readonly int[] FaceOrder = { 31,32,33,34,35,36 };

    // Teto_Clean.fbx viene de Blender con materiales nombrados:
    //   "Tex_<Nombre>"  -> usa la textura <Nombre>_N.png de la carpeta Textures
    //   "Col_RRGGBB"    -> color sólido (sRGB)
    static void ConfigureMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
        var mi = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        foreach (var id in mi.GetExternalObjectMap().Keys.ToList())
            if (id.type == typeof(Material)) mi.RemoveRemap(id);
        mi.SaveAndReimport();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);

        var names = new List<string>();
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials) if (m != null && !names.Contains(m.name)) names.Add(m.name);
        L($"Mallas: {model.GetComponentsInChildren<Renderer>(true).Length}, materiales: {names.Count}");

        var texFiles = Directory.GetFiles(TexDir, "*.png").Select(Path.GetFileNameWithoutExtension).ToList();
        // El modelo original usa materiales "unlit" (KHR_materials_unlit) y de doble cara.
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
        foreach (var n in names)
        {
            string path = $"{MatDir}/Teto_{n}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            Color c = Color.white; Texture2D tex = null;
            if (n.StartsWith("Tex_"))
            {
                string baseName = n.Substring(4);
                string file = texFiles.FirstOrDefault(f => f.StartsWith(baseName + "_"));
                if (file != null) tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{file}.png");
            }
            else if (n.StartsWith("Col_") && n.Length >= 10)
            {
                ColorUtility.TryParseHtmlString("#" + n.Substring(4, 6), out c);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);   // doble cara
            mat.doubleSidedGI = true;
            EditorUtility.SetDirty(mat);
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), mat);
            L($"  {n} -> {(tex ? tex.name : "#" + ColorUtility.ToHtmlStringRGB(c))}");
        }
        AssetDatabase.SaveAssets();
        mi.SaveAndReimport();
    }

    // ---------------- 3. Animaciones ----------------
    static Dictionary<string, AnimationClip> ConfigureAnimations()
    {
        var sourceAvatar = GetSourceAvatar();
        L($" Avatar de origen para los clips: {(sourceAvatar != null && sourceAvatar.isHuman ? sourceAvatar.name : "NO VÁLIDO")}");
        var result = new Dictionary<string, AnimationClip>();
        foreach (var a in Anims)
        {
            string path = $"{AnimDir}/{a.file}";
            var ai = (ModelImporter)AssetImporter.GetAtPath(path);
            ai.animationType = ModelImporterAnimationType.Human;
            // Los FBX de animación de Mixamo solo traen el esqueleto, sin pose de reposo:
            // si cada uno crea su avatar, Unity toma el primer fotograma como pose de referencia
            // y la caminata sale con las piernas juntas, cruzadas y hundidas en el suelo.
            // Por eso copian el avatar del Teto.fbx original (pose correcta, mismos huesos).
            ai.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            ai.sourceAvatar = sourceAvatar;
            ai.importAnimation = true;
            ai.materialImportMode = ModelImporterMaterialImportMode.None;
            ai.SaveAndReimport();

            var clipsDef = ai.defaultClipAnimations;
            foreach (var c in clipsDef)
            {
                c.name = a.clip;
                c.loopTime = a.loop;
                c.loopPose = a.loop;
                c.lockRootRotation = true;          // Bake Into Pose: rotación
                c.keepOriginalOrientation = true;
                c.lockRootPositionXZ = true;        // Bake Into Pose: XZ (anima en el sitio)
                c.keepOriginalPositionXZ = true;
                // En el salto la altura la pone la física (CharacterController),
                // por eso la Y de la animación NO se hornea en la pose.
                c.lockRootHeightY = a.loop;
                c.keepOriginalPositionY = a.loop;   // Based Upon: Original (medido: hunde menos los pies que "Feet")
                c.heightFromFeet = false;
            }
            ai.clipAnimations = clipsDef;
            ai.SaveAndReimport();

            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            result[a.clip] = clip;
            L($" Clip {a.clip}: {(clip != null ? clip.length.ToString("0.00") + " s" : "NO ENCONTRADO")}");
        }
        return result;
    }

    // ---------------- 4. Máquina de estados ----------------
    static void EnsureParam(AnimatorController c, string name, AnimatorControllerParameterType type, bool defBool = false)
    {
        var p = c.parameters.FirstOrDefault(x => x.name == name);
        if (p != null && p.type != type) { c.RemoveParameter(p); p = null; }
        if (p == null) c.AddParameter(new AnimatorControllerParameter { name = name, type = type, defaultBool = defBool });
    }

    static AnimatorStateTransition Link(AnimatorState from, AnimatorState to, float duration,
        params (AnimatorConditionMode mode, string param)[] conds)
    {
        var t = from.AddTransition(to);
        Setup(t, duration, conds);
        return t;
    }

    static void Setup(AnimatorStateTransition t, float duration, (AnimatorConditionMode mode, string param)[] conds)
    {
        t.hasExitTime = false;          // respuesta inmediata
        t.hasFixedDuration = true;
        t.duration = duration;
        t.exitTime = 0f;
        t.interruptionSource = TransitionInterruptionSource.None;
        foreach (var c in conds) t.AddCondition(c.mode, 0f, c.param);
    }

    static AnimatorController BuildAnimator(Dictionary<string, AnimationClip> clips)
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        EnsureParam(ctrl, "isWalking", AnimatorControllerParameterType.Bool);
        EnsureParam(ctrl, "isRunning", AnimatorControllerParameterType.Bool);
        EnsureParam(ctrl, "isGrounded", AnimatorControllerParameterType.Bool, true);
        EnsureParam(ctrl, "Jump", AnimatorControllerParameterType.Trigger);

        var sm = ctrl.layers[0].stateMachine;
        foreach (var t in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(t);
        foreach (var s in sm.states.ToArray()) sm.RemoveState(s.state);

        sm.entryPosition = new Vector3(40, 200, 0);
        sm.anyStatePosition = new Vector3(40, 40, 0);
        sm.exitPosition = new Vector3(800, 200, 0);

        var idle = sm.AddState("Idle", new Vector3(280, 200, 0));
        var walk = sm.AddState("Walk", new Vector3(520, 320, 0));
        var run = sm.AddState("Run", new Vector3(280, 420, 0));
        var jump = sm.AddState("Jump", new Vector3(520, 40, 0));
        idle.motion = clips["Idle"]; walk.motion = clips["Walking"];
        run.motion = clips["Running"]; jump.motion = clips["Jump"];
        sm.defaultState = idle;
        // Foot IK: los pies de Teto llegan a la posición exacta de la animación original
        foreach (var st in new[] { idle, walk, run }) st.iKOnFeet = true;

        var If = AnimatorConditionMode.If; var IfNot = AnimatorConditionMode.IfNot;
        Link(idle, walk, 0.15f, (If, "isWalking"), (IfNot, "isRunning"));
        Link(idle, run, 0.15f, (If, "isWalking"), (If, "isRunning"));
        Link(walk, idle, 0.15f, (IfNot, "isWalking"));
        Link(walk, run, 0.15f, (If, "isRunning"));
        Link(run, walk, 0.15f, (IfNot, "isRunning"), (If, "isWalking"));
        Link(run, idle, 0.15f, (IfNot, "isWalking"));

        var toJump = sm.AddAnyStateTransition(jump);
        Setup(toJump, 0.05f, new[] { (If, "Jump") });
        toJump.canTransitionToSelf = false;

        Link(jump, idle, 0.1f, (If, "isGrounded"), (IfNot, "isWalking"));
        Link(jump, walk, 0.1f, (If, "isGrounded"), (If, "isWalking"), (IfNot, "isRunning"));
        Link(jump, run, 0.1f, (If, "isGrounded"), (If, "isRunning"));

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // ---------------- 5. Escena ----------------
    static void SetupScene(AnimatorController ctrl)
    {
        AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceUpdate);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var pm = Object.FindFirstObjectByType<PlayerMovement>();
        var player = pm.gameObject;

        // Desactiva el modelo de clase y coloca a Teto.
        Transform teto = player.transform.Find("Teto");
        var tetoModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (teto != null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(teto.gameObject) != tetoModel)
        {
            Object.DestroyImmediate(teto.gameObject);   // quita la Teto antigua (42 mallas)
            teto = null;
        }
        foreach (Transform child in player.transform.Cast<Transform>().ToList())
            if (child != teto && child.GetComponentInChildren<Animator>(true) != null)
                child.gameObject.SetActive(false);

        if (teto == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            teto = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, player.transform)).transform;
            teto.name = "Teto";
        }
        teto.localPosition = Vector3.zero;
        teto.localRotation = Quaternion.identity;
        teto.localScale = Vector3.one;

        var anim = teto.GetComponent<Animator>();
        if (anim == null) anim = teto.gameObject.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.avatar = GetAvatar();
        anim.applyRootMotion = false;

        // Ajusta escala y CharacterController al tamaño de Teto.
        var rends = teto.GetComponentsInChildren<Renderer>(true);
        Bounds b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);
        float h = b.size.y;
        if (h > 3f || h < 0.8f)
        {
            float k = 1.6f / h;
            teto.localScale = Vector3.one * k;
            b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
            h = b.size.y;
        }
        var cc = player.GetComponent<CharacterController>();
        cc.height = h;
        cc.center = new Vector3(0f, h * 0.5f, 0f);
        cc.radius = 0.3f;
        teto.localPosition = ModelOffset(cc);   // pies de Teto apoyados en el suelo real
        L($" Altura de Teto: {h:0.00} m (escala {teto.localScale.x:0.###}), modelo en y={teto.localPosition.y:+0.000;-0.000}");

        // Referencias de PlayerMovement y PlayerInputReader.
        var so = new SerializedObject(pm);
        so.FindProperty("animator").objectReferenceValue = anim;
        so.ApplyModifiedPropertiesWithoutUndo();

        var refs = AssetDatabase.LoadAllAssetsAtPath(InputPath).OfType<InputActionReference>().ToList();
        InputActionReference Find(string n) => refs.FirstOrDefault(r => r.action != null && r.action.name == n);
        var reader = player.GetComponent<PlayerInputReader>();
        var ro = new SerializedObject(reader);
        ro.FindProperty("jumpAction").objectReferenceValue = Find("Jump");
        ro.FindProperty("sprintAction").objectReferenceValue = Find("Sprint");
        ro.ApplyModifiedPropertiesWithoutUndo();
        L($" Jump={Find("Jump") != null} Sprint={Find("Sprint") != null}");

        if (player.GetComponent<JumpDebugHUD>() == null) player.AddComponent<JumpDebugHUD>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
    }


    // ---------------- Diagnóstico de animaciones ----------------
    // Posa una copia de Teto en varios instantes de Walk/Run (modo edición),
    // mide cuánto baja la malla respecto a la raíz (el suelo del CharacterController)
    // y guarda fotos de frente y de lado en Capturas/Anim_*.png.
    [MenuItem("Tarea/Diagnóstico de animaciones")]
    public static void DiagnoseAnimations()
    {
        LogSb.Clear();
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var go = (GameObject)Object.Instantiate(prefab, new Vector3(500f, 0f, 500f), Quaternion.identity);
        go.hideFlags = HideFlags.DontSave;
        var anim = go.GetComponent<Animator>(); if (anim == null) anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl; anim.avatar = GetAvatar(); anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
        var camGo = new GameObject("TmpDiagCam"); camGo.hideFlags = HideFlags.DontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.82f, 0.85f, 0.9f);
        cam.orthographic = true; cam.orthographicSize = 0.85f;
        // suelo de referencia
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.hideFlags = HideFlags.DontSave;
        floor.transform.position = new Vector3(500f, -0.01f, 500f); floor.transform.localScale = new Vector3(3f, 0.02f, 3f);
        var baked = new Mesh();
        string[] states = { "Idle", "Walk", "Run" };
        var times = Enumerable.Range(0, 16).Select(i => i / 16f).ToArray();
        foreach (var st in states)
        {
            float worst = 0f, maxSep = 0f;
            foreach (var t in times)
            {
                anim.Rebind();
                anim.Play(st, 0, t);
                anim.Update(0f);
                smr.BakeMesh(baked, true);
                var m = smr.transform.localToWorldMatrix; float minY = float.MaxValue;
                foreach (var v in baked.vertices) minY = Mathf.Min(minY, m.MultiplyPoint3x4(v).y);
                float lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot).position.y;
                float rf = anim.GetBoneTransform(HumanBodyBones.RightFoot).position.y;
                float hip = anim.GetBoneTransform(HumanBodyBones.Hips).position.y;
                float sep = Mathf.Abs(anim.GetBoneTransform(HumanBodyBones.LeftFoot).position.z - anim.GetBoneTransform(HumanBodyBones.RightFoot).position.z);
                maxSep = Mathf.Max(maxSep, sep);
                worst = Mathf.Min(worst, minY);
                L($"{st} t={t:0.000}  malla min y={minY:+0.000;-0.000}  pieL={lf:0.000} pieR={rf:0.000} cadera={hip:0.000}");
                string id = $"{st}_{Mathf.RoundToInt(t * 1000):000}";
                if (Mathf.RoundToInt(t * 16) % 4 != 0) continue;   // fotos solo cada 1/4 de ciclo
                cam.transform.position = new Vector3(500f, 0.7f, 500f + 5f); cam.transform.LookAt(new Vector3(500f, 0.7f, 500f));
                Shoot(cam, $"Capturas/Anim_{id}_frente.png", 450, 600);
                cam.transform.position = new Vector3(500f + 5f, 0.7f, 500f); cam.transform.LookAt(new Vector3(500f, 0.7f, 500f));
                Shoot(cam, $"Capturas/Anim_{id}_lado.png", 450, 600);
            }
            L($"== {st}: punto más bajo de la malla = {worst:+0.000;-0.000} m (negativo = atraviesa el suelo), zancada máx = {maxSep:0.000} m");
        }
        Object.DestroyImmediate(baked); Object.DestroyImmediate(floor); Object.DestroyImmediate(camGo); Object.DestroyImmediate(go);
    }


    // ---------------- Medición en Play ----------------
    // Durante 8 s mide la distancia entre el punto más bajo de la malla de Teto
    // y el suelo real (raycast), separada por estado del Animator.
    static double measureEnd;
    static readonly Dictionary<string, Vector2> measure = new Dictionary<string, Vector2>();
    static Mesh measureMesh;

    [MenuItem("Tarea/Medir pies en Play (8 s)")]
    public static void MeasureFeetPlay()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Entra en Play primero"); return; }
        LogSb.Clear(); measure.Clear();
        measureMesh = new Mesh();
        measureEnd = EditorApplication.timeSinceStartup + 8.0;
        EditorApplication.update -= MeasureTick;
        EditorApplication.update += MeasureTick;
        L("Midiendo pies 8 s...");
    }

    static void MeasureTick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= MeasureTick; return; }
        var pm = Object.FindAnyObjectByType<PlayerMovement>();
        var anim = pm.GetComponentInChildren<Animator>();
        var smr = anim.GetComponentInChildren<SkinnedMeshRenderer>();
        smr.BakeMesh(measureMesh, true);
        var m = smr.transform.localToWorldMatrix; float minY = float.MaxValue;
        foreach (var v in measureMesh.vertices) minY = Mathf.Min(minY, m.MultiplyPoint3x4(v).y);
        float floorY = float.NaN;
        foreach (var h in Physics.RaycastAll(pm.transform.position + Vector3.up * 0.5f, Vector3.down, 5f))
            if (!(h.collider is CharacterController) && (float.IsNaN(floorY) || h.point.y > floorY)) floorY = h.point.y;
        var info = anim.GetCurrentAnimatorStateInfo(0);
        string st = info.IsName("Idle") ? "Idle" : info.IsName("Walk") ? "Walk" : info.IsName("Run") ? "Run" : info.IsName("Jump") ? "Jump" : "?";
        if (!float.IsNaN(floorY) && pm.IsGrounded && !anim.IsInTransition(0))
        {
            float d = minY - floorY;
            measure[st] = measure.TryGetValue(st, out var r) ? new Vector2(Mathf.Min(r.x, d), Mathf.Max(r.y, d)) : new Vector2(d, d);
        }
        if (EditorApplication.timeSinceStartup > measureEnd)
        {
            EditorApplication.update -= MeasureTick;
            L($"Raíz de Teto sobre el suelo: {anim.transform.position.y - floorY:+0.000;-0.000} m");
            foreach (var kv in measure)
                L($"== {kv.Key}: malla - suelo  min={kv.Value.x:+0.000;-0.000} m  max={kv.Value.y:+0.000;-0.000} m");
        }
    }

    [MenuItem("Tarea/Foto de Teto")]
    public static void PhotoTeto()
    {
        var pm = Object.FindFirstObjectByType<PlayerMovement>();
        var teto = pm.transform.Find("Teto");
        var rends = teto.GetComponentsInChildren<Renderer>();
        Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
        var go = new GameObject("TmpPhotoCam");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.82f, 0.85f, 0.9f);
        cam.fieldOfView = 30f;
        Vector3 fwd = teto.forward;
        cam.transform.position = b.center + fwd * (b.size.y * 2.2f) + Vector3.up * b.size.y * 0.1f;
        cam.transform.LookAt(b.center);
        Shoot(cam, "Capturas/Teto_frente.png");
        cam.transform.position = b.center - fwd * (b.size.y * 2.2f) + Vector3.up * b.size.y * 0.1f;
        cam.transform.LookAt(b.center);
        Shoot(cam, "Capturas/Teto_espalda.png");
        Object.DestroyImmediate(go);
    }

    static void Shoot(Camera cam, string file, int w = 900, int h = 1200)
    {
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        Directory.CreateDirectory("Capturas");
        File.WriteAllBytes(file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        L("Foto: " + file);
    }

    static EditorWindow capInspector;

    // Coloca el Animator y un Inspector flotante (con la transición Idle -> Walk)
    // en la mitad izquierda de la pantalla, para capturarlos sin que nada los tape.
    [MenuItem("Tarea/Preparar ventanas de captura")]
    public static void PrepareCaptureWindows()
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var animType = System.Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs");
        Selection.activeObject = ctrl;
        var aw = EditorWindow.GetWindow(animType);
        aw.position = new Rect(10, 80, 900, 860);
        aw.Show();

        var sm = ctrl.layers[0].stateMachine;
        var idle = sm.states.First(st => st.state.name == "Idle").state;
        var toWalk = idle.transitions.First(t => t.destinationState != null && t.destinationState.name == "Walk");

        var inspType = typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
        if (capInspector == null) capInspector = (EditorWindow)ScriptableObject.CreateInstance(inspType);
        capInspector.Show();
        capInspector.position = new Rect(920, 80, 430, 860);
        Selection.activeObject = toWalk;
        L("Ventanas de captura preparadas");
    }

    [MenuItem("Tarea/Capturar zona izquierda")]
    public static void CaptureLeft()
    {
        float s = EditorGUIUtility.pixelsPerPoint;
        CaptureRect(new Rect(0, 40, 1360f / s, 920f / s), $"Capturas/Zona_{System.DateTime.Now:HHmmss}.png");
    }

    [MenuItem("Tarea/Cerrar ventanas de captura")]
    public static void CloseCaptureWindows()
    {
        if (capInspector != null) { capInspector.Close(); capInspector = null; }
    }

    // Ajusta la cámara orbital (Cinemachine) a la altura de Teto (~1.34 m).
    // El proyecto de clase estaba configurado para un personaje de ~2 m.
    [MenuItem("Tarea/Ajustar cámara a Teto")]
    public static void FitCamera()
    {
        // Quita la cámara y la luz que venían dentro del FBX de Teto.
        var mi = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        if (mi.importCameras || mi.importLights)
        {
            mi.importCameras = false; mi.importLights = false;
            mi.SaveAndReimport();
            L("FBX de Teto reimportado sin cámara ni luz");
        }
        var pm = Object.FindFirstObjectByType<PlayerMovement>();
        var cc = pm.GetComponent<CharacterController>();
        float h = cc.height;                          // altura de Teto
        var teto = pm.transform.Find("Teto");
        if (teto != null) { Undo.RecordObject(teto, "Ajustar Teto"); teto.localPosition = ModelOffset(cc); }
        var target = pm.transform.Find("CameraTarget");
        Undo.RecordObject(target, "Ajustar cámara");
        target.localPosition = new Vector3(0f, h * 0.85f, 0f);   // a la altura de la cabeza

        var orbital = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>();
        var so = new SerializedObject(orbital);
        void Orbit(string name, float radius, float height)
        {
            var o = so.FindProperty("Orbits").FindPropertyRelative(name);
            o.FindPropertyRelative("Radius").floatValue = radius;
            o.FindPropertyRelative("Height").floatValue = height;
        }
        Orbit("Top", 1.5f, 1.8f);       // vista desde arriba
        Orbit("Center", 3.0f, 0.35f);   // vista normal, un poco por encima de la cabeza
        Orbit("Bottom", 2.0f, -0.6f);   // vista desde abajo
        so.FindProperty("Radius").floatValue = 3.2f;   // radio de la órbita esférica (Orbit Style: Sphere)
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(pm.gameObject.scene);
        EditorSceneManager.SaveScene(pm.gameObject.scene);
        L($"Cámara ajustada: CameraTarget y={target.localPosition.y:0.00} m");
    }

    [MenuItem("Tarea/Diagnóstico de cámara")]
    public static void Diagnose()
    {
        var pm = Object.FindFirstObjectByType<PlayerMovement>();
        var anim = pm.GetComponentInChildren<Animator>();
        var t = pm.transform.Find("CameraTarget");
        float foot = anim.GetBoneTransform(HumanBodyBones.LeftFoot).position.y;
        float head = anim.GetBoneTransform(HumanBodyBones.Head).position.y;
        var cam = Camera.main.transform;
        L($"Player y={pm.transform.position.y:0.00} pie={foot:0.00} cabeza={head:0.00} CameraTarget={t.position.y:0.00} " +
          $"teto local={anim.transform.localPosition} cam={cam.position} dist={Vector3.Distance(cam.position, t.position):0.00}");
    }

    // ---------------- Capturas para el informe ----------------
    [MenuItem("Tarea/Capturar ventana Animator")]
    public static void CaptureAnimator()
    {
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var type = System.Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs");
        var w = EditorWindow.GetWindow(type);
        w.Show(); w.Focus();
        int frames = 30;
        EditorApplication.CallbackFunction cb = null;
        cb = () =>
        {
            w.Repaint();
            if (--frames > 0) return;
            EditorApplication.update -= cb;
            CaptureRect(w.position, "Capturas/Animator.png");
        };
        EditorApplication.update += cb;
    }

    [MenuItem("Tarea/Capturar editor completo")]
    public static void CaptureEditor()
    {
        CaptureRect(EditorGUIUtility.GetMainWindowPosition(), $"Capturas/Editor_{System.DateTime.Now:HHmmss}.png");
    }

    [MenuItem("Tarea/Capturar Game View (en Play)")]
    public static void CaptureGame()
    {
        Directory.CreateDirectory("Capturas");
        string f = $"Capturas/Game_{System.DateTime.Now:HHmmss}.png";
        ScreenCapture.CaptureScreenshot(f);
        L(" Captura de Game View: " + f);
    }

    static void CaptureRect(Rect pos, string file)
    {
        float s = EditorGUIUtility.pixelsPerPoint;
        int w = Mathf.RoundToInt(pos.width * s), h = Mathf.RoundToInt(pos.height * s);
        var cols = UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(new Vector2(pos.x * s, pos.y * s), w, h);
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.SetPixels(cols); tex.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllBytes(file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        L($" Captura guardada: {file} ({w}x{h})");
    }
}
#endif
