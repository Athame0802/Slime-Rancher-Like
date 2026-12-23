using System;
using System.Linq;
using SlimeRancher;
using SlimeRancher.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ShellwayTideBuilder
{
    const string Art = "Assets/00.Main/02.Art/Models/ShellwayCoast/";
    const string Prefabs = "Assets/00.Main/04.Prefab/Resources/Slimes/";
    const string CavernModel = Art + "ShellwaySluiceCavern.fbx";
    const float CavernFloor = -.24f;

    [MenuItem("Slime Rancher/Bake Shellway Sluice Cavern into Demo")]
    public static void BakeDemo()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/00.Main/06.Scene/Demo.unity");
        var coast = GameObject.Find("SR_Frontiers")?.transform.Find("Beach/Shellway Coast");
        if (coast == null) throw new InvalidOperationException("Bake Shellway Coast before installing the sluice cavern.");
        Install(coast);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Install(Transform coast)
    {
        Vector3 At(Vector3 point) => coast.TransformPoint(point - ShellwayCoastBuilder.CoastOrigin);
        Vector3 CavernPoint(float depth, float across, float height) => At(new Vector3(-115.8f - depth, height, -13.4f - across));
        BlenderModelMaterials.Apply(Art + "ShellwaySluiceCavern.colors.json", Art + "Shellway Sluice Cavern Palette.mat", CavernModel);
        var cavernArt = AssetDatabase.LoadAssetAtPath<GameObject>(CavernModel);
        if (cavernArt == null) throw new InvalidOperationException("The sluice cavern model failed to import.");
        var existing = coast.Find("Shellway tide and sluice");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);
        var root = Node(coast, "Shellway tide and sluice", coast.position);
        var tide = root.gameObject.AddComponent<ShellwayTide>();
        var bronze = Palette("Shellway_Gate Bronze", new Color(.67f, .55f, .32f));
        var wood = Palette("Shellway_Gate Wood", new Color(.47f, .32f, .21f));
        var rock = Palette("Shellway_Gate Stone", new Color(.39f, .53f, .66f));
        var accent = Palette("Shellway_Gate Mark", new Color(.35f, .55f, .65f), true);
        var pale = Palette("Shellway_Gate Shell", new Color(.9f, .82f, .66f));
        var enamel = Palette("Shellway_Gate Violet", new Color(.56f, .37f, .74f));

        var cavern = Node(root, "Sluice cavern", CavernPoint(0, 0, 0));
        var model = (GameObject)PrefabUtility.InstantiatePrefab(cavernArt, cavern);
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
        {
            if (!filter.name.StartsWith("Terrain_", StringComparison.Ordinal)) continue;
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            GameObjectUtility.SetStaticEditorFlags(filter.gameObject, StaticEditorFlags.BatchingStatic);
        }
        AddCavernLight(cavern, "Entrance reflected light", CavernPoint(3.20f, 1.70f, 2.30f), new Color(.49f,.78f,.86f), 7f, .75f);
        AddCavernLight(cavern, "Lever light", CavernPoint(9.50f, 8.10f, 1.90f), new Color(.76f,.66f,.91f), 5.5f, 1.35f);
        AddCavernLight(cavern, "Water reflected light", CavernPoint(17.2f, 11.0f, .24f), new Color(.30f,.67f,.78f), 8.4f, 1.0f);
        AddCavernLight(cavern, "Inner bank reflected light", CavernPoint(22.9f, 10.3f, 2.40f), new Color(.47f,.77f,.85f), 6.8f, 1.28f);

        var drainHandles = new Transform[2];
        var drainSignals = new Renderer[2];
        var console = Node(cavern, "Cavern sluice control", CavernPoint(9.50f, 8.10f, CavernFloor));
        console.localRotation = Quaternion.LookRotation(new Vector3(.88f,0f,.48f));
        Part(console, "Control pedestal", new Vector3(0,.42f,0), new Vector3(1.25f,.84f,1.08f), rock, true);
        Control(console, tide, 2, new Vector3(0,.96f,.24f), new Vector3(.72f,.58f,.65f));
        var lever = Node(console,"Lever hinge",console.TransformPoint(new Vector3(0,.96f,.24f)));
        Part(lever, "Bronze lever", new Vector3(0,.05f,0), new Vector3(.12f,.51f,.13f), bronze, false).Rotate(19f,0f,22f);
        Part(lever, "Violet grip", new Vector3(-.075f,.32f,.075f), new Vector3(.28f,.18f,.18f), enamel, false, PrimitiveType.Sphere);
        var consoleSigns = new Renderer[2];
        var tideMarks = new Renderer[2];
        for (int i = 0; i < 2; i++)
        {
            Vector3 position = At(i == 0 ? new(-100.1f, -1.4f, -8.78f) : new(-109.12f, -1.4f, -6.6f));
            var drain = Node(root, "Sandbar drain " + (i + 1), position);
            Part(drain, "Stone cap", new Vector3(0,.15f,0), new Vector3(.96f,.30f,.92f), rock, true);
            drainSignals[i] = Part(drain, "Shell indicator", new Vector3(0,.34f,-.33f),
                new Vector3(.20f,.15f,.14f), accent, false).GetComponent<Renderer>();
            Control(drain, tide, i, new Vector3(0,.64f,0), new Vector3(.77f,.52f,.71f));
            var handle = drainHandles[i] = Node(drain, "Turning valve", position + Vector3.up * .49f);
            Vector3 toward = Vector3.ProjectOnPlane(At(new Vector3(-100f, 2.45f, 10f)) - drain.position, Vector3.up);
            handle.rotation = Quaternion.LookRotation(toward) * Quaternion.Euler(0f,-90f,0f);
            Part(handle, "Winding handle", Vector3.zero, new Vector3(.72f,.13f,.16f), bronze, false);
            Part(handle, "Inlaid pointer", new Vector3(.0f,.12f,.20f), new Vector3(.12f,.13f,.42f), pale, false);
            Part(handle, "Pointer tip", new Vector3(0,.12f,.40f), new Vector3(.23f,.12f,.15f), pale,false).Rotate(0f,45f,0f);
            consoleSigns[i] = Part(console, "Drain indicator "+(i+1), new Vector3(-.32f+i*.64f,.91f,-.39f),
                new Vector3(.23f,.16f,.22f), accent, false).GetComponent<Renderer>();
            tideMarks[i] = Part(console, "Tide mark "+(i+1), new Vector3(.78f,i == 0 ? .58f : 2.26f,.02f),
                new Vector3(.28f,.07f,.16f), accent,false).GetComponent<Renderer>();
        }
        Part(console, "Buoy rod", new Vector3(.81f,1.49f,.17f), new Vector3(.057f,2.62f,.057f), bronze,false);
        var buoy = Node(console, "Tide buoy", console.TransformPoint(new Vector3(.81f,.58f,.17f)));
        Part(buoy, "Float", Vector3.zero, new Vector3(.26f,.29f,.26f), pale, false, PrimitiveType.Sphere);

        // The hinge is on the far bank. The lever lowers the span toward the player.
        Vector3 start = CavernPoint(22.37f, 10.2f, CavernFloor + .02f);
        Vector3 end = CavernPoint(10.95f, 10.2f, CavernFloor + .02f);
        Vector3 crossing = end - start;
        var hinge = Node(cavern,"Drawbridge hinge",start);
        hinge.rotation = Quaternion.LookRotation(crossing);
        var bridge = Node(hinge,"Raised sluice drawbridge",start);
        bridge.localRotation = Quaternion.Euler(ShellwayTide.RaisedBridgeAngle, 0f, 0f);
        float length = crossing.magnitude;
        var deck = Part(bridge, "Bridge floor", new Vector3(0,-.155f,length*.5f), new Vector3(3.10f,.31f,length), wood,true);
        deck.GetComponent<Renderer>().enabled = false;
        deck.GetComponent<Collider>().enabled = false;
        const int Planks = 15;
        for (int i = 0; i < Planks; i++)
        {
            float plankLength = length / Planks;
            Part(bridge,"Wooden plank",new Vector3(0,-.12f,plankLength * (i + .5f)),
                new Vector3(3.14f,.24f,plankLength - .026f),wood,false);
        }
        foreach (int side in new[] { -1, 1 })
            Part(bridge,"Bronze edge strap",new Vector3(side*1.51f,-.10f,length*.5f),new Vector3(.21f,.32f,length),bronze,false);
        Part(hinge,"Hinge axle",new Vector3(0,-.12f,0),new Vector3(.28f,1.70f,.28f),bronze,false,PrimitiveType.Cylinder).Rotate(0,0,90);

        var room = Node(cavern,"Sealed shell chamber",CavernPoint(26.46f,10.20f,CavernFloor));
        var gate = Node(room,"Rising sluice gate",CavernPoint(24.49f,10.20f,CavernFloor));
        Part(gate,"Sealed gate",new Vector3(0,1.41f,0),new Vector3(.24f,2.82f,2.94f),bronze,false);
        var blocker=Node(room,"Sluice barrier",gate.position+Vector3.up*1.30f).gameObject.AddComponent<BoxCollider>();
        blocker.size=new Vector3(.24f,2.84f,2.90f);
        for (int i=0;i<5;i++)
            Part(gate,"Gate rib",new Vector3(.135f,1.36f,(i-2)*.50f),new Vector3(.11f,2.70f,.072f),rock,false);
        Part(room,"Shell pedestal",new Vector3(0,.11f,0),new Vector3(1.24f,.11f,1.25f),pale,false,PrimitiveType.Cylinder);
        var pedestal=Node(room,"Pedestal floor",room.position+Vector3.up*.11f).gameObject.AddComponent<BoxCollider>();
        pedestal.size=new Vector3(1.15f,.22f,1.15f);
        AddCavernLight(room,"Chamber reflected light",room.TransformPoint(new Vector3(-.1f,2.15f,0)),new Color(.56f,.87f,.89f),4.4f,1.7f);
        var clock=Node(root,"Water-clock encounter",At(new Vector3(-98.95f,2.45f,13.7f)));
        var reward=Node(room,"Foam-stamp encounter",room.position+Vector3.up*.23f);

        var trail = new Transform[3];
        Vector3[] marks={new(-77.0f,-2.04f,-5.0f),new(-90.30f,-1.97f,-11.3f),new(-99.45f,-1.4f,-8.6f)};
        Physics.SyncTransforms();
        for (int i=0;i<trail.Length;i++)
        {
            marks[i] = At(marks[i]);
            if (Physics.Raycast(marks[i] + Vector3.up * .83f, Vector3.down, out var ground,2f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) marks[i].y=ground.point.y;
            trail[i]=Part(root,"Shell trail " + (i+1), root.InverseTransformPoint(marks[i]) + Vector3.up*.035f,
                new Vector3(.48f,.056f,.40f),accent,false,PrimitiveType.Sphere);
        }
        var encounter=Node(root,"Footprint-ink encounter",At(new Vector3(-101.25f,-1.4f,-9.8f)));
        var inkPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"FootprintInkSlime.prefab");
        if (inkPrefab==null) throw new InvalidOperationException("Build Shellway slimes before installing the coast encounters.");
        var ink=Object.Instantiate(inkPrefab,encounter);
        ink.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(0f,28f,0f));
        Object.DestroyImmediate(ink.GetComponent<SlimeAgent>());
        Object.DestroyImmediate(ink.GetComponent<CharacterController>());
        Control(encounter,tide,3,new Vector3(0,.40f,0),new Vector3(1.1f,.8f,1.0f));
        var slopes = new[]
        {
            Node(root,"Near shallows exit",At(new Vector3(-60.3f,-.42f,.0f))),
            Node(root,"Middle shallows exit",At(new Vector3(-109f,-.48f,-2.5f))),
            Node(root,"Far shallows exit",At(new Vector3(-116f,-.12f,-1.8f)))
        };
        var restart = Node(root, "Dry coast entry restart", At(new Vector3(-48.8f, .15f, 5.9f)));
        var bay=coast.GetComponentsInChildren<Transform>().Single(t=>t.name=="Water_Shellway_Bay");
        var properties=new SerializedObject(tide);
        Ref(properties,"bay",bay); Ref(properties,"buoy",buoy); Ref(properties,"gate",gate); Ref(properties,"bridge",bridge);
        Ref(properties,"leverHandle",lever);
        Ref(properties,"floodRestart",restart);
        Ref(properties,"clockSpawn",clock); Ref(properties,"legendarySpawn",reward); Ref(properties,"inkEncounter",encounter);
        Ref(properties,"gateBlocker",blocker); Ref(properties,"bridgeFloor",deck.GetComponent<Collider>());
        ArrayOf(properties,"shellTrail",trail); ArrayOf(properties,"recoveryRamps",slopes); ArrayOf(properties,"valveHandles",drainHandles);
        ArrayOf(properties,"drainSignals",drainSignals); ArrayOf(properties,"consoleSignals",consoleSigns); ArrayOf(properties,"tideMarks",tideMarks);
        properties.ApplyModifiedPropertiesWithoutUndo();
        UpdateHabitats(coast);
    }

    static void AddCavernLight(Transform parent, string name, Vector3 position, Color color, float range, float intensity)
    {
        var light = Node(parent, name, position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
    }

    static void UpdateHabitats(Transform coast)
    {
        foreach (var habitat in coast.GetComponentsInChildren<SlimeSpawner>())
            habitat.species = habitat.name.Substring(0,2) switch
            {
                "B1" => new[] {SlimeKind.Clear,SlimeKind.Pink,SlimeKind.ShellHorn},
                "B2" => new[] {SlimeKind.PebbleTowel,SlimeKind.CoralPincer,SlimeKind.SoapCrest,SlimeKind.SaltStar,SlimeKind.WaveDrum},
                "B3" => new[] {SlimeKind.SaltStar,SlimeKind.PebbleTowel,SlimeKind.KelpKnot},
                "B4" => new[] {SlimeKind.Clear,SlimeKind.SoapCrest,SlimeKind.WaveDrum},
                _ => new[] {SlimeKind.SaltStar,SlimeKind.PebbleTowel,SlimeKind.ShellHorn}
            };
    }

    static void Control(Transform parent, ShellwayTide tide, int choice, Vector3 offset, Vector3 size)
    {
        var node=Node(parent,"Control",parent.TransformPoint(offset));
        node.gameObject.AddComponent<BoxCollider>().size=size;
        var settings=new SerializedObject(node.gameObject.AddComponent<ShellwayControl>());
        Ref(settings,"tide",tide);
        settings.FindProperty("control").intValue=choice;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Ref(SerializedObject settings, string name, Object value) => settings.FindProperty(name).objectReferenceValue=value;

    static void ArrayOf<T>(SerializedObject settings,string name,T[] values) where T:Object
    {
        var list=settings.FindProperty(name);
        list.arraySize=values.Length;
        for(int i=0;i<values.Length;i++) list.GetArrayElementAtIndex(i).objectReferenceValue=values[i];
    }

    static Transform Node(Transform parent, string name, Vector3 position)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.position=position;
        return t;
    }

    static Transform Part(Transform parent,string name,Vector3 at,Vector3 size,Material material,bool solid,
        PrimitiveType type=PrimitiveType.Cube)
    {
        var go=GameObject.CreatePrimitive(type);
        go.name=name;
        var t=go.transform;t.SetParent(parent,false);t.localPosition=at;t.localScale=size;
        go.GetComponent<MeshRenderer>().sharedMaterial=material;
        if(!solid)Object.DestroyImmediate(go.GetComponent<Collider>());
        return t;
    }

    static Material Palette(string name,Color tint,bool glowing=false)
    {
        string path=Art+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material!=null)return material;
        material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};
        material.SetColor("_BaseColor",tint);
        material.SetFloat("_Smoothness",.48f);
        if(glowing)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",tint * .24f);
        }
        AssetDatabase.CreateAsset(material,path);
        return material;
    }
}
