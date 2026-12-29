using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    // The binding runs along local Y. Negative Z points out of the paper.
    internal sealed partial class StoryPaper : System.IDisposable
    {
        readonly Material paper = new(Resources.Load<Shader>("StoryPaper"));
        readonly Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        readonly Mesh leaf = new() { name = "Flexible leaf" };
        readonly MaterialPropertyBlock props = new();
        const int Columns = 40, Rows = 12;
        readonly Vector3[] points = new Vector3[(Columns + 1) * (Rows + 1)];
        StoryFold firstFold, secondFold;
        readonly Transform root, cover;
        Transform spread, next;
        float previousTurn = -1, previousCurl;
        internal readonly Transform pull, tab, lunch, foreman, guests, corner;
        readonly Renderer portrait;

        static Transform Group(Transform parent, string name, float x=0, float y=0, float z=0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = new(x,y,z);
            return t;
        }

        Transform Cut(Transform parent, string name, float x, float y, float z, float w, float h,
            string color, float radius=0, int finish=0, string art=null, Mesh mesh=null)
        {
            var t = Group(parent,name,x,y,z);
            if (!mesh) t.localScale = new(w,h,1);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh ? mesh : quad;
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paper;
            props.Clear();
            ColorUtility.TryParseHtmlString("#"+color, out var tint);
            props.SetColor("_Tint", tint);
            props.SetVector("_Shape",new Vector4(w,h,radius,finish));
            if (art != null) props.SetTexture("_BaseMap",Resources.Load<Texture2D>("WorkshopUI/"+art));
            renderer.SetPropertyBlock(props);
            return t;
        }

        Transform Oval(Transform parent,float x,float y,float z,float w,float h,string color,float angle=0,int print=0)
        {
            var t = Cut(parent,"Petal",x,y,z,w,h,color);
            var r = t.GetComponent<Renderer>();
            r.GetPropertyBlock(props);
            props.SetVector("_Shape",new Vector4(1,1,1,print));
            r.SetPropertyBlock(props);
            t.localRotation = Quaternion.Euler(0,0,angle);
            return t;
        }

        Transform Fold(Transform parent,string name,float x,float y,float z)
        {
            var hinge = Group(parent,name,x,y,z);
            hinge.localRotation = Quaternion.Euler(-68,0,0);
            return hinge;
        }

        internal StoryPaper(Transform parent, bool finalPage=false)
        {
            root = parent;
            for(int i=-5;i<=10;i++)
                Cut(root,"Walnut",0,i*2.4f,.52f,64,2.4f,i%2==0?"996045":"A66C4C",0,1);

            cover = Group(root,"Front board");
            Stack(root,1);
            Stack(cover,-1);
            if (finalPage)
            {
                cover.localRotation=Quaternion.Euler(0,180,0);
                return;
            }
            Cut(cover,"Embossed frame",2.54f,0,-.39f,4.71f,5.87f,"F9CB78",.27f);
            Cut(cover,"Book cloth",2.54f,0,-.4f,4.63f,5.79f,"22645B",.24f);
            Oval(cover,2.55f,-.55f,-.43f,3.6f,3.6f,"EDB961");
            Oval(cover,2.55f,-.55f,-.44f,3.45f,3.45f,"FFF0C5");
            Cut(cover,"Carrot",2.55f,-.5f,-.48f,2.48f,2.48f,"FFFFFF",art:"Carrot");
            for(int j=-1;j<=1;j+=2)
                for(int i=0;i<5;i++)
                    Oval(cover,2.55f+j*(1.13f+.17f*i),-2.2f+.26f*i,-.5f,.19f,.45f,"FAD589",j*(65-i*11));
            var title = new GameObject("Foil",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            title.renderMode = RenderMode.WorldSpace;
            title.transform.SetParent(cover,false);
            title.transform.localPosition = new(2.55f,1.87f,-.44f);
            title.transform.localScale = Vector3.one*.01f;
            HudController.Label(title.transform,"Title",Vector2.zero,new(435,100),68,
                new Color(1,.91f,.69f),true).text = "한 접시 더";

            spread = Group(root,"Meadow");
            next = Group(root,"Sharing lunch");
            PrintGround(cover, true);
            PrintGround(root, false);
            Cut(root,"Turning page",0,0,-.016f,5,6,"FFFFFF",.16f,3,"BookGlade",leaf);
            BuildLeaf();
            Landscape(spread);
            foreman = Fold(spread,"Foreman",1.55f,-.69f,-.12f);
            portrait = Cut(foreman,"Foreman face",0,1.27f,0,2.8f,2.8f,"FFFFFF",art:"ForemanFaces").GetComponent<Renderer>();
            Smile(false);
            pull = Fold(spread,"Pull tab",1.55f,-1.08f,-.16f);
            Bush(pull,0,0,1.12f);
            tab = Group(spread,"Ribbon",1.55f,-1.08f,-.12f);
            Cut(tab,"Pull",0,-.29f,0,.66f,1.24f,"C44732",.24f);
            Oval(tab,0,-.56f,-.014f,.32f,.32f,"FFDF92");
            Oval(tab,0,-.56f,-.026f,.16f,.16f,"A6402D");
            lunch = Fold(spread,"Lunch",-2.15f,-1.85f,-.17f);
            Bento(lunch);
            guests = Group(spread,"Hungry visitors");
            Visitors(guests);
            Landscape(next);
            diners = Group(next,"Diners");
            Visitors(diners);
            var friend = Fold(next,"Sharing",1.78f,-.65f,-.12f);
            var face = Cut(friend,"Joy",0,1.13f,0,2.52f,2.52f,"FFFFFF",art:"ForemanFaces").GetComponent<Renderer>();
            face.GetPropertyBlock(props);
            props.SetVector("_BaseMap_ST",new Vector4(1f/3,.5f,1f/3,.5f));
            face.SetPropertyBlock(props);
            sharedLunch=Fold(next,"Shared lunch",1.12f,-2.18f,-.16f);
            Bento(sharedLunch);
            firstFold = new StoryFold(root,spread,false);
            secondFold = new StoryFold(root,next,true);
            corner = Group(root,"Dog ear",4.54f,-2.55f,-.1f);
            Cut(corner,"Fold",0,0,0,.55f,.55f,"DFA648",.14f).localRotation = Quaternion.Euler(0,0,45);
            Cut(corner,"Mark",0,0,-.015f,.2f,.2f,"FFF3C8",.05f).localRotation = Quaternion.Euler(0,0,45);
        }

        void Stack(Transform parent,int sign)
        {
            const float x = 2.5f;
            Cut(parent,"Board",x,0,sign*.37f,5.2f,6.32f,"205950",.2f);
            for(int i=7;i>=0;i--)
                Cut(parent,"Page",x,0,sign*i*.044f,5+i*.012f,6+i*.019f,
                    i==0?"FFF1D4":i%2==0?"E6BE87":"F7DBA9",.16f,2);
        }

        void PrintGround(Transform board,bool left)
        {
            var print = Cut(board,"Printed meadow",2.5f,0,left?.006f:-.006f,5,6,
                "FFFFFF",.16f,3,"BookGlade").GetComponent<Renderer>();
            print.GetPropertyBlock(props);
            props.SetVector("_BaseMap_ST",new Vector4(left?-.5f:.5f,1,.5f,0));
            print.SetPropertyBlock(props);
        }

        // Accordion panels share the same drawing along each crease. Each wing
        // has its own normal and casts its own shadow on the adjacent wing.
        void Pleat(Transform parent,string art,float width,float height,float depth,int count)
        {
            float step=width/count;
            for(int i=0;i<count;i++)
            {
                float slope=i%2==0?depth:-depth;
                float length=Mathf.Sqrt(step*step+slope*slope);
                var wing=Cut(parent,"Pleat",step*(i+.5f)-width*.5f,height*.5f,-depth*.5f,
                    length,height,"FFFFFF",art:art);
                wing.localRotation=Quaternion.Euler(0,Mathf.Atan2(slope,step)*Mathf.Rad2Deg,0);
                var r=wing.GetComponent<Renderer>();
                r.GetPropertyBlock(props);
                props.SetVector("_BaseMap_ST",new Vector4(1f/count,1,i/(float)count,0));
                r.SetPropertyBlock(props);
            }
        }

        void Landscape(Transform parent, int chapter=1)
        {
            var sky = Fold(parent,"Mountain concertina",0,.7f,-.065f);
            sky.localRotation=Quaternion.Euler(-79,0,0);
            Pleat(sky,"BookValley",9.25f,2.89f,.58f,6);
            var sun = Fold(parent,"Sun",-1.36f,1.37f,-.07f);
            Cut(sun,"Sun tab",0,.72f,0,.1f,1.48f,"FFF1CA");
            Oval(sun,0,1.41f,-.02f,.94f,.94f,"FFD270");
            for(int j=-1;j<=1;j+=2)
            {
                bool clear = j>0 && chapter>=4;
                var tree = Fold(parent,"Orchard",j*3.58f,j>0?-.23f:.04f,-.095f);
                if(clear)
                {
                    tree.localPosition=new(3.58f,.93f,-.12f);
                    tree.localScale=Vector3.one*.69f;
                }
                tree.localRotation=Quaternion.Euler(0,0,-j*16)*Quaternion.Euler(-71,0,0);
                // Triangular folded support behind the trunk.
                var brace=Cut(tree,"Folded stand",0,.84f,.45f,.29f,1.83f,"B37845");
                brace.localRotation=Quaternion.Euler(-28,0,0);
                Cut(tree,"Bark",0,1,0,.35f,2.3f,"985837",.18f);
                Oval(tree,0,2,.1f,2.18f,2.12f,"438979");
                Oval(tree,-.56f,1.93f,-.12f,1.52f,1.5f,"64AB70",print:4).localRotation=Quaternion.Euler(0,10,0);
                Oval(tree,.31f,2.43f,-.31f,1.6f,1.46f,"96C960",print:5).localRotation=Quaternion.Euler(0,-8,0);
                Oval(tree,0,1.78f,-.46f,1.64f,1.15f,"589F61",print:6);
                if(clear) continue;
                Bush(Fold(parent,"Hedge",j*3.81f,-1.13f,-.13f),0,0,.78f);
                var flowers=Fold(parent,"Daisies",j*3.58f,-1.73f,-.15f);
                for(int a=-1;a<=1;a++)
                {
                    float x=a*.39f,y=.24f+.29f*(a==0?1:0);
                    Cut(flowers,"Stem",x,y*.5f,0,.035f,y,"448662");
                    for(int n=0;n<3;n++) Oval(flowers,x,y,-.02f-n*.006f,.33f,.13f,"FFF6DC",n*60);
                    Oval(flowers,x,y,-.05f,.11f,.11f,"F6AA39");
                }
            }
        }

        void Bush(Transform t,float x,float y,float scale)
        {
            var bush=Group(t,"Leaf wings",x,y,-.04f);
            Pleat(bush,"BookBriar",2.48f*scale,1.48f*scale,.29f*scale,2);
        }

        void Visitors(Transform parent)
        {
            string[] art = {"BookPetal","BookRipple","BookFlint"};
            for(int i=0;i<3;i++)
            {
                var guest=Fold(parent,art[i],-2.57f+i*1.16f,-.73f+(i%2)*.24f,-.08f);
                guest.localRotation=Quaternion.Euler(0,0,(i-1)*-12)*Quaternion.Euler(-77,0,0);
                Cut(guest,"Visitor",0,.605f,0,1.46f,1.46f,"FFFFFF",art:art[i]);
            }
        }

        void Bento(Transform parent)
        {
            Cut(parent,"Basket",0,.46f,0,1.87f,1.12f,"A8462A",.32f);
            Cut(parent,"Linen",0,.54f,-.022f,1.72f,.91f,"FFF0CC",.27f);
            for(int i=-1;i<=1;i++)
                Cut(parent,"Carrot",i*.44f,.74f,-.045f-i*.013f,.86f,.86f,"FFFFFF",art:"Carrot");
            Cut(parent,"Rim",0,.17f,-.077f,1.82f,.34f,"DE6841",.13f);
            for(int i=-3;i<=3;i++)
                Cut(parent,"Stitch",i*.22f,.17f,-.09f,.13f,.045f,"FFE2A1");
        }

        internal void Smile(bool happy)
        {
            portrait.GetPropertyBlock(props);
            props.SetVector("_BaseMap_ST",new Vector4(1f/3,.5f,happy?1f/3:0,.5f));
            portrait.SetPropertyBlock(props);
        }

        void BuildLeaf()
        {
            var uv = new Vector2[points.Length];
            var triangles = new List<int>();
            for(int y=0;y<=Rows;y++)
            for(int x=0;x<=Columns;x++)
            {
                int a=y*(Columns+1)+x;
                uv[a]=new((float)x/Columns,(float)y/Rows);
                if(x==Columns || y==Rows) continue;
                int b=a+Columns+1;
                triangles.AddRange(new[]{a,b,a+1,a+1,b,b+1});
            }
            leaf.MarkDynamic();
            leaf.vertices=points;
            leaf.uv=uv;
            leaf.SetTriangles(triangles,0);
        }

        internal void Pose(float opening,float turn,float curl)
        {
            cover.localRotation = Quaternion.Euler(0,180*opening,0);
            spread.gameObject.SetActive(opening>turn);
            if(next) next.gameObject.SetActive(turn>0);
            firstFold.Fold(opening,turn);
            secondFold?.Fold(1,turn);
            if(previousTurn==turn && previousCurl==curl) return;
            previousTurn=turn;
            previousCurl=curl;
            for(int y=0;y<=Rows;y++)
            {
                float py=6f*y/Rows-3;
                for(int x=0;x<=Columns;x++)
                    points[y*(Columns+1)+x]=StoryFold.Page(5f*x/Columns,py,turn,curl);
            }
            leaf.vertices=points;
            leaf.RecalculateNormals();
            leaf.RecalculateBounds();
        }

        public void Dispose()
        {
            firstFold?.Dispose();
            secondFold?.Dispose();
            Object.Destroy(leaf);
            Object.Destroy(paper);
        }
    }
}
