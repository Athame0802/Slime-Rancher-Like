using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlimePrototype.Editor
{
    public static class SlimePrototypeSceneMenu
    {
        internal static readonly SlimeExpression[] Expressions = (SlimeExpression[])Enum.GetValues(typeof(SlimeExpression));

        [MenuItem("Tools/Slime Prototype/Create 400 Slime Test Scene")]
        static void CreateCrowdScene()
        {
            if (Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("400 Slime Performance Test");
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.transform.position = new Vector3(14.25f, 22, 48);
            camera.transform.LookAt(new Vector3(14.25f, 0.5f, 14.25f));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.12f, 0.16f);
            camera.fieldOfView = 55;
            camera.farClipPlane = 100;
            for (int i = 0; i < 400; i++)
            {
                var slime = new GameObject("Slime " + i);
                slime.transform.SetParent(root.transform, false);
                slime.transform.localPosition = new Vector3((i % 20) * 1.5f, 0, (i / 20) * 1.5f);
                var visual = new GameObject("Body");
                visual.transform.SetParent(slime.transform, false);
                var body = visual.AddComponent<SlimePrototypeBody>();
                body.viewCamera = camera;
                body.bodyColor = Color.HSVToRGB((i * 0.618034f) % 1f, 0.65f, 0.95f);
                body.expression = Expressions[i % Expressions.Length];
                slime.AddComponent<SlimePrototypeDemo>().body = body;
            }
            var light = new GameObject("Key Light", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            light.transform.rotation = Quaternion.Euler(35, 155, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
            Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("Tools/Slime Prototype/Create Demo Scene")]
        static void CreateDemoScene()
        {
            if (Application.isPlaying) return;
            if (Shader.Find("Universal Render Pipeline/Lit") == null)
            {
                EditorUtility.DisplayDialog("Slime Prototype", "URP 프로젝트에서 실행해 주세요.", "확인");
                return;
            }
            // Let Unity offer to save existing scene edits before opening a NEW scene.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Slime Prototype");
            var visual = new GameObject("Body - select for manual pose");
            visual.transform.SetParent(root.transform, false);
            var body = visual.AddComponent<SlimePrototypeBody>();
            var demo = root.AddComponent<SlimePrototypeDemo>();
            demo.body = body;

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.transform.position = new Vector3(0.25f, 1.2f, 3.5f);
            camera.transform.LookAt(new Vector3(0.15f, 0.8f, 0));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.12f, 0.16f);
            camera.fieldOfView = 42;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 20;

            var lightObject = new GameObject("Key Light", typeof(Light));
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            light.transform.rotation = Quaternion.Euler(35, 155, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);

            Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Slime Prototype: Play를 누르면 점프/착지/당김이 반복됩니다. 선택한 루트의 Inspector 버튼으로 개별 테스트할 수 있습니다.");
        }
    }

    [CustomEditor(typeof(SlimePrototypeDemo))]
    public sealed class SlimePrototypeDemoInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Play 모드에서 버튼을 사용하세요. Manual Pose 후 자식 Body의 슬라이더를 조절할 수 있습니다. 실제 물리 시뮬레이션은 포함하지 않습니다.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                var demo = (SlimePrototypeDemo)target;
                if (GUILayout.Button("Jump / 점프 + 착지")) demo.TestJump();
                if (GUILayout.Button("Land / 눌림 + 복원")) demo.TestLanding();
                if (GUILayout.Button("Pull / 당김 + 복원")) demo.TestPull();
                if (GUILayout.Button("Manual Pose / 수동 조절")) demo.ManualPose();
                if (GUILayout.Button("Auto Cycle / 자동 반복")) demo.RunCycle();
            }
        }
    }

    [CustomEditor(typeof(SlimePrototypeBody))]
    public sealed class SlimePrototypeBodyInspector : UnityEditor.Editor
    {
        static readonly string[] ExpressionLabels = Array.ConvertAll(SlimePrototypeSceneMenu.Expressions, ExpressionLabel);

        internal static string ExpressionLabel(SlimeExpression expression) => expression switch
        {
            SlimeExpression.Neutral => "평온",
            SlimeExpression.Happy => "기쁨",
            SlimeExpression.Surprised => "깜짝 놀람",
            SlimeExpression.Angry => "화남",
            SlimeExpression.Sleepy => "졸림",
            SlimeExpression.Focused => "집중",
            SlimeExpression.Chewing => "냠냠",
            SlimeExpression.Calling => "부르기",
            SlimeExpression.Pleased => "만족",
            SlimeExpression.Curious => "호기심",
            SlimeExpression.Excited => "신남",
            SlimeExpression.Hungry => "배고픔",
            SlimeExpression.Eager => "기대",
            SlimeExpression.Worried => "걱정",
            SlimeExpression.Teary => "울먹임",
            SlimeExpression.Bashful => "수줍음",
            SlimeExpression.Determined => "으쌰",
            SlimeExpression.Dizzy => "어질어질",
            SlimeExpression.Relieved => "안도",
            SlimeExpression.Playful => "장난기",
            _ => expression.ToString()
        };

        void OnEnable() => ((SlimePrototypeBody)target).RefreshEditorPreview();

        public override void OnInspectorGUI()
        {
            var body = (SlimePrototypeBody)target;
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck()) body.RefreshEditorPreview();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Body Width와 Rest Height로 폭과 높이를 조절합니다. Glide가 높으면 몸이 낮아지고 밑부분이 넓어집니다. Pull은 몸통 하단을 가장 많이 늘립니다.", MessageType.Info);
            EditorGUILayout.HelpBox("Face layout에서 눈 간격과 눈·입 위치를 조절합니다. 몸통 가장자리에서는 가로 이동이 제한됩니다.", MessageType.Info);
            EditorGUILayout.LabelField("Accessories / 장신구 부착 지점", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("머리 부착 지점 추가")) AddSocket(body, SlimeAttachmentAnchor.Head);
                if (GUILayout.Button("등 부착 지점 추가")) AddSocket(body, SlimeAttachmentAnchor.Back);
            }
            EditorGUILayout.HelpBox("생성된 Socket 아래에 장신구 프리팹을 자식으로 넣으세요. 장신구는 형태를 유지하며 부착 위치와 방향을 따라갑니다.", MessageType.Info);
            EditorGUILayout.LabelField("Expression presets / 표정 선택", EditorStyles.boldLabel);
            var expressions = SlimePrototypeSceneMenu.Expressions;
            int current = Array.IndexOf(expressions, body.expression);
            int chosen = GUILayout.SelectionGrid(current, ExpressionLabels, 4);
            if (chosen >= 0 && chosen != current) ApplyExpression(body, expressions[chosen]);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
                if (GUILayout.Button("깜빡임")) body.Blink();
        }

        static void AddSocket(SlimePrototypeBody body, SlimeAttachmentAnchor anchor)
        {
            var socket = new GameObject(anchor == SlimeAttachmentAnchor.Head ? "Head Socket" : "Back Socket");
            Undo.RegisterCreatedObjectUndo(socket, "Add slime accessory socket");
            socket.transform.SetParent(body.transform, false);
            var attachment = Undo.AddComponent<SlimeAttachment>(socket);
            attachment.body = body;
            attachment.anchor = anchor;
            attachment.Refresh();
            Selection.activeGameObject = socket;
        }

        static void ApplyExpression(SlimePrototypeBody body, SlimeExpression expression)
        {
            Undo.RecordObject(body, "Change slime expression");
            body.SetExpression(expression);
            body.RefreshEditorPreview();
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            EditorUtility.SetDirty(body);
        }
    }
}
