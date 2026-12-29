using System.Collections.Generic;
using SlimePrototype;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;

namespace SlimeRancher
{
    internal sealed partial class StorybookIntro
    {
        enum Finale { Dinner, Plate, Pose, Photo, Hat, Envelope, Letter, Credits, Retry }
        Finale scene;
        PartyYard yard;
        PlayerController host;
        Transform stage, serving, crown, lid;
        readonly List<Transform> cast = new();
        readonly List<Canvas> hidden = new();
        float oldScale, rotation;
        Light daylight;
        Material originalSky, eveningSky;
        Transform riser;
        Color oldColor, oldAmbient;
        float oldIntensity;
        Quaternion oldDirection;
        Vector3[] places;
        Image flash;
        bool restored, skipping;
        static Vector2 PartyPointer => Mouse.current?.position.ReadValue() ?? (Vector2)Input.mousePosition;
        static bool Pressed => Mouse.current?.leftButton.wasPressedThisFrame ?? Input.GetMouseButtonDown(0);
        Vector3 CenterPoint => yard.Table - Vector3.up*1.1f;

        internal static void BeginEnding(PlayerController player, PartyYard yard)
        {
            var root=new GameObject("One more plate");
            root.transform.position=Vector3.up*1500;
            root.AddComponent<StorybookIntro>().StartDinner(player,yard);
        }

        void StartDinner(PlayerController player, PartyYard venue)
        {
            host=player;
            yard=venue;
            oldScale=Time.timeScale;
            Time.timeScale=0;
            host.WatchingParty=true;
            host.FreeCursor();
            host.ViewCamera.enabled=false;
            foreach(var c in player.GetComponentsInChildren<Canvas>())
                if(c.enabled) { hidden.Add(c); c.enabled=false; }

            stage=new GameObject("Evening party").transform;
            stage.SetParent(yard.transform,false);
            stage.position=CenterPoint;
            lens=new GameObject("Guest camera").AddComponent<Camera>();
            lens.transform.SetParent(transform,false);
            lens.CopyFrom(host.ViewCamera);
            lens.fieldOfView=47;
            lens.nearClipPlane=.05f;
            lens.enabled=true;
            daylight=RenderSettings.sun;
            if(!daylight)
                foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if(l.type==LightType.Directional && l.enabled) { daylight=l; break; }
            oldAmbient=RenderSettings.ambientLight;
            originalSky=RenderSettings.skybox;
            if(originalSky && originalSky.HasProperty("_Zenith"))
            {
                eveningSky=new Material(originalSky);
                eveningSky.SetColor("_Zenith",new Color(.2f,.12f,.41f));
                eveningSky.SetColor("_Daylight",new Color(.79f,.34f,.46f));
                eveningSky.SetColor("_Horizon",new Color(1,.62f,.29f));
                eveningSky.SetColor("_CloudShadow",new Color(.61f,.27f,.45f));
                eveningSky.SetColor("_CloudLight",new Color(1,.7f,.41f));
                RenderSettings.skybox=eveningSky;
            }
            if(daylight)
            {
                oldIntensity=daylight.intensity;
                oldColor=daylight.color;
                oldDirection=daylight.transform.rotation;
                daylight.color=new Color(1,.65f,.42f);
                daylight.intensity=1.08f;
                daylight.transform.rotation=Quaternion.Euler(22,-143,0);
            }
            RenderSettings.ambientLight=new Color(.43f,.32f,.43f);
            foreach(float x in new[]{-2.8f,2.8f})
            {
                var lamp=new GameObject("Supper light").AddComponent<Light>();
                lamp.transform.SetParent(stage,false);
                lamp.transform.localPosition=new(x,3,1);
                lamp.color=new Color(1,.72f,.45f);
                lamp.intensity=5;
                lamp.range=7;
            }
            riser=new GameObject("Photo bench").transform;
            riser.SetParent(stage,false);
            WorkshopVisuals.Box(riser,"Seat",new(0,1.06f,0),new(7.4f,.16f,.78f),0xDE9651);
            WorkshopVisuals.Box(riser,"Trim",new(0,.91f,0),new(7.32f,.15f,.69f),0x508979);
            for(int i=-3;i<=3;i+=2)
                WorkshopVisuals.Box(riser,"Leg",new(i,.45f,0),new(.24f,.9f,.62f),0x965737);
            places=new Vector3[yard.Settings.Length];
            for(int i=0;i<places.Length;i++) places[i]=yard.Settings[i].localPosition;

            foreach(string species in new[]{"Foreman","Pink","Rock","Water","Fire","Dewseed",
                "ShellHorn","ApplePeel","BuoyPack","CoralPincer","ChalkGrain","CushionCotton"})
            {
                var prefab=Resources.Load<GameObject>("Slimes/"+species+"Slime");
                // Clone only the animated model. Party guests have no jobs, physics or save identity.
                var rig=Instantiate(prefab.GetComponentInChildren<SlimeRig>(),stage,false);
                rig.name=species+" guest";
                rig.transform.localScale=Vector3.one*(species=="Foreman"?1.26f:.91f);
                var body=rig.GetComponentInChildren<SlimePrototypeBody>();
                body.viewCamera=lens;
                body.SetExpression(SlimeExpression.Happy);
                rig.GetComponent<Animator>().updateMode=AnimatorUpdateMode.UnscaledTime;
                rig.Play(SlimeMotion.Idle);
                cast.Add(rig.transform);
                if(species=="Foreman") crown=body.transform.parent.Find("Crown");
            }

            serving=new GameObject("Roasted carrots").transform;
            serving.SetParent(stage,false);
            WorkshopVisuals.Disc(serving,"Gilt rim",Vector3.zero,new(1.13f,.07f,1.13f),0xE8A14D);
            WorkshopVisuals.Disc(serving,"Porcelain",Vector3.up*.04f,new(1.04f,.04f,1.04f),0xFFF4D7);
            for(int i=0;i<3;i++)
            {
                var carrot=FieldPickup.MakeVisual(new ItemStack(ItemId.Carrot,1),serving).transform;
                var bounds=carrot.GetComponentInChildren<Renderer>().bounds;
                foreach(var r in carrot.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
                float scale=.51f/Mathf.Max(.01f,bounds.size.magnitude);
                carrot.localPosition=new Vector3((i-1)*.25f,.24f,0)+(carrot.position-bounds.center)*scale;
                carrot.localScale*=scale;
            }
            lid=new GameObject("Cloche").transform;
            lid.SetParent(serving,false);
            WorkshopVisuals.Bead(lid,"Dome",Vector3.up*.16f,new(1.05f,.68f,1.05f),0xFFEAC1);
            WorkshopVisuals.Bead(lid,"Handle",Vector3.up*.56f,new(.18f,.16f,.18f),0xD89436);
            MakeOverlay(true);
            flash=HudController.Box(overlay.transform,"Flash",center,Vector2.zero,Vector2.zero);
            flash.rectTransform.anchorMin=Vector2.zero;
            flash.rectTransform.anchorMax=Vector2.one;
            flash.raycastTarget=false;
            flash.color=Color.clear;
            flash.transform.SetAsFirstSibling();
            pause.transform.SetAsLastSibling();
            TickEnding(0);
        }

        static float Ease(float t,float start,float duration) => Mathf.SmoothStep(0,1,(t-start)/duration);

        void Next(Finale next)
        {
            scene=next;
            elapsed=drag=wanted=0;
            held=committed=false;
        }

        void Look(Vector3 local,Vector3 aim)
        {
            lens.transform.SetPositionAndRotation(CenterPoint+local,Quaternion.LookRotation(aim-local));
        }

        void Arrange(float t,float photo)
        {
            Vector3 close=new(0,2.45f,5.31f), aim=new(0,.82f,1.69f);
            float approach=Ease(t,8,5);
            Look(Vector3.Lerp(Vector3.Lerp(new(-1.25f,2.66f,7.28f),close,approach),new(0,2.55f,7.05f),photo),
                Vector3.Lerp(Vector3.Lerp(new(0,.86f,.32f),aim,approach),new(0,1.22f,.68f),photo));
            riser.localPosition=new(0,-1.2f+1.48f*photo,-2.03f);
            for(int i=0;i<cast.Count;i++)
            {
                Transform guest=cast[i];
                float arrival=i<8?1:Ease(t,16+(i-8)*.55f,1.6f);
                guest.gameObject.SetActive(arrival>0);
                if(arrival<=0) continue;
                float a=(i-4)*.53f;
                if(i==1) a-=Mathf.PI*2*(1-Ease(t,4,4));
                Vector3 spot=i switch
                {
                    0=>new(-1.32f,.18f,2.13f),
                    >=8=>new((i%2==0?1:-1)*(2.14f+(i-8)*.49f+3*(1-arrival)),0,1.52f),
                    _=>new(2.58f*Mathf.Sin(a),0,-2.48f*Mathf.Cos(a))
                };
                Vector3 pose=i switch
                {
                    0=>new(0,0,2.54f),
                    1=>new(-1.22f,0,2.47f),
                    2=>new(1.22f,0,2.47f),
                    3=>new(-2.36f,0,1.65f),
                    4=>new(2.36f,0,1.65f),
                    _=>new((i-8)*1.04f,1.42f,-2.03f)
                };
                float hop=Mathf.Abs(Mathf.Sin(clock*4+i))* .12f*(1-photo);
                guest.localPosition=Vector3.Lerp(spot,pose,photo)+Vector3.up*(hop+Mathf.Sin(photo*Mathf.PI)*1.03f);
                guest.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(lens.transform.position-guest.position,Vector3.up));
            }
            Vector3 hand=new(.06f,1.09f,2.83f);
            Vector3 place=new(0,1.25f,.42f);
            serving.localPosition=Vector3.Lerp(hand,place,drag)+Vector3.up*(.53f*Mathf.Sin(drag*Mathf.PI));
            serving.gameObject.SetActive(t>=10);
            lid.localPosition=Vector3.up*(Ease(t,13,1.2f)*1.9f);
            lid.gameObject.SetActive(t<14.2f);
            var bite=serving.GetChild(3);
            if(t>=19 && bite.gameObject.activeSelf)
            {
                if(t>=20) bite.gameObject.SetActive(false);
                else bite.position=Vector3.Lerp(serving.position+Vector3.up*.26f,lens.transform.position,Ease(t,19,1));
            }
        }

        void TurnTable(float dt)
        {
            rotation+=dt*10;
            for(int i=0;i<places.Length;i++)
            {
                var plate=yard.Settings[i];
                var pivot=new Vector3(0,places[i].y,.72f);
                plate.localPosition=pivot+Quaternion.Euler(0,rotation,0)*(places[i]-pivot);
                plate.localRotation=Quaternion.Euler(0,rotation,0);
            }
        }

        void Prompt(Vector2 from,Vector2 to)
        {
            mouse.gameObject.SetActive(!held && !committed);
            glint.gameObject.SetActive(!held && !committed);
            Vector2 origin=new(Screen.width*.5f,Screen.height*.5f);
            glint.anchoredPosition=(from-origin)/overlay.scaleFactor;
            glint.localScale=Vector3.one*(1+.18f*Mathf.Sin(clock*6));
            mouse.anchoredPosition=(Vector2.Lerp(from,to,Ease(clock%2.3f,.38f,1.24f))-origin)/overlay.scaleFactor+new Vector2(13,-11);
        }

        bool Gesture(Vector2 from,Vector2 to,float radius,float dt)
        {
            Prompt(from,to);
            Vector2 p=PartyPointer;
            bool press=Pressed, down=Mouse.current?.leftButton.isPressed ?? Input.GetMouseButton(0);
#if UNITY_EDITOR
            if(FullPlayCheck.Running)
            {
                p=Vector2.Lerp(from,to,(elapsed-.5f)/.7f);
                press=!held && elapsed>=.5f;
                down=true;
            }
#endif
            if(!committed && press && Vector2.Distance(from,p)<radius)
            {
                held=true;
                start=p;
            }
            if(held)
            {
                var path=to-from;
                wanted=Mathf.Clamp01(Vector2.Dot(p-start,path)/Mathf.Max(1,path.sqrMagnitude));
                if(wanted>.8f) committed=true;
                if(committed || !down) CancelDrag();
            }
            drag=Mathf.MoveTowards(drag,committed?1:wanted,dt/.56f);
            return committed && drag>=1;
        }

        // The two new speaker cues hold the dinner tableau at the original dialogue marks.
        const float PoseDuration=9.8f;
        static float DinnerTime(float read)
        {
            if(read<=11) return read;
            if(read<=16.5f) return Mathf.Max(11,read-2.5f);
            return Mathf.Max(14,read-5);
        }

        void TickEnding(float dt)
        {
            if(scene==Finale.Retry) return;
            clock+=dt;
            elapsed+=dt;
            mouse.gameObject.SetActive(false);
            glint.gameObject.SetActive(false);
            if(scene<=Finale.Pose)
            {
                float t=scene==Finale.Dinner?DinnerTime(StoryTime):21;
                TurnTable(dt*Ease(t,2.7f,1));
                if(scene==Finale.Pose) drag=1;
                Arrange(t,scene==Finale.Pose?Ease(elapsed,3.5f,4.5f):0);
                if(scene==Finale.Dinner)
                {
                    line.text=StoryTime switch
                    {
                        <4=>"그날 저녁, 저는 초대장을 다섯 장만 쓴 게 맞는지 세 번이나 물었습니다.",
                        <8=>"열아홉 가지 음식이 돌기 시작하자, 한 친구가 접시를 따라 달렸어요.",
                        <11=>"가만히 있어도 돌아온다는 걸 깨닫기까지 딱 한 바퀴가 걸렸죠.",
                        <13.5f=>"반장이 따로 챙겨 온 접시를 보고 제가 물었어요.",
                        <16.5f=>"“반장님, 그건 누구 거예요?”",
                        <19=>"반장이 제 앞으로 접시를 밀어 주며 말했어요.",
                        <22=>"“이번엔 사장님부터 드세요.”",
                        _=>"그때 마지막 집까지 다녀온 친구들이 도착했어요. 저는 얼른 한 입 먹고…"
                    };
                    if(t>=21) Next(Finale.Plate);
                }
                else if(scene==Finale.Plate)
                {
                    line.text="다 같이 먹으려고 남은 접시를 들었어요.";
                    if(Gesture(lens.WorldToScreenPoint(CenterPoint+new Vector3(.06f,1,2.83f)),
                        lens.WorldToScreenPoint(CenterPoint+new Vector3(0,1.25f,.42f)),Screen.height*.21f,dt))
                        Next(Finale.Pose);
                }
                else
                {
                    line.text=elapsed switch
                    {
                        <2.5f=>"저는 반장을 불렀어요.",
                        <5.6f=>"“반장님, 한 접시 더 부탁해요!”",
                        <8=>"저는 카메라를 들고 친구들에게 외쳤어요.",
                        _=>"“자, 다 같이…… 퐁!”"
                    };
                    if(elapsed>=PoseDuration) TakePhoto();
                }
                return;
            }
            LastPage(dt);
        }

        void SkipEnding()
        {
            Resume();
            if(scene==Finale.Retry) return;
            if(scene==Finale.Credits || GameManager.Instance.Workshop.PartyHeld) { EndParty(); return; }
            if(scene<=Finale.Pose)
            {
                skipping=true;
                Next(Finale.Pose);
                elapsed=PoseDuration;
            }
            else CompleteEnding(true);
        }

        GameObject retry;
        void CompleteEnding(bool skipCredits)
        {
            if(letter) letter.gameObject.SetActive(false);
            var progress=GameManager.Instance.Workshop;
            if(!progress.PartyHeld && !progress.CompleteParty(snapshot))
            {
                Next(Finale.Retry);
                line.text="사진과 엔딩을 저장하지 못했어요. 저장 공간을 확인해 주세요.";
                if(!retry)
                    retry=PauseMenu.AddButton(overlay.transform,"다시 저장",new(0,-205),new(230,54),Mint,
                        ()=>CompleteEnding(skipCredits)).gameObject;
                return;
            }
            if(retry) retry.SetActive(false);
            yard.RestoreMemory(progress.Memory);
            if(skipCredits) EndParty();
            else Next(Finale.Credits);
        }

        void EndParty()
        {
            beat=Beat.Done;
            RestoreParty();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void RestoreParty()
        {
            if(restored) return;
            restored=true;
            if(daylight)
            {
                daylight.color=oldColor;
                daylight.intensity=oldIntensity;
                daylight.transform.rotation=oldDirection;
            }
            RenderSettings.ambientLight=oldAmbient;
            if(eveningSky)
            {
                RenderSettings.skybox=originalSky;
                Destroy(eveningSky);
            }
            if(stage) Destroy(stage.gameObject);
            if(places!=null)
                for(int i=0;i<places.Length;i++)
                    if(yard.Settings[i]) yard.Settings[i].SetLocalPositionAndRotation(places[i],Quaternion.identity);
            foreach(var c in hidden) if(c) c.enabled=true;
            Time.timeScale=oldScale;
            if(host)
            {
                host.WatchingParty=false;
                host.ViewCamera.enabled=true;
                host.ResumeWorldInput();
            }
            if(bare) Destroy(bare);
            if(hatArt) Destroy(hatArt);
        }
    }
}
