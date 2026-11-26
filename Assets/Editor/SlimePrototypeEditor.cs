using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlimePrototype.Editor
{
    public static class SlimePrototypeSceneMenu
    {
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
                body.expression = (SlimeExpression)(i % 5);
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
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Body Width: 몸통 폭 / Top Taper: 높일수록 위가 뾰족 / Base Roundness: 낮출수록 밑이 넓고 평평해집니다. Play 모드에서 형태와 표정을 확인하세요. Play 중 변경한 값은 종료 시 되돌아갑니다.", MessageType.Info);
            EditorGUILayout.HelpBox("Face layout에서 눈 간격, 눈 전체의 가로·세로 위치, 입의 가로·세로 위치를 조절합니다. 눈의 반짝임과 혀도 함께 이동하며, 몸통 가장자리에서는 간격과 가로 이동이 자동 제한됩니다.", MessageType.Info);
            var body = (SlimePrototypeBody)target;
            EditorGUILayout.LabelField("Accessories / 장신구 부착 지점", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("머리 부착 지점 추가")) AddSocket(body, SlimeAttachmentAnchor.Head);
                if (GUILayout.Button("등 부착 지점 추가")) AddSocket(body, SlimeAttachmentAnchor.Back);
            }
            EditorGUILayout.HelpBox("생성된 Socket 아래에 장신구 프리팹을 자식으로 넣으세요. 장신구는 형태를 유지하며 부착 위치와 방향을 따라갑니다.", MessageType.Info);
            EditorGUILayout.LabelField("Expression presets / 표정 선택", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                ExpressionButton(body, "기본", SlimeExpression.Neutral);
                ExpressionButton(body, "기쁨", SlimeExpression.Happy);
                ExpressionButton(body, "놀람", SlimeExpression.Surprised);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                ExpressionButton(body, "화남", SlimeExpression.Angry);
                ExpressionButton(body, "졸림", SlimeExpression.Sleepy);
                using (new EditorGUI.DisabledScope(!Application.isPlaying))
                    if (GUILayout.Button("깜빡임")) body.Blink();
            }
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

        static void ExpressionButton(SlimePrototypeBody body, string label, SlimeExpression expression)
        {
            if (!GUILayout.Button(label)) return;
            Undo.RecordObject(body, "Change slime expression");
            body.SetExpression(expression);
            EditorUtility.SetDirty(body);
        }
    }
}
