using UnityEngine;
using static SlimeRancher.WorkshopVisuals;

namespace SlimeRancher
{
    internal sealed class PartyYard : MonoBehaviour
    {
        const uint Wood = 0xAD7960, Oak = FactoryOak, Berry = FactoryCoral, Mint = FactoryMint;
        static readonly uint[] Colors = { Berry, Gold, Mint, Cream, 0x78B8D4 };
        readonly GameObject[] table = new GameObject[3];
        readonly Transform[] plates = new Transform[WorkshopProgress.FoodGoal];
        readonly GameObject[] guests = new GameObject[WorkshopProgress.InvitationCount];
        Mesh pennant;
        int foods = -1, stage = -1, invitations = -1;
        WorkshopProgress progress;
        internal Texture2D Portrait { get; private set; }
        GameObject keepsakes;
        internal void RestoreMemory(PartyMemory memory)
        {
            if (!Portrait) KeepPortrait(memory.LoadPortrait());
            if (!keepsakes) keepsakes=PartyKeepsake.Place(this);
        }
        internal Transform[] Settings => plates;
        internal Vector3 Table => table[2].transform.position;
        internal void KeepPortrait(Texture2D photo)
        {
            if (Portrait) Destroy(Portrait);
            Portrait = photo;
        }

        internal static void Install(FactoryExpansion plan)
        {
            if (plan.gameObject.scene.path != TitleScreen.GameScene) return;
            var yard = new GameObject("Party yard").AddComponent<PartyYard>();
            // Stay forward of the gate wall and both wings, clear of the central path.
            yard.transform.position = new(plan.Yard.center.x - 12, plan.Yard.min.y + .18f, plan.Yard.max.z + 7.5f);
            yard.MakeDeck();
            yard.Station(true);
            yard.Station(false);
            yard.DiningArea();
        }

        Transform Group(string label, Vector3 position)
        {
            var part = new GameObject(label).transform;
            part.SetParent(transform, false);
            part.localPosition = position;
            return part;
        }

        void MakeDeck()
        {
            Box(transform, "Timber deck", new(0,-.16f,0), new(14,.26f,10), Wood, solid:true);
            for (int i = 0; i < 20; i++)
                Box(transform, "Floorboard", new(0,-.038f,i*.5f-4.75f), new(14,.08f,.494f),
                    i%3 == 0 ? 0xE1BB90u : Oak);
            pennant = new Mesh { name = "Party pennant" };
            // Split the two faces so their opposite lighting normals do not cancel out.
            Vector3 left = new(-.29f,0,0), right = new(.29f,0,0), tip = new(0,-.49f,0);
            pennant.vertices = new[] { left,right,tip,tip,right,left };
            pennant.triangles = new[] { 0,1,2,3,4,5 };
            pennant.RecalculateNormals();
            foreach (int x in new[] {-6, 0, 6})
            {
                Box(transform, "Lantern post", new(x,1.95f,-4.4f), new(.19f,3.9f,.19f), Teal, solid:true);
                Disc(transform, "Brass collar", new(x,3.87f,-4.4f), new(.35f,.15f,.35f), Gold);
                Bead(transform, "Honey lantern", new(x,4.13f,-4.4f), new(.45f,.52f,.45f), Cream, Finish.Lamp);
                if (x != 0) Garland(new(x,3.72f,-4.4f), new(0,3.72f,-4.4f));
            }
            foreach (int x in new[]{-6,6})
            {
                Box(transform, "Festival pole", new(x,1.84f,4.3f), new(.17f,3.68f,.17f), Teal, solid:true);
                Bead(transform, "Finial", new(x,3.82f,4.3f), new(.36f,.36f,.36f), Gold);
                Garland(new(x,3.6f,4.3f),new(x,3.72f,-4.4f));
            }
            Garland(new(-6,3.6f,4.3f),new(6,3.6f,4.3f));
        }

        void Garland(Vector3 a, Vector3 b)
        {
            int count = Mathf.RoundToInt(Vector3.Distance(a,b)/.78f);
            Vector3 Point(float t) => Vector3.Lerp(a,b,t) - Vector3.up * (.55f * Mathf.Sin(Mathf.PI*t));
            for (int i = 0; i < count; i++)
            {
                Vector3 from = Point((float)i/count), to = Point((i+1f)/count), mid = (from+to)*.5f;
                var span = to-from;
                var normal = Vector3.Cross(span,Vector3.up);
                var rotation = Quaternion.LookRotation(normal,Vector3.Cross(normal,span));
                Box(transform,"Braided cord",mid,new((to-from).magnitude+.02f,.036f,.036f),Wood,
                    rotation:rotation.eulerAngles);
                var flag = Box(transform,"Pennant",mid,Vector3.one,Colors[i%Colors.Length],rotation:rotation.eulerAngles);
                flag.GetComponent<MeshFilter>().sharedMesh = pennant;
            }
        }

        void Station(bool pantry)
        {
            var stand = Group(pantry ? "Party pantry" : "Turntable workshop",new(pantry ? -3.85f : 3.85f,0,-2.58f));
            stand.localRotation = Quaternion.Euler(0,pantry ? 15 : -15,0);
            stand.gameObject.AddComponent<PartyStation>().IsPantry = pantry;
            uint accent = pantry ? Berry : Teal;
            Box(stand,"Counter",new(0,.52f,0),new(3.14f,1.04f,1.32f),Teal,solid:true);
            Box(stand,"Ivory plinth",new(0,.1f,0),new(3.26f,.2f,1.43f),Cream);
            Box(stand,"Mint rim",new(0,.91f,0),new(3.29f,.13f,1.48f),Mint);
            Box(stand,"Countertop",new(0,1.05f,0),new(3.34f,.16f,1.55f),Cream);
            for (int i=-1;i<=1;i++)
            {
                Box(stand,"Inset drawer",new(i,.55f,.67f),new(.9f,.69f,.07f),Cream);
                Box(stand,"Mint panel",new(i,.53f,.71f),new(.76f,.47f,.036f),Mint);
                Box(stand,"Pull",new(i,.72f,.74f),new(.34f,.085f,.09f),Gold);
            }
            foreach (int side in new[]{-1,1})
                Box(stand,"Canopy support",new(side*1.41f,1.8f,-.53f),new(.13f,1.7f,.13f),Teal);
            for (int i=-4;i<=4;i++)
            {
                uint stripe = i%2 == 0 ? accent : Cream;
                Box(stand,"Striped awning",new(i*.41f,2.56f,0),new(.413f,.12f,2.06f),stripe,rotation:new(12,0,0));
                Bead(stand,"Scallop",new(i*.41f,2.34f,1),new(.42f,.4f,.14f),stripe);
            }
            if (pantry)
            {
                Box(stand,"Larder chest",new(0,1.39f,0),new(2.46f,.54f,1.12f),Wood);
                Box(stand,"Painted lid",new(0,1.72f,0),new(2.54f,.2f,1.16f),Berry);
                foreach (int x in new[]{-1,1})
                    Box(stand,"Brass strap",new(x*.86f,1.48f,0),new(.13f,.72f,1.18f),Gold);
                Box(stand,"Clasp",new(0,1.54f,.61f),new(.25f,.3f,.09f),Gold);
            }
            else
            {
                Box(stand,"Plan",new(.56f,1.15f,0),new(1.44f,.036f,1),0x538AA8);
                Disc(stand,"Table outline",new(.55f,1.18f,0),new(.81f,.02f,.81f),Cream);
                Disc(stand,"Table plan",new(.55f,1.2f,0),new(.74f,.03f,.74f),0x538AA8);
                Disc(stand,"Drive",new(-.8f,1.29f,0),new(.88f,.33f,.88f),Ink);
                Disc(stand,"Brass spindle",new(-.8f,1.55f,0),new(.39f,.3f,.39f),Gold);
                for (int i=0;i<8;i++)
                {
                    var turn = Quaternion.Euler(0,45*i,0);
                    Box(stand,"Tooth",new Vector3(-.8f,1.36f,0)+turn*Vector3.forward*.45f,new(.2f,.16f,.19f),Gold,rotation:turn.eulerAngles);
                }
            }
        }

        void DiningArea()
        {
            Vector3 center = new(0,0,.72f);
            Disc(transform,"Woven border",center+Vector3.up*.013f,new(6,.02f,6),Teal);
            Disc(transform,"Round mat",center+Vector3.up*.027f,new(5.68f,.018f,5.68f),Cream);
            Disc(transform,"Mat inset",center+Vector3.up*.04f,new(5.26f,.014f,5.26f),Mint);
            for (int i=0;i<guests.Length;i++)
            {
                var seat = Group("Guest cushion",center+Quaternion.Euler(0,i*72f,0)*Vector3.forward*2.38f);
                Disc(seat,"Trim",new(0,.14f,0),new(.77f,.16f,.77f),Cream);
                Bead(seat,"Cushion",new(0,.23f,0),new(.81f,.23f,.81f),Colors[i]);
                guests[i] = seat.gameObject;
            }
            var frame = Group("Table frame",center);
            Disc(frame,"Foot",new(0,.14f,0),new(2,.18f,2),Wood);
            Disc(frame,"Pedestal",new(0,.55f,0),new(1.36f,.72f,1.36f),Teal);
            Disc(frame,"Ivory base",new(0,.27f,0),new(1.69f,.13f,1.69f),Cream);
            Disc(frame,"Mint capital",new(0,.8f,0),new(1.64f,.14f,1.64f),Mint);
            var collider = frame.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up*.5f;
            collider.size = new(1.35f,1,1.35f);
            table[0]=frame.gameObject;
            table[1]=Disc(transform,"Bearing",center+Vector3.up*.94f,new(2.7f,.17f,2.7f),Gold);
            table[2]=Disc(transform,"Oak turntable",center+Vector3.up*1.1f,new(3.85f,.18f,3.85f),Oak);
            table[2].AddComponent<BoxCollider>();
            for (int i=0;i<plates.Length;i++)
            {
                var spot = center+Quaternion.Euler(0,i*360f/plates.Length,0)*Vector3.forward*1.56f;
                plates[i]=Group("Place setting",spot);
                Disc(plates[i],"Serving plate",Vector3.zero,new(.46f,.04f,.46f),Cream);
            }
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.IsRestoring) return;
            var w = gm.Workshop;
            int invited = w.PartyUnlocked ? guests.Length-w.RemainingInvitations : 0;
            if (progress == w && stage == w.TableStage && foods == w.FoodCount && invitations == invited) return;
            progress=w;
            stage=w.TableStage;
            foods=w.FoodCount;
            invitations=invited;
            for(int i=0;i<guests.Length;i++) guests[i].SetActive(i<invited);
            for(int i=0;i<table.Length;i++) table[i].SetActive(i<stage);
            for(int i=0;i<plates.Length;i++)
            {
                var plate=plates[i];
                var id=WorkshopProgress.PartyFoods[i];
                plate.gameObject.SetActive(w.HasFood(id));
                if (!plate.gameObject.activeSelf) continue;
                var pos=plate.localPosition;
                pos.y=stage==3 ? 1.22f : .07f;
                plate.localPosition=pos;
                if (plate.childCount > 1) continue;
                var food=FieldPickup.MakeVisual(new ItemStack(id,1),plate).transform;
                var models=food.GetComponentsInChildren<Renderer>();
                if (models.Length == 0) continue;
                var bounds=models[0].bounds;
                foreach (var model in models) bounds.Encapsulate(model.bounds);
                float scale=.36f/Mathf.Max(.01f,bounds.size.x,bounds.size.y,bounds.size.z);
                var bottom=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                food.localPosition=Vector3.up*.02f + (food.position-bottom)*scale;
                food.localScale*=scale;
            }
        }

        void OnDestroy()
        {
            if (Portrait) Destroy(Portrait);
            if (pennant != null) Destroy(pennant);
        }
    }
}
