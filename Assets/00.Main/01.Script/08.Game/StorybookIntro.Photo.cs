using UnityEngine;
using UnityEngine.UI;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;

namespace SlimeRancher
{
    internal sealed partial class StorybookIntro
    {
        Texture2D bare,hatArt;
        PartyMemory snapshot;
        Transform hat, secret;
        Vector3 hatCenter;
        RectTransform letter;
        const int Width=1600, Height=900;

        Texture2D Snapshot()
        {
            var target=RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32);
            var old=RenderTexture.active;
            var previous=lens.targetTexture;
            try
            {
                lens.targetTexture=target;
                lens.Render();
                RenderTexture.active=target;
                var result=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                result.ReadPixels(new Rect(0,0,Width,Height),0,0);
                result.Apply();
                return result;
            }
            finally
            {
                lens.targetTexture=previous;
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        void TakePhoto()
        {
            // Frame both exposures identically even on ultrawide displays.
            lens.aspect=Width/(float)Height;
            snapshot=GameManager.Instance.Workshop.Memory;
            if(snapshot==null)
            {
                yard.KeepPortrait(Snapshot());
                Vector2 anchor=lens.WorldToViewportPoint(crown.position);
                crown.gameObject.SetActive(false);
                bare=Snapshot();
                snapshot=new PartyMemory(yard.Portrait,bare,anchor);
            }
            else bare=snapshot.WithoutHat(yard.Portrait);
            if(skipping) { CompleteEnding(true); return; }
            var shot=yard.Portrait;
            var point=snapshot.Anchor;
            int x=snapshot.X, y=snapshot.Y;
            var pixels=shot.GetPixels(x,y,400,300);
            var background=bare.GetPixels(x,y,400,300);
            for(int i=0;i<pixels.Length;i++)
            {
                var d=pixels[i]-background[i];
                if(Mathf.Abs(d.r)+Mathf.Abs(d.g)+Mathf.Abs(d.b)<.09f) pixels[i]=Color.clear;
            }
            hatArt=new Texture2D(400,300,TextureFormat.RGBA32,false);
            hatArt.SetPixels(pixels);
            hatArt.Apply();
            hatCenter=new((point.x-.5f)*8.8f,(point.y-.5f)*4.95f,-.12f);
            lens.ResetAspect();
            lens.farClipPlane=40;
            lens.orthographic=true;
            lens.orthographicSize=Mathf.Max(3.87f,5.7f/lens.aspect);
            lens.transform.localRotation=Quaternion.Euler(-18,0,0);
            lens.transform.position=transform.position-lens.transform.forward*14;
            if(daylight) daylight.transform.rotation=Quaternion.LookRotation(new Vector3(.5f,-.3f,1));
            stage.gameObject.SetActive(false);
            book=new StoryPaper(transform,true);
            book.MountPhoto(bare,hatArt,new Vector3((x+200-Width/2)*.0055f,(y+150-Height/2)*.0055f,-.14f),
                hatCenter,out hat,out secret);
            flash.color=Color.white;
            Next(Finale.Photo);
        }

        void OpenLetter()
        {
            Next(Finale.Letter);
            letter=UiShapes.Rounded(overlay.transform,"Letter",new(0,26),new(790,527),Ivory,26).rectTransform;
            letter.SetSiblingIndex(pause.transform.GetSiblingIndex());
            Label(letter,"Salutation",new(0,198),new(700,60),32,new Color(.18f,.38f,.33f),true).text="사장님께";
            Label(letter,"Memory",new(0,-10),new(692,340),24,new Color(.26f,.21f,.18f),false,false).text=
                "그날 제가 한 입만 달랬는데, 도시락을 통째로 주셨지요.\n오늘도 사장님은 제일 먼저 접시를 내어 주시더라고요.\n\n그래서 이번엔 작업모 안에 두 개를 숨겨 뒀어요.\n하나는 사장님 몫, 하나는 제 몫이에요.\n\n우리가 처음 만난 날부터 오늘까지, 제가 한 장씩 접어\n만든 책이에요. 다음 장은 내일부터 같이 만들까요?";
            Label(letter,"Signature",new(113,-203),new(490,56),24,new Color(.18f,.38f,.33f),true).text="사장님의 첫 번째 친구, 작업반장 올림";
        }

        void LastPage(float dt)
        {
            Vector2 source=lens.WorldToScreenPoint(transform.TransformPoint(hatCenter));
            switch(scene)
            {
                case Finale.Photo:
                    flash.color=new Color(1,1,1,1-Ease(elapsed,0,.85f));
                    line.text="웃음이 한창이던 마당이 사진 한 장에 담겼습니다.";
                    if(StoryTime>=2.7f) line.text="사진을 들여다보던 저는 반장에게 물었어요.";
                    if(StoryTime>=5.2f) Next(Finale.Hat);
                    break;
                case Finale.Hat:
                    line.text="“그런데 반장님, 작업모 안에 뭘 숨기신 거예요?”";
                    bool lifted=Gesture(source,source+Vector2.up*Screen.height*.23f,Screen.height*.13f,dt);
                    hat.localPosition=new(0,drag*2.18f,-drag*.46f);
                    secret.localScale=Vector3.one*Mathf.Max(.001f,drag);
                    if(lifted) Next(Finale.Envelope);
                    break;
                case Finale.Envelope:
                    line.text="구운 당근 두 개와 작은 편지 한 통이었습니다.";
                    Prompt(source,source);
#if UNITY_EDITOR
                    if(FullPlayCheck.Running && elapsed>.8f) { OpenLetter(); break; }
#endif
                    if(Pressed && Vector2.Distance(PartyPointer,source)<Screen.height*.14f)
                        OpenLetter();
                    break;
                case Finale.Letter:
                    line.text="한 접시 더";
                    letter.localScale=Vector3.one*Ease(elapsed,0,.42f)*Mathf.Min(1,Screen.width/(840*overlay.scaleFactor));
                    if(elapsed>.7f)
                    {
                        Vector2 edge=letter.TransformPoint(new Vector3(340,-218,0));
                        Prompt(edge,edge);
                        if(Pressed
#if UNITY_EDITOR
                            || (FullPlayCheck.Running && elapsed>2)
#endif
                        )
                        {
                            CompleteEnding(false);
                        }
                    }
                    break;
                case Finale.Credits:
                    line.text="Slime Workshop     ·     함께해 주셔서 감사합니다";
                    if(elapsed>=4 || (elapsed>.6f && Pressed)) EndParty();
                    break;
            }
        }
    }

    internal sealed partial class StoryPaper
    {
        internal void MountPhoto(Texture2D photo,Texture2D crown,Vector3 crop,Vector3 at,out Transform cap,out Transform surprise)
        {
            void Print(Transform parent,Texture2D art,Vector3 pos,float width,float height)
            {
                var r=Cut(parent,"Photograph",pos.x,pos.y,pos.z,width,height,"FFFFFF",finish:7).GetComponent<Renderer>();
                r.GetPropertyBlock(props);
                props.SetTexture("_BaseMap",art);
                r.SetPropertyBlock(props);
            }
            Cut(root,"Album mount",0,0,-.03f,9.08f,5.25f,"FFFFFF",.12f);
            Print(root,photo,new Vector3(0,0,-.07f),8.8f,4.95f);
            cap=Group(root,"Lift hat");
            Print(cap,crown,crop,2.2f,1.65f);
            surprise=Group(root,"Hidden note",at.x,at.y,-.1f);
            surprise.localScale=Vector3.one*.001f;
            foreach(int i in new[]{-1,1})
                Cut(surprise,"Carrot",i*.72f,.3f,0,.91f,.91f,"FFFFFF",art:"Carrot").localRotation=Quaternion.Euler(0,0,40+i*34);
            Cut(surprise,"Envelope",0,0,-.01f,1.22f,.75f,"FFDC98",.08f);
            for(int i=-1;i<=1;i+=2)
                Cut(surprise,"Crease",i*.28f,.16f,-.018f,.67f,.038f,"AA6447").localRotation=Quaternion.Euler(0,0,31*i);
            Cut(surprise,"Seal",0,0,-.027f,.39f,.39f,"FFFFFF",art:"BookSeal");
        }
    }
}
