using UnityEngine;
using static SlimeRancher.WorkshopVisuals;

namespace SlimeRancher
{
    internal sealed class RestHouse : MonoBehaviour
    {
        internal static void Install(Transform factory, Bounds yard)
        {
            var house = new GameObject("Rest cottage").AddComponent<RestHouse>();
            var root = house.transform;
            root.SetParent(factory, false);
            root.position = new(yard.center.x - 9.6f, yard.min.y + .068f, yard.max.z - 2.1f);
            root.rotation = Quaternion.Euler(0,180,0);

            Box(root,"Cottage",new(0,1.15f,0),new(3.5f,2.3f,2.4f),Cream,solid:true);
            Box(root,"Foundation",new(0,.16f,0),new(3.62f,.32f,2.5f),Teal);
            Box(root,"Eaves",new(0,2.25f,0),new(3.86f,.18f,2.8f),FactoryMint);
            for (int i=0;i<8;i++)
                Box(root,"Gable",new(0,2.4f+i*.13f,0),new(3.52f-i*.43f,.15f,2.36f),Cream);
            foreach (int side in new[]{-1,1})
            {
                Box(root,"Roof",new(side*.98f,2.78f,0),new(2.46f,.22f,3),Teal,rotation:new(0,0,-side*31));
                Box(root,"Roof trim",new(side*.98f,2.78f,1.5f),new(2.46f,.24f,.12f),FactoryMint,rotation:new(0,0,-side*31));
                Box(root,"Window frame",new(side*1.14f,1.33f,1.21f),new(.81f,.96f,.12f),Teal);
                Box(root,"Window",new(side*1.14f,1.33f,1.28f),new(.65f,.79f,.04f),0xFFCE76,Finish.Lamp);
                Box(root,"Mullion",new(side*1.14f,1.33f,1.31f),new(.06f,.84f,.05f),Cream);
                Box(root,"Sill",new(side*1.14f,.85f,1.29f),new(.93f,.1f,.24f),FactoryMint);
            }
            Box(root,"Ridge",new(0,3.39f,0),new(.23f,.2f,3.1f),FactoryMint);
            Box(root,"Chimney",new(-1.1f,3,-.64f),new(.48f,1.36f,.52f),FactoryCoral);
            Box(root,"Chimney crown",new(-1.1f,3.68f,-.64f),new(.61f,.17f,.65f),Cream);
            Box(root,"Door frame",new(0,1,1.24f),new(1.26f,2,.16f),Teal);
            Box(root,"Door",new(0,.95f,1.34f),new(1.05f,1.86f,.11f),FactoryOak);
            Bead(root,"Knob",new(.35f,.91f,1.45f),Vector3.one*.16f,Gold);
            Bead(root,"Porthole rim",new(0,1.52f,1.4f),new(.54f,.54f,.1f),Gold);
            Bead(root,"Porthole",new(0,1.52f,1.44f),new(.41f,.41f,.08f),Teal);
        }
    }
}
