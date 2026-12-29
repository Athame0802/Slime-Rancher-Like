using UnityEngine;

namespace SlimeRancher
{
    internal sealed partial class StoryPaper
    {
        Transform diners, sharedLunch, leftPiece, rightPiece, dial, plan, pen, seal, stamp;
        readonly Transform[] acts = new Transform[3], workers = new Transform[3], crops = new Transform[3];
        Transform ore, bar, hammer;
        internal int Page { get; private set; } = 1;
        internal void Sunset(float t) => paper.SetFloat("_Sunset",t);
        Transform lastLine;
        Renderer drawing;

        // Only the current spread and the underside of the turning leaf are live.
        internal void NextPage()
        {
            spread.gameObject.SetActive(false);
            firstFold.Dispose();
            Object.Destroy(spread.gameObject);
            spread = next;
            firstFold = secondFold;
            firstFold.BecomeFirst();
            Page++;
            if (Page == 6)
            {
                next = null;
                secondFold = null;
                return;
            }

            next = Group(root,"Spread " + (Page+1));
            Landscape(next,Page+1);
            switch(Page+1)
            {
                case 3: DivideCarrot(); break;
                case 4: Workshop(); break;
                case 5: Plans(); break;
                case 6: Promise(); break;
            }
            secondFold = new StoryFold(root,next,true);
            next.gameObject.SetActive(false);
        }

        void Friend(float x,float y,float size,int face)
        {
            var t=Fold(next,"Foreman",x,y,-.1f);
            var r=Cut(t,"Expression",0,size*.435f,0,size,size,"FFFFFF",art:"ForemanFaces").GetComponent<Renderer>();
            r.GetPropertyBlock(props);
            props.SetVector("_BaseMap_ST",new Vector4(1f/3,.5f,(face%3)/3f,face<3?.5f:0));
            r.SetPropertyBlock(props);
        }

        void DivideCarrot()
        {
            Friend(1.64f,-.84f,3.08f,5);
            var box=Fold(next,"Empty basket",-2.1f,-.88f,-.1f);
            Bento(box);
            for(int i=2;i<=4;i++) box.GetChild(i).gameObject.SetActive(false);
            for(int j=-1;j<=1;j+=2)
            {
                Oval(next,j*1.37f,-1.79f,-.08f,2.38f,1.5f,"68A8AB");
                Oval(next,j*1.37f,-1.79f,-.11f,2.18f,1.32f,"FFF6DC");
            }
            leftPiece=Cut(next,"Tip",-.48f,-1.8f,-.19f,.95f,1.45f,"FFFFFF",art:"Carrot");
            rightPiece=Cut(next,"Stem",.48f,-1.8f,-.19f,.95f,1.45f,"FFFFFF",art:"Carrot");
            foreach(var half in new[]{leftPiece,rightPiece})
            {
                var r=half.GetComponent<Renderer>();
                r.GetPropertyBlock(props);
                props.SetVector("_BaseMap_ST",new Vector4(.5f,1,half==leftPiece?0:.5f,0));
                r.SetPropertyBlock(props);
            }
        }

        void Workshop()
        {
            dial=Group(next,"Paper dial",4.26f,-.85f,-.21f);
            Cut(dial,"Grip",0,0,0,2.42f,2.42f,"FFFFFF",art:"BookDial");
            string[] art={"BookPetal","BookFlint","BookEmber"};
            for(int i=0;i<3;i++)
            {
                acts[i]=Group(next,art[i]);
                workers[i]=Fold(acts[i],"Worker",-1.67f,-1.34f,-.12f);
                Cut(workers[i],"Slime",0,1,0,2.48f,2.48f,"FFFFFF",art:art[i]);
                acts[i].gameObject.SetActive(i==0);
            }
            var field=Fold(acts[0],"Field",1.46f,-1.4f,-.16f);
            for(int i=0;i<3;i++)
            {
                crops[i]=Cut(field,"Crop",.7f*(i-1),.12f,0,.92f,.92f,"FFFFFF",art:"Carrot");
                crops[i].localRotation=Quaternion.Euler(0,0,38);
                Oval(field,.7f*(i-1),.14f,-.06f,1.04f,.47f,"A96442");
            }
            ore=Fold(acts[1],"Outcrop",1.55f,-1.46f,-.12f);
            Cut(ore,"Copper",0,.82f,0,2.12f,2.12f,"FFFFFF",art:"BookOre");
            hammer=Group(ore,"Pick",-.86f,.97f,-.14f);
            Cut(hammer,"Handle",0,.57f,0,.14f,1.46f,"83422F",.1f);
            Cut(hammer,"Iron",0,1.22f,-.02f,1.26f,.28f,"485476",.18f);
            var kiln=Fold(acts[2],"Furnace",1.55f,-1.06f,-.12f);
            Cut(kiln,"Kiln",0,1.02f,0,2.49f,2.49f,"FFFFFF",art:"BookKiln");
            bar=Group(acts[2],"Ingot",1.51f,-1.85f,-.2f);
            Cut(bar,"Edge",0,0,0,1.24f,.58f,"B36343",.18f);
            Cut(bar,"Copper",0,.08f,-.11f,1.16f,.49f,"FFB773",.18f);
            bar.localScale=Vector3.one*.001f;
        }

        void Plans()
        {
            Friend(-2.1f,-1.25f,2.75f,0);
            plan=Group(next,"Blueprint",.24f,-1.16f,-.57f);
            plan.localRotation=Quaternion.Euler(-14,0,0);
            drawing=Cut(plan,"Drawing",1.82f,0,0,3.64f,2.74f,"FFFFFF",art:"BookPlan").GetComponent<Renderer>();
            pen=Group(next,"Roll",.42f,-1.16f,-.65f);
            pen.localRotation=plan.localRotation;
            Cut(pen,"Paper",0,0,0,.35f,2.9f,"8BD1D7",.14f);
            Cut(pen,"Ribbon",0,0,-.02f,.39f,.53f,"F99853",.08f);
            Unroll(0);
        }

        void Promise()
        {
            Friend(-2.19f,-1.06f,2.7f,1);
            var note=Fold(next,"Promise",2.06f,-1.94f,-.16f);
            note.localRotation=Quaternion.Euler(-32,0,0);
            Cut(note,"Pledge",0,1.42f,0,4.02f,2.84f,"FFFFFF",art:"BookPromise");
            lastLine=Cut(note,"Last line cover",-.84f,.59f,-.018f,1.94f,.78f,"FFE8B0");
            seal=Cut(note,"Seal",1.21f,.59f,-.035f,.73f,.73f,"FFFFFF",art:"BookSeal");
            seal.gameObject.SetActive(false);
            stamp=Group(next,"Stamp",3.27f,-1.48f,-.52f);
            stamp.gameObject.SetActive(false);
            Cut(stamp,"Base",0,0,0,.88f,.87f,"A54134",.16f);
            Oval(stamp,0,0,-.17f,.75f,.74f,"EB9759");
            Oval(stamp,0,0,-.5f,.61f,.61f,"9E4630");
        }

        internal Vector3 SealPoint => root.InverseTransformPoint(seal.position);

        internal void Share(float time)
        {
            for(int i=0;i<3;i++)
            {
                float t=Mathf.Clamp01((time-2-i*1.58f)/1.32f);
                var carrot=sharedLunch.GetChild(i+2);
                var guest=diners.GetChild(i);
                float hop=Mathf.Sin(t*Mathf.PI);
                guest.localPosition=new(-2.57f+i*1.16f,-.73f+(i%2)*.24f,-.08f-hop*.38f);
                carrot.position=Vector3.Lerp(sharedLunch.TransformPoint(new Vector3((i-1)*.44f,.74f,-.05f)),
                    guest.TransformPoint(new Vector3(0,.5f,-.2f)),t)-root.forward*hop*1.15f;
                carrot.localScale=Vector3.one*Mathf.Max(.001f,.86f*(1-t*t*t));
                carrot.gameObject.SetActive(t<1);
            }
        }

        internal void Split(float time)
        {
            float t=Mathf.SmoothStep(0,1,(time-3)/1.6f);
            float x=.48f+t*.95f;
            float z=-.19f-.38f*Mathf.Sin(t*Mathf.PI);
            leftPiece.localPosition=new(-x,-1.8f,z);
            rightPiece.localPosition=new(x,-1.8f,z);
        }

        internal void Demonstrate(int job,float time,float rotation)
        {
            dial.localRotation=Quaternion.Euler(0,0,-120*(job+rotation));
            float angle=Mathf.SmoothStep(0,1,time/.65f)*(1-rotation);
            acts[job].localRotation=Quaternion.Euler(68*(1-angle),0,0);
            // Fold about the base of the display, above the printed meadow.
            acts[job].localPosition=new(0,0,-1.52f*Mathf.Sin((1-angle)*68*Mathf.Deg2Rad));
            for(int i=0;i<3;i++) acts[i].gameObject.SetActive(i==job);
            float hop=Mathf.Abs(Mathf.Sin(Mathf.Clamp01((time-.8f)/2.5f)*Mathf.PI*3));
            workers[job].localPosition=new(-1.67f,-1.34f,-.12f-hop*.42f);
            if(job==0)
                for(int i=0;i<3;i++)
                    crops[i].localPosition=new(.7f*(i-1),Mathf.SmoothStep(.12f,.81f,(time-1.3f-i*.8f)/.5f),0);
            if(job==1)
            {
                hammer.localRotation=Quaternion.Euler(0,0,28-82*hop);
                ore.localRotation=Quaternion.Euler(-68,0,hop*6);
            }
            if(job==2) bar.localScale=Vector3.one*Mathf.SmoothStep(.001f,1,(time-2.4f)/.68f);
        }

        internal void Unroll(float amount)
        {
            float width=.04f+.96f*amount;
            plan.localScale=new(width,1,1);
            drawing.GetPropertyBlock(props);
            props.SetVector("_BaseMap_ST",new Vector4(width,1,0,0));
            drawing.SetPropertyBlock(props);
            pen.localPosition=new(.42f+3.62f*amount,-1.16f,-.65f);
        }

        internal void Sign(float time)
        {
            float written=Mathf.SmoothStep(0,1,(time-1.5f)/1.3f);
            lastLine.localScale=new(1.94f*(1-written),.78f,1);
            lastLine.localPosition=new(-.84f+.97f*written,.59f,-.018f);
            lastLine.gameObject.SetActive(written<1);
            stamp.gameObject.SetActive(time<1.15f);
            seal.gameObject.SetActive(time>=.51f);
            stamp.localPosition=SealPoint-Vector3.forward*(.07f+1.7f*Mathf.Abs(time-.51f));
        }
    }
}
