using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SlimeRancher.EditorTools
{
    internal static class EmberglassEncounterBuilder
    {
        const string Art = "Assets/00.Main/02.Art/Models/EmberglassCanyon/";
        const string Systems = "Emberglass encounters";
        static readonly (int Detail, Vector3 Position, float Offset)[] Vents =
        {
            (1, new(15.1f, 0f, -6.14f), 0f),
            (2, new(31.85f, -1.8f, 4.65f), 3f),
            (3, new(37.8f, -1.8f, -5.30f), 6f),
            (4, new(43.65f, -1.8f, 4.27f), 9f),
            (5, new(77.8f, 2.3f, -5.02f), 3f)
        };

        internal static void Install(Transform canyon)
        {
            var old = canyon.Find(Systems);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var authored = canyon.GetComponentsInChildren<Transform>(true);
            Transform Marker(string name) => authored.Single(t => t.name == name);

            var root = Node(canyon, Systems, Vector3.zero);
            var controller = root.gameObject.AddComponent<EmberglassCanyon>();
            var data = new SerializedObject(controller);
            var palette = AssetDatabase.LoadAllAssetsAtPath(Art + "Emberglass Palette.mat").OfType<Material>()
                .ToDictionary(m => m.name);
            var iron = palette["Emberglass_Iron"];
            var brass = palette["Emberglass_Brass"];
            var lamp = palette["Emberglass_Seam"];
            var smoke = MaterialFor("Emberglass Vent Plume", Resources.Load<Shader>("Workshop/ConstructionDust"));
            var heat = MaterialFor("Emberglass Heat Veil", Resources.Load<Shader>("Workshop/EmberglassHeatVeil"));
            var vents = data.FindProperty("vents");
            vents.arraySize = Vents.Length;
            for (int i = 0; i < Vents.Length; i++)
            {
                var (detail, position, offset) = Vents[i];
                var vent = Node(root, "Timed ground vent " + (i + 1), position);
                var entry = vents.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("opening").objectReferenceValue = vent;
                entry.FindPropertyRelative("fissure").objectReferenceValue =
                    Marker($"Detail_Crucible_vent_{detail}_fracture").GetComponent<Renderer>();
                entry.FindPropertyRelative("plume").objectReferenceValue = VentFX(vent, smoke);
                entry.FindPropertyRelative("offset").floatValue = offset;
            }

            var wheelMesh = ValveWheelMesh();
            var wheels = new Transform[2];
            var lamps = new Renderer[2];
            for (int i = 0; i < wheels.Length; i++)
            {
                var marker = Marker(i == 0 ? "Mechanism_C3_NorthValve" : "Mechanism_C3_SouthValve");
                var baseNode = Node(root, i == 0 ? "North pressure valve" : "South pressure valve",
                    root.InverseTransformPoint(marker.position));
                baseNode.rotation = Quaternion.Euler(0, i == 0 ? 180f : 35f, 0);
                Solid(baseNode, "Valve pedestal", PrimitiveType.Cylinder, new Vector3(0, .38f, 0),
                    new Vector3(.24f, .38f, .24f), iron);
                var pivot = Node(baseNode, "Valve wheel pivot", new Vector3(0, .85f, 0));
                wheels[i] = pivot;
                var wheel = Node(pivot, "Brass wheel rim", Vector3.zero).gameObject;
                wheel.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                wheel.AddComponent<MeshRenderer>().sharedMaterial = brass;
                Solid(pivot, "Vertical wheel spoke", PrimitiveType.Cube, Vector3.zero,
                    new Vector3(.058f, .52f, .059f), brass);
                Solid(pivot, "Horizontal wheel spoke", PrimitiveType.Cube, Vector3.zero,
                    new Vector3(.52f, .058f, .059f), brass);
                Solid(pivot, "Wheel hub", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .18f, iron);
                lamps[i] = Solid(baseNode, "Pressure light", PrimitiveType.Sphere, new Vector3(0, .31f, -.14f),
                    new Vector3(.145f, .145f, .10f), lamp).GetComponent<Renderer>();
                Control(baseNode, controller, i, new Vector3(0, .63f, 0), new Vector3(.64f, .9f, .32f));
            }

            var lever = Node(root, "Cooling cavern lever", root.InverseTransformPoint(Marker("Mechanism_C4_MainLever").position));
            Solid(lever, "Lever stand", PrimitiveType.Cube, new Vector3(0, .41f, 0),
                new Vector3(.75f, .82f, .38f), iron);
            var handle = Node(lever, "Lever handle pivot", new Vector3(0, .99f, 0));
            handle.localRotation = Quaternion.AngleAxis(27f, Vector3.forward);
            Solid(handle, "Lever shaft", PrimitiveType.Cylinder, Vector3.up * .185f, new Vector3(.079f, .185f, .079f), brass);
            Solid(handle, "Lever grip", PrimitiveType.Sphere, Vector3.up * .378f, Vector3.one * .17f, brass);
            var panel = new Renderer[2];
            for (int i = 0; i < panel.Length; i++)
                panel[i] = Solid(lever, "Pressure light " + (i + 1), PrimitiveType.Sphere,
                    new Vector3(i == 0 ? -.195f : .195f, .66f, -.20f), new Vector3(.15f, .15f, .10f), lamp)
                    .GetComponent<Renderer>();
            Control(lever, controller, 2, new Vector3(0, .70f, 0), new Vector3(.77f, 1.4f, .47f));

            var main = Barrier(root, "Cavern mouth heat veil", new Vector3(93f, 1.2f, .16f), 90, 8.4f, 4.5f, heat);
            var returnWay = Barrier(root, "Return tunnel heat veil", new Vector3(98.48f, 1.15f, -8.25f), 0, 4.74f, 4.6f, heat);
            var meeting = Node(root, "Rock-ear encounter", new Vector3(17.65f, .025f, -5.35f));
            meeting.rotation = Quaternion.Euler(0, -127f, 0);
            var rockEar = SlimeAgent.PrefabFor(SlimeKind.RockEar);
            if (rockEar != null)
            {
                var visual = Object.Instantiate(rockEar.GetComponentInChildren<SlimeRig>().gameObject, meeting, false);
                visual.name = "Rock-ear appearance";
            }
            Control(meeting, controller, 3, Vector3.up * .48f, new Vector3(1.18f, .99f, .91f));
            meeting.gameObject.SetActive(false);

            var shelf = Marker("Landing_DoubleJump");
            Ref(data, "shelf", shelf);
            Ref(data, "exceptionalSpot", Node(root, "Heatshield Glass spawn", root.InverseTransformPoint(shelf.position) + new Vector3(.31f, 0, 1.73f)));
            Ref(data, "legendarySpot", Marker("Mechanism_C5_RareSanctum"));
            Ref(data, "bond", meeting);
            Ref(data, "leverHandle", handle);
            SetArray(data, "valveWheels", wheels);
            SetArray(data, "valveLamps", lamps);
            SetArray(data, "panelLamps", panel);
            SetArray(data, "heatBarriers", new[] { main, returnWay });
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static void Control(Transform parent, EmberglassCanyon controller, int index, Vector3 center, Vector3 size)
        {
            var actor = Node(parent, "Interact", Vector3.zero).gameObject;
            var box = actor.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            var data = new SerializedObject(actor.AddComponent<EmberglassControl>());
            Ref(data, "canyon", controller);
            data.FindProperty("action").enumValueIndex = index;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject Barrier(Transform root, string name, Vector3 at, float yaw, float width, float height, Material material)
        {
            var actor = Node(root, name, at);
            actor.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var box = actor.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(width, height, .32f);
            var sheet = Solid(actor, "Flowing heat", PrimitiveType.Quad, Vector3.zero, new Vector3(width, height, 1f), material);
            sheet.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return actor.gameObject;
        }

        static ParticleSystem VentFX(Transform vent, Material material)
        {
            var emitter = Node(vent, "Timed vent sparks", Vector3.up * .11f).gameObject.AddComponent<ParticleSystem>();
            emitter.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = emitter.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .36f, .13f, .71f), new Color(1f, .75f, .33f, .93f));
            main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .84f);
            main.startSize = new ParticleSystem.MinMaxCurve(.07f, .26f);
            main.maxParticles = 22;
            var shape = emitter.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = .24f;
            shape.angle = 19f;
            shape.rotation = Vector3.left * 90;
            var emission = emitter.emission;
            emission.enabled = false;
            var color = emitter.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(.7f, .18f, .13f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .16f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return emitter;
        }

        static Material MaterialFor(string name, Shader shader)
        {
            string path = Art + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            if (shader == null) throw new InvalidOperationException($"Missing shader for {name}.");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Mesh ValveWheelMesh()
        {
            const int ring = 24, sides = 8;
            string path = Art + "Pressure Valve Wheel.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) return old;
            var vertices = new Vector3[ring * sides];
            var triangles = new int[ring * sides * 6];
            for (int i = 0; i < ring; i++)
            {
                float a = i * Mathf.PI * 2f / ring;
                for (int j = 0; j < sides; j++)
                {
                    float b = j * Mathf.PI * 2f / sides;
                    float radius = .273f + .037f * Mathf.Cos(b);
                    int index = i * sides + j;
                    vertices[index] = new Vector3(radius * Mathf.Cos(a), radius * Mathf.Sin(a), .037f * Mathf.Sin(b));
                    int b1 = i * sides + (j + 1) % sides;
                    int c = ((i + 1) % ring) * sides + j;
                    int d = ((i + 1) % ring) * sides + (j + 1) % sides;
                    int t = index * 6;
                    triangles[t] = index;
                    triangles[t + 1] = c;
                    triangles[t + 2] = b1;
                    triangles[t + 3] = b1;
                    triangles[t + 4] = c;
                    triangles[t + 5] = d;
                }
            }
            var wheel = new Mesh { name = "Pressure valve wheel", vertices = vertices, triangles = triangles };
            wheel.RecalculateNormals();
            wheel.RecalculateBounds();
            AssetDatabase.CreateAsset(wheel, path);
            return wheel;
        }

        static GameObject Solid(Transform parent, string name, PrimitiveType type, Vector3 at, Vector3 size, Material material)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = at;
            obj.transform.localScale = size;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        static Transform Node(Transform parent, string name, Vector3 at)
        {
            var actor = new GameObject(name).transform;
            actor.SetParent(parent, false);
            actor.localPosition = at;
            return actor;
        }

        static void Ref(SerializedObject data, string name, Object value) =>
            data.FindProperty(name).objectReferenceValue = value;

        static void SetArray(SerializedObject data, string name, Object[] values)
        {
            var prop = data.FindProperty(name);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
