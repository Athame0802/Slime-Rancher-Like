using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;

namespace SlimeRancher
{
    internal sealed partial class StorybookIntro : MonoBehaviour
    {
        enum Beat { Cover, Opening, Pull, Reveal, Lunch, Gathering, Turn, Turning, Shared, Split, Demo, Dial, Plans, Unroll, Decision, Promise, Stamp, Signed, Done }
        Beat beat;
        int job;
        StoryPaper book;
        Camera lens;
        Canvas overlay;
        RectTransform mouse, glint;
        TMPro.TMP_Text line;
        GameObject pause, confirm;
        Button skip;
        System.Action finished;
        float elapsed, clock, opening, turn, drag, turnFrom;
        float wanted, unitsAtPress;
        bool committed;
        bool held;
        Vector2 start;
        readonly Vector2 center = new(.5f,.5f);

        internal static void Begin(Transform owner, System.Action done)
        {
            var root = new GameObject("Storybook");
            root.transform.SetParent(owner,false);
            root.transform.position = new Vector3(0,1500,0);
            root.AddComponent<StorybookIntro>().Setup(done);
        }

        void Setup(System.Action done)
        {
            finished = done;
            lens = new GameObject("Book lens").AddComponent<Camera>();
            lens.transform.SetParent(transform,false);
            lens.orthographic = false;
            lens.nearClipPlane = .1f;
            lens.farClipPlane = 46;
            lens.backgroundColor = new Color(.51f,.31f,.21f);
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.depth = 50;
            var sun = new GameObject("Reading light").AddComponent<Light>();
            sun.transform.SetParent(transform,false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(.64f,.12f,1));
            sun.shadows = LightShadows.Soft;
            sun.intensity = 3;
            previousSun = RenderSettings.sun;
            RenderSettings.sun = sun;
            book = new StoryPaper(transform);
            MakeOverlay(false);
            RenderBook();
        }

        void MakeOverlay(bool ending)
        {
            overlay = new GameObject("Book UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),
                typeof(GraphicRaycaster)).GetComponent<Canvas>();
            overlay.transform.SetParent(transform,false);
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 10;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new(1440,810);
            scaler.matchWidthOrHeight = 1;
            var caption = UiShapes.Rounded(overlay.transform,"Story",new(0,-333),new(810,79),
                new Color(.12f,.18f,.16f,.94f),36);
            line = Label(caption.transform,"Narration",Vector2.zero,new(770,74),25,Ivory);
            mouse = UiShapes.Rounded(overlay.transform,"Gesture",Vector2.zero,new(32,46),new Color(.19f,.18f,.15f),16).rectTransform;
            UiShapes.Rounded(mouse,"Shell",Vector2.zero,new(27,41),Color.white,13);
            UiShapes.Rounded(mouse,"Left button",new(-6,9),new(10,16),new Color(1,.56f,.12f),5);
            UiShapes.Rounded(mouse,"Wheel",new(1,7),new(3,10),new Color(.21f,.2f,.16f),1);
            glint = Rect(overlay.transform,"Sparkles",center,Vector2.zero,new(64,64));
            glint.gameObject.AddComponent<CanvasRenderer>();
            glint.gameObject.AddComponent<BookSparkles>().raycastTarget = false;
            var shade = Box(overlay.transform,"Paused",center,Vector2.zero,Vector2.zero);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.color = new Color(0,0,0,.58f);
            shade.raycastTarget = true;
            pause = shade.gameObject;
            skip = PauseMenu.AddButton(shade.transform,"건너뛰기",new(0,40),new(256,52),Beige,Ask);
            PauseMenu.AddButton(shade.transform,"계속 보기",new(0,-28),new(256,52),Mint,Resume);
            confirm = Rect(shade.transform,"Confirm",center,Vector2.zero,new(440,200)).gameObject;
            Label(confirm.transform,"Question",new(0,104),new(520,58),26,Ivory,true).text=ending?"엔딩을 건너뛸까요?":"인트로를 건너뛸까요?";
            PauseMenu.AddButton(confirm.transform,"네, 건너뛸게요",new(0,40),new(256,52),Beige,ending?SkipEnding:Finish);
            pause.SetActive(false);
        }

        void Ask()
        {
            skip.gameObject.SetActive(false);
            confirm.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        void Resume()
        {
            pause.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        void TogglePause()
        {
            if (pause.activeSelf) { Resume(); return; }
            CancelDrag();
            confirm.SetActive(false);
            skip.gameObject.SetActive(true);
            pause.SetActive(true);
        }

        void Finish()
        {
            if (beat==Beat.Done) return;
            beat=Beat.Done;
            pause.SetActive(false);
            finished();
            if (!yard)
            {
                RenderSettings.sun=previousSun;
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        void Update()
        {
            if (beat==Beat.Done) return;
            if (GameplayBindings.EscapePressed) { TogglePause(); return; }
            if (pause.activeSelf) return;
            float dt=Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (yard) { TickEnding(dt); return; }
#if UNITY_EDITOR
            if(FullPlayCheck.Running) dt=Mathf.Min(.18f,Time.unscaledDeltaTime*7);
#endif
            clock+=dt;
            elapsed+=dt;
#if UNITY_EDITOR
            if(FullPlayCheck.Running) AutoPointer();
            else
#endif
            {
            if (held && !Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0)) CancelDrag();
            Pointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
            }
            AnimateDrag(dt);
            RenderBook();
        }

        void CancelDrag()
        {
            held=false;
            if (!committed) wanted=0;
        }

        void Advance(Beat next)
        {
            beat=next;
            elapsed=0;
            committed=false;
            wanted=0;
            held=false;
            drag=0;
        }

        Vector2 ScreenPoint(Vector3 local) => lens.WorldToScreenPoint(transform.TransformPoint(local));
        float Unit => lens.pixelHeight/(2*lens.orthographicSize);

        Vector2 Target => beat switch
        {
            Beat.Dial => ScreenPoint(new Vector3(4.98f,-.85f,-.21f)),
            Beat.Unroll => ScreenPoint(new Vector3(.42f,-1.16f,-.65f)),
            Beat.Stamp => ScreenPoint(book.SealPoint),
            Beat.Cover => ScreenPoint(new Vector3(4.44f,-2.36f,-.42f)),
            Beat.Pull => ScreenPoint(new Vector3(1.55f,-1.64f,-.14f)),
            Beat.Lunch => ScreenPoint(new Vector3(-2.15f,-1.55f,-.68f)),
            _ => ScreenPoint(book.corner.localPosition)
        };

        Vector2 Destination => beat switch
        {
            Beat.Pull => Target + Vector2.down * Unit * .95f,
            Beat.Lunch => ScreenPoint(new Vector3(1.55f,-.66f,-1.22f)),
            Beat.Dial => Target+Vector2.down*Unit*1.34f,
            Beat.Unroll => ScreenPoint(new Vector3(4.04f,-1.16f,-.65f)),
            Beat.Stamp => Target,
            Beat.Turn => Target + Vector2.left * Unit * 3.1f,
            _ => Target + Vector2.left * Unit * 1.3f
        };

        void Pointer(Vector2 p,bool down,bool up)
        {
            if (committed || beat is not (Beat.Cover or Beat.Pull or Beat.Lunch or Beat.Dial or Beat.Unroll or Beat.Stamp or Beat.Turn)) return;
            if (down)
            {
                float radius=beat==Beat.Lunch?1f:.66f;
                held=Vector2.Distance(p,Target)<Unit*radius;
                if(beat==Beat.Dial)
                    held=Vector2.Distance(p,ScreenPoint(new Vector3(4.26f,-.85f,-.21f)))<1.21f*Unit;
                if(beat==Beat.Unroll)
                {
                    Vector2 offset=(p-Target)/Unit;
                    held=Mathf.Abs(offset.x)<.54f && Mathf.Abs(offset.y)<1.42f;
                }
                if (beat==Beat.Cover)
                {
                    Vector2 d=(p-ScreenPoint(new Vector3(2.5f,0,-.4f)))/Unit;
                    held=Mathf.Abs(d.x)<2.6f && Mathf.Abs(d.y)<2.5f;
                }
                start=p;
                unitsAtPress=Unit;
            }
            if (!held) return;
            Vector2 delta=(p-start)/unitsAtPress;
            switch(beat)
            {
                case Beat.Cover:
                    if(up) Advance(Beat.Opening);
                    break;
                case Beat.Pull:
                    wanted=Mathf.Clamp01(-delta.y/.95f);
                    committed=wanted>=.9f;
                    break;
                case Beat.Lunch:
                    Vector2 path=Destination-Target;
                    wanted=Mathf.Clamp01(Vector2.Dot(p-start,path)/path.sqrMagnitude);
                    committed=up && Vector2.Distance(p,Destination)<1.31f*Unit;
                    break;
                case Beat.Dial:
                    wanted=Mathf.Clamp01(-delta.y/1.34f);
                    committed=wanted>=.8f;
                    break;
                case Beat.Unroll:
                    wanted=Mathf.Clamp01(delta.x/3.62f);
                    committed=wanted>=.84f;
                    break;
                case Beat.Stamp:
                    if(up && Vector2.Distance(p,Target)<Unit*.68f) Advance(Beat.Signed);
                    break;
                case Beat.Turn:
                    wanted=Mathf.Clamp01(-delta.x/9);
                    if(up && (delta.magnitude<.12f || wanted>.28f))
                    {
                        turnFrom=turn;
                        Advance(Beat.Turning);
                    }
                    break;
            }
            if(up || committed) CancelDrag();
        }

        // The pointer sets a destination. Only the animation clock moves the paper.
        void AnimateDrag(float dt)
        {
            if (beat==Beat.Turn)
                turn=Mathf.MoveTowards(turn,wanted,dt/.85f);
            if (beat is Beat.Dial or Beat.Unroll)
            {
                drag=Mathf.MoveTowards(drag,committed?1:wanted,dt/.68f);
                if(committed && drag>=1)
                {
                    if(beat==Beat.Dial) { job++; Advance(Beat.Demo); }
                    else Advance(Beat.Decision);
                }
                return;
            }
            if (beat!=Beat.Pull && beat!=Beat.Lunch) return;
            float duration=beat==Beat.Pull ? .32f : .42f;
            drag=Mathf.MoveTowards(drag,committed ? 1 : wanted,dt/duration);
            if(committed && drag>=1) Advance(beat==Beat.Pull ? Beat.Reveal : Beat.Gathering);
        }

        void RenderBook()
        {
            if(beat==Beat.Opening)
            {
                opening=Mathf.SmoothStep(0,1,elapsed/1.45f);
                if(opening>=1) Advance(Beat.Pull);
            }
            if(beat==Beat.Reveal && elapsed>=3.6f) Advance(Beat.Lunch);
            if(beat==Beat.Gathering && elapsed>=13.5f) Advance(Beat.Turn);
            if(beat==Beat.Turning)
            {
                turn=Mathf.SmoothStep(turnFrom,1,elapsed/Mathf.Max(.01f,1.14f*(1-turnFrom)));
                if(turn>=1)
                {
                    if(book.Page==6) { Finish(); return; }
                    book.NextPage();
                    turn=0;
                    Advance(book.Page switch
                    {
                        2=>Beat.Shared,3=>Beat.Split,4=>Beat.Demo,5=>Beat.Plans,_=>Beat.Promise
                    });
                }
            }
            UpdateChapter();
            float peak = Mathf.Sin(Mathf.PI*(opening-turn));
            lens.orthographicSize = Mathf.Max(3.94f+1.18f*peak,(3.3f+2.92f*opening)/lens.aspect);
            lens.fieldOfView = 2*Mathf.Rad2Deg*Mathf.Atan(lens.orthographicSize/16);
            lens.transform.localRotation = Quaternion.Euler(-39-6*opening,0,0);
            var focus = new Vector3(2.5f*(1-opening),-.19f,-.45f-1.18f*peak);
            lens.transform.position = transform.position + focus - lens.transform.forward*16;
            bool hintCorner=beat==Beat.Turn && !held;
            float curl=hintCorner ? .13f+.06f*Mathf.Sin(clock*4) : 0;
            if(book.Page==1) PoseMeeting();
            book.Pose(opening,turn,curl);
            if(book.Page>=5)
            {
                book.Sunset(book.Page==6?1:Mathf.SmoothStep(0,1,turn));
            }
            UpdateHints(hintCorner,curl);
        }

        void PoseMeeting()
        {
            float pulled=beat==Beat.Pull?drag:beat>=Beat.Reveal?1:0;
            float reveal=beat==Beat.Reveal?Mathf.SmoothStep(.45f,1,elapsed/.48f):
                beat>Beat.Reveal?1:.45f*pulled;
            book.pull.localPosition=new(1.55f,-1.08f-.95f*pulled,-.16f);
            book.tab.localPosition=new(1.55f,book.pull.localPosition.y,-.12f);
            book.foreman.gameObject.SetActive(reveal>.001f);
            float jump=beat==Beat.Reveal?Mathf.Sin(Mathf.PI*Mathf.Clamp01(elapsed/.75f))*.28f:0;
            book.foreman.localScale=Vector3.one*Mathf.Max(.001f,reveal);
            book.foreman.localPosition=new(1.55f,-.69f,-.12f-jump);
            bool delivered=beat>=Beat.Gathering;
            book.Smile(delivered);
            Vector3 offered = new(1.49f,-.97f,-1.02f);
            book.lunch.localPosition=delivered
                ? Vector3.Lerp(offered,new(-1.13f,-2.34f,-.31f),beat==Beat.Gathering?Mathf.SmoothStep(0,1,elapsed/.65f):1)
                : Vector3.Lerp(new(-2.15f,-1.85f,-.17f),offered,beat==Beat.Lunch?drag:0);
            book.guests.gameObject.SetActive(delivered);
            if(delivered && beat==Beat.Gathering)
                for(int i=0;i<book.guests.childCount;i++)
                    book.guests.GetChild(i).localScale=Vector3.one*Mathf.SmoothStep(0,1,(elapsed-.44f-i*.31f)/.45f);
        }

        void UpdateHints(bool hintCorner,float curl)
        {
            bool ready=beat is Beat.Cover or Beat.Pull or Beat.Lunch or Beat.Dial or Beat.Unroll or Beat.Stamp or Beat.Turn;
            book.corner.gameObject.SetActive(hintCorner);
            book.corner.localPosition=new(4.54f,-2.55f,-.07f-curl);
            mouse.gameObject.SetActive(ready && !held && !committed);
            glint.gameObject.SetActive(ready && !held && !committed);
            if(ready)
            {
                Vector2 origin=new(Screen.width*.5f,Screen.height*.5f);
                float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((clock%2.3f-.38f)/1.24f));
                mouse.anchoredPosition=(Vector2.Lerp(Target,Destination,t)-origin)/overlay.scaleFactor + new Vector2(13,-11);
                glint.anchoredPosition=(Target-origin)/overlay.scaleFactor;
                glint.localScale=Vector3.one*(1+.18f*Mathf.Sin(clock*6));
            }
            string text=book.Page>1 ? Narration() : beat switch
            {
                Beat.Pull => "초원에 도착한 첫날, 저는 나무 그늘에 앉아 도시락을 풀었습니다.",
                Beat.Reveal => "작업모를 쓴 연두색 슬라임이 고개를 쏙 내밀고 제게 물었어요.",
                Beat.Lunch => "“실례지만, 그 당근 한 입만 얻어먹어도 될까요?”",
                Beat.Gathering when elapsed<3.8f => "슬라임이 말을 걸다니! 얼떨결에 도시락을 통째로 건넸어요.",
                Beat.Gathering when elapsed<6.4f => "친구들까지 몰려오자, 제가 다급히 물었어요.",
                Beat.Gathering when elapsed<9 => "“잠깐만요. 한 입이라면서요?”",
                Beat.Gathering when elapsed<11 => "슬라임이 씩 웃으며 대답했어요.",
                Beat.Gathering or Beat.Turn => "“네. 한 입씩이요.”",
                _ => ""
            };
            line.transform.parent.gameObject.SetActive(text.Length>0);
            line.transform.parent.localScale=Vector3.one*Mathf.Min(1,Screen.width/(850f*overlay.scaleFactor));
            line.text=text;
        }

        // Keep page turns and gestures on real time. Only automatic narration uses this clock.
        const float ReadingTime = 1.2f;
        float StoryTime => elapsed / ReadingTime;
        const float DemoLead = 2.4f;

        void UpdateChapter()
        {
            switch(beat)
            {
                case Beat.Shared:
                    book.Share(StoryTime);
                    if(StoryTime>=10) Advance(Beat.Turn);
                    break;
                case Beat.Split:
                    book.Split(StoryTime);
                    if(StoryTime>=12) Advance(Beat.Turn);
                    break;
                case Beat.Demo:
                    book.Demonstrate(job,Mathf.SmoothStep(0,1,elapsed/.65f),Mathf.Max(0,StoryTime-DemoLead),0);
                    if(StoryTime>=DemoLead+5+(job==2?5:0)) Advance(job<2?Beat.Dial:Beat.Turn);
                    break;
                case Beat.Dial:
                    book.Demonstrate(job,1,5,drag);
                    break;
                case Beat.Plans:
                    if(StoryTime>=4) Advance(Beat.Unroll);
                    break;
                case Beat.Unroll:
                    book.Unroll(drag);
                    break;
                case Beat.Decision:
                    book.Unroll(1);
                    if(StoryTime>=19.5f) Advance(Beat.Turn);
                    break;
                case Beat.Promise:
                    if(elapsed>=12) Advance(Beat.Stamp);
                    break;
                case Beat.Signed:
                    book.Sign(StoryTime);
                    if(StoryTime>=6) Advance(Beat.Turn);
                    break;
            }
        }

        string Narration()
        {
            bool done=beat==Beat.Turn;
            if(beat==Beat.Turning) return "";
            float t=StoryTime;
            switch(book.Page)
            {
                case 2:
                    if(!done && t<4) return "슬라임이 퐁, 하고 한 번 더 울자 다들 도시락 앞에 줄을 섰어요.";
                    if(!done && t<7) return "정말로 딱 한 입씩이었어요. 도시락이 금세 비었죠.";
                    return "그게 사람 말도 슬라임 말도 할 줄 아는 작업반장과의 첫 만남이었어요.";
                case 3:
                    if(!done && t<3) return "제 몫으로 남은 건 당근 꼬다리 하나.";
                    if(!done && t<7) return "반장이 그걸 반으로 쪼개더니, 한쪽을 제게 내밀며 말했어요.";
                    return "“다음엔 제가 대접할게요. 여기 친구들이 잘하는 게 참 많거든요.”";
                case 4:
                    if(done || (job==2 && t>=DemoLead+7.4f)) return "“다 같이 일할 곳만 있으면 되는데……”";
                    if(beat==Beat.Demo && t<DemoLead)
                        return job switch
                        {
                            0=>"반장이 제게 분홍 슬라임을 가리키며 말했어요.",
                            1=>"이번엔 반장이 바위 슬라임을 소개했어요.",
                        _=>"반장이 불꽃 슬라임을 가리키며 말했어요."
                        };
                    if(job==2 && t>=DemoLead+5) return "친구들을 바라보던 반장이 나지막이 덧붙였어요.";
                    return job switch
                    {
                        0=>"“분홍이는 씨앗을 깨워요. 보세요, 벌써 당근이 쑥쑥 자라죠?”",
                        1=>"“바위 친구는 단단한 돌 속에서도 광석을 쏙쏙 찾아내요.”",
                        _=>"“불꽃 친구한테 맡기면, 그 광석이 반짝이는 쇳덩이가 돼요!”"
                    };
                case 5:
                    if(beat is Beat.Plans or Beat.Unroll) return "마침 저는 이 초원의 빈 공장 터를 보러 온 길이었습니다.";
                    if(!done && t<2.5f) return "저는 설계도를 펼쳐 반장에게 제안했어요.";
                    if(!done && t<6.1f) return "“그럼 우리, 거기다 공장을 지을까요?";
                    if(!done && t<9.9f) return "먹을 건 직접 기르고, 필요한 도구도 만들고요.";
                    if(!done && t<13.9f) return "남는 물건을 팔면 다들 일한 만큼 벌 수도 있잖아요.”";
                    if(!done && t<15.9f) return "반장이 눈을 반짝이며 제게 말했어요.";
                    return "“그럼 번 돈으로 꼭 하고 싶은 일이 하나 있어요.”";
                default:
                    if(beat==Beat.Promise && t<4) return "그날 저녁, 우리는 설계도 한구석에 첫 약속을 적었습니다.";
                    if(beat==Beat.Promise && t<8) return "‘공장이 자리를 잡으면 다섯 지역의 이웃을 전부 불러 파티를 열 것.’";
                    if(beat is Beat.Promise or Beat.Stamp) return "‘누가 오든 좋아하는 음식이 한 가지는 꼭 있을 것.’";
                    if(!done && t<2.7f) return "반장이 연필을 다시 집어 들고 한 줄을 더 적었어요.";
                    return "‘사장님 몫은 미리 덜어 둘 것.’";
            }
        }

        Light previousSun;
        void OnDestroy()
        {
            if (!yard && RenderSettings.sun && RenderSettings.sun.transform.IsChildOf(transform))
                RenderSettings.sun=previousSun;
            if (yard) RestoreParty();
            else if (!ReferenceEquals(yard,null) && !restored) Time.timeScale=oldScale;
            book?.Dispose();
        }
    }

    internal sealed class BookSparkles : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Star(vh,new Vector2(-26,15),16);
            Star(vh,new Vector2(19,27),12);
            Star(vh,new Vector2(-14,-21),9);
        }

        static void Star(VertexHelper vh,Vector2 center,float radius)
        {
            int first=vh.currentVertCount;
            vh.AddVert(center,Color.white,Vector2.zero);
            for(int i=0;i<8;i++)
            {
                float radians=i*Mathf.PI/4;
                Vector2 point=center+new Vector2(Mathf.Cos(radians),Mathf.Sin(radians))*radius*(i%2==0?1:.31f);
                vh.AddVert(point,new Color(1,.85f,.32f),Vector2.zero);
                vh.AddTriangle(first,first+1+(i+1)%8,first+1+i);
            }
        }
    }
}
