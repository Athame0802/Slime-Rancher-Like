using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static SlimeRancher.WorkshopVisuals;


namespace SlimeRancher
{
    internal sealed class PartyKeepsake : MonoBehaviour
    {
        PartyYard yard;
        bool frame;
        Material frameMaterial;
        PlayerController viewer;
        GameObject panel;
        Canvas hud;
        float scale;
        internal string Hint => frame ? "단체 사진 보기" : "추억의 동화책 열기";

        internal static GameObject Place(PartyYard owner)
        {
            if(!GameManager.Instance.TryGetFactoryEntrance(out var gate,out var facing)) return null;
            var desk=new GameObject("Memory desk").transform;
            desk.SetParent(owner.transform,false);
            desk.SetPositionAndRotation(gate+facing*new Vector3(-4.1f,0,3.6f),facing);
            Box(desk,"Oak",new(0,.85f,0),new(2.16f,.15f,.95f),0xBA774B,solid:true);
            for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2)
                    Box(desk,"Leg",new(.86f*i,.42f,.33f*j),new(.13f,.84f,.13f),Teal,solid:true);
            var album=Box(desk,"Memory book",new(.52f,1.04f,.05f),new(.71f,.21f,.78f),Teal,solid:true);
            var book=album.AddComponent<PartyKeepsake>();
            book.yard=owner;
            Box(desk,"Leaf edges",new(.52f,1.04f,.06f),new(.72f,.116f,.79f),Cream);
            Box(desk,"Bookmark",new(.72f,1.15f,.06f),new(.06f,.025f,.79f),Gold);
            Disc(desk,"Medallion",new(.48f,1.15f,.05f),new(.35f,.03f,.35f),Gold);
            Disc(desk,"Ivory",new(.48f,1.17f,.05f),new(.29f,.02f,.29f),Cream);
            var frame=Box(desk,"First party",new(-.47f,1.31f,-.11f),new(1.14f,.75f,.11f),Gold,solid:true);
            var picture=frame.AddComponent<PartyKeepsake>();
            picture.frame=true;
            picture.yard=owner;
            var image=new GameObject("Print",typeof(MeshFilter),typeof(MeshRenderer));
            image.transform.SetParent(desk,false);
            image.transform.localPosition=new(-.47f,1.31f,-.049f);
            image.transform.localRotation=Quaternion.Euler(0,180,0);
            image.transform.localScale=new(1.04f,.585f,1);
            image.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            picture.frameMaterial=new Material(Resources.Load<Shader>("StoryPaper"));
            picture.frameMaterial.SetTexture("_BaseMap",owner.Portrait);
            picture.frameMaterial.SetVector("_Shape",new(1,1,0,7));
            image.GetComponent<MeshRenderer>().sharedMaterial=picture.frameMaterial;
            return desk.gameObject;
        }

        internal bool Open(PlayerController player)
        {
            if(viewer || player.WatchingParty) return false;
            viewer=player;
            scale=Time.timeScale;
            Time.timeScale=0;
            viewer.WatchingParty=true;
            viewer.FreeCursor();
            hud=player.transform.Find("HUD").GetComponent<Canvas>();
            hud.enabled=false;
            panel=new GameObject("Memories",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            panel.transform.SetParent(yard.transform,false);
            var canvas=panel.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=12;
            var scaler=panel.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new(1440,810);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var shade=HudController.Box(panel.transform,"Backdrop",Vector2.zero,Vector2.zero,Vector2.zero);
            shade.rectTransform.anchorMax=Vector2.one;
            shade.color=new Color(.05f,.09f,.1f,.77f);
            if(frame)
            {
                var photo=HudController.Rect(panel.transform,"First party",new(.5f,.5f),new(0,38),new(1152,648));
                photo.gameObject.AddComponent<RawImage>().texture=yard.Portrait;
            }
            else
            {
                var block=UiShapes.Rounded(panel.transform,"Album",Vector2.zero,new(470,355),UiPalette.Ivory,32);
                HudController.Label(block.transform,"Title",new(0,114),new(425,50),31,UiPalette.Ink,true).text="추억의 동화책";
                PauseMenu.AddButton(block.transform,"인트로  ·  첫 만남",new(0,41),new(350,52),UiPalette.Mint,Intro);
                PauseMenu.AddButton(block.transform,"엔딩  ·  한 접시 더",new(0,-24),new(350,52),UiPalette.Mint,Ending);
            }
            PauseMenu.AddButton(panel.transform,"닫기",new(0,frame?-343:-107),new(212,48),UiPalette.Beige,Close);
            return true;
        }

        void Update()
        {
            if(panel && panel.activeSelf && GameplayBindings.EscapePressed) Close();
        }

        void Intro()
        {
            panel.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
            StorybookIntro.Begin(panel.transform.parent,Close);
        }

        void Ending()
        {
            var player=viewer;
            Close();
            StorybookIntro.BeginEnding(player,yard);
        }

        void Close()
        {
            if(!viewer) return;
            if(panel) Destroy(panel);
            EventSystem.current?.SetSelectedGameObject(null);
            Time.timeScale=scale;
            viewer.WatchingParty=false;
            hud.enabled=true;
            viewer.ResumeWorldInput();
            viewer=null;
        }

        void OnDestroy()
        {
            if(!ReferenceEquals(viewer,null)) Time.timeScale=scale;
            if(frameMaterial) Destroy(frameMaterial);
        }
    }
}
