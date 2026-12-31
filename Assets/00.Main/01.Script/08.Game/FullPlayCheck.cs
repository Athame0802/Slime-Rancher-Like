#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimeRancher
{
    internal sealed partial class StorybookIntro
    {
        internal string CheckStep => yard ? scene.ToString() : beat.ToString();
    }

    internal sealed partial class FullPlayCheck : MonoBehaviour
    {
        const string Key="SlimeWorkshop.FullPlay";
        const string Menu="Tools/Slime Workshop/전체 플레이 검사";
        [MenuItem(Menu)]
        static void Run()
        {
            Launch(false);
        }

        [MenuItem("Tools/Slime Workshop/자동 플레이 시작")]
        static void AutoRun()=>Launch(true);

        static void Launch(bool automatic)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            SessionState.SetBool(Key+"Auto",automatic);
            var title=AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScreen.ScenePath);
            if(!title) throw new FileNotFoundException(TitleScreen.ScenePath);
            SessionState.SetString(Key+"Scene",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(Key,true);
            EditorSceneManager.playModeStartScene=title;
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged-=ResetScene;
            EditorApplication.playModeStateChanged+=ResetScene;
        }

        static void ResetScene(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key,false) || state is not (PlayModeStateChange.EnteredPlayMode or PlayModeStateChange.EnteredEditMode)) return;
            var path=SessionState.GetString(Key+"Scene","");
            EditorSceneManager.playModeStartScene=path.Length==0?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            SessionState.EraseBool(Key);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if(!SessionState.GetBool(Key,false)) return;
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/FullPlay",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
            Directory.CreateDirectory(folder);
            GameSave.TestFolder=folder;
            var go=new GameObject("Full play check");
            DontDestroyOnLoad(go);
            go.AddComponent<FullPlayCheck>();
        }

        static readonly ZoneType[] Regions={ZoneType.Dewwind,ZoneType.Beach,ZoneType.Ember,ZoneType.Echolime,ZoneType.Wetland};
        static readonly (FactoryLesson id,string text)[] Tasks={
            (FactoryLesson.CaptureSlime,"농사를 지을 수 있는 슬라임 포획"),
            (FactoryLesson.CollectCarrot,"초원에서 당근 채집"),
            (FactoryLesson.PlantCarrot,"농장에 당근 심기"),
            (FactoryLesson.AssignFarm,"지시 모드로 농장에 슬라임 배치"),
            (FactoryLesson.HarvestCarrot,"농장에서 생산한 당근 수확"),
            (FactoryLesson.SellCarrot,"상점에 당근 판매"),
            (FactoryLesson.BuildDepot,"배급소 건설"),
            (FactoryLesson.SupplyCarrot,"배급소에 당근 넣기")};
        readonly HashSet<string> seen=new();
        string report,hint,photo,previous;
        bool failed,done,returned;
        float since,next;
        StorybookIntro story;
        PlayerController player;
        int errors;
        void Awake()
        {
            report=Path.Combine(GameSave.TestFolder,"report.txt");
            Application.logMessageReceived+=Log;
            Write("START "+report);
            Debug.Log("[FullPlay] "+report);
            Guide("타이틀에서 게임 시작 선택");
            if(SessionState.GetBool(Key+"Auto",false)) StartAuto();
        }
        void Write(string s)=>File.AppendAllText(report,DateTime.Now.ToString("HH:mm:ss ")+s+"\n");
        void Log(string msg,string stack,LogType type)
        {
            if(type is not (LogType.Error or LogType.Exception or LogType.Assert)) return;
            failed=true;
            if(++errors<=20) Write("ERROR "+msg+"\n"+stack);
        }
        void Mark(string s)
        {
            if(seen.Add(s)) Write("OK "+s);
        }
        void Require(bool test,string s)
        {
            if(test) Mark(s);
            else if(seen.Add("FAIL "+s)){ failed=true; Write("FAIL "+s); }
        }
        void Guide(string s)
        {
            if(hint==s) return;
            hint=s;
            since=Time.realtimeSinceStartup;
            Write("NEXT "+s);
        }
        void OnDestroy()
        {
            StopAuto();
            Application.logMessageReceived-=Log;
            if(report!=null) Write(failed?"FAIL":done?"PASS":"INCOMPLETE "+hint);
        }
        void OnGUI()
        {
            var style=new GUIStyle(GUI.skin.box){wordWrap=true,fontSize=14,alignment=TextAnchor.MiddleLeft};
            GUI.Box(new Rect(8,8,Mathf.Min(455,Screen.width-16),65),
                $"QA  {(failed?"오류 확인":done?"완료":"진행 중")}  {(int)(Time.realtimeSinceStartup-since)}초\n{hint}",style);
        }

        void LateUpdate()
        {
            if(done || (!story && Time.realtimeSinceStartup<next)) return;
            next=Time.realtimeSinceStartup+.15f;
            if(!story) story=FindFirstObjectByType<StorybookIntro>();
            var gm=GameManager.Instance;
            if(story && story.isActiveAndEnabled)
            {
                var step=story.CheckStep;
                if(previous!=step) { Write("BOOK "+step); previous=step; }
                Mark(step);
                Guide(step switch {
                    "Pull"=>"풀숲 손잡이 당기기","Lunch"=>"도시락 전달","Dial"=>"종이 돌림판 돌리기",
                    "Unroll"=>"설계도 펼치기","Stamp"=>"도장 찍기","Turn"=>"다음 장 넘기기",
                    "Cover"=>"책 펼치기","Plate"=>"당근 접시를 회전 식탁에 올리기",
                    "Hat"=>"사진 속 작업모 들어 올리기","Envelope"=>"편지 열기","Letter"=>"편지를 읽고 넘기기",
                    "Retry"=>"저장 실패 원인 확인 후 재시도",_=>"연출 감상 · 건너뛰지 않기"});
                if(step=="Dinner" && !seen.Contains("시작 저장") && !seen.Contains("FAIL 시작 저장"))
                    Require(GameSave.TryRead(out var start) && start.workshop.PartyInProgress,"시작 저장");
                if(step=="Credits" && photo==null) CheckSave(gm.Workshop);
                return;
            }
            if(SceneManager.GetActiveScene().path==TitleScreen.ScenePath)
            {
                if(photo!=null){returned=true; Guide("타이틀에서 불러오기 선택");}
                return;
            }
            if(!gm || gm.IsRestoring || gm.gameObject.scene.path!=TitleScreen.GameScene) return;
            if(!player) player=FindFirstObjectByType<PlayerController>();
            if(!player) return;
            var w=gm.Workshop;
            if(!seen.Contains("인트로 검사"))
            {
                foreach(var s in new[]{"Pull","Lunch","Dial","Unroll","Stamp","Signed"}) Require(seen.Contains(s),"인트로 "+s);
                Mark("인트로 검사");
            }
            Require(w.Valid(),"진행 데이터 유효");
            if(w.PartyHeld)
            {
                if(photo==null) CheckSave(w);
                if(!returned){ Guide("ESC 메뉴에서 타이틀로 나가기"); return; }
                if(Time.timeScale<=0){Guide("게임 일시정지 해제 확인");return;}
                Require(photo!=null && w.Memory!=null && JsonUtility.ToJson(w.Memory)==photo,"사진 복원");
                var items=FindObjectsByType<PartyKeepsake>(FindObjectsSortMode.None);
                Require(items.Length==2 && items.Any(x=>x.name=="First party") && items.Any(x=>x.name=="Memory book"),"기념품 2개");
                done=true;
                Guide(failed?"검사 실패 · report.txt 확인":"전체 진행 확인 완료");
                Write(failed?"FAIL":"PASS");
                return;
            }
            if(w.PartyInProgress) { Guide("파티 연출 시작 대기"); return; }
            string todo=null;
            foreach(var task in Tasks)
                if(w.HasDone(task.id)) Mark(task.text); else todo??=task.text;
            if(todo!=null){Guide(todo);return;}
            if(w.NeedsHandover){Guide("작업반장에게 초대장 받기");return;}
            Mark("초대장 수령");
            Mark("운반 "+w.Deliveries+" "+w.Transport);
            foreach(var zone in Regions)
            {
                var name=GameManager.ZoneName(zone);
                if(GameManager.HasPass(zone)) Mark(name+" 해금");
                if(player.HasBond(zone)) Mark(name+" 교감");
                if(w.Invited(zone)) Mark(name+" 초대");
                else todo??=name+(player.HasBond(zone)?" 초대장 전달":" 탐색 슬라임과 교감");
            }
            foreach(var id in WorkshopProgress.PartyFoods)
                if(w.HasFood(id)) Mark("음식 "+id);
                else todo??="음식 기부 · "+ItemCatalog.DisplayName(id);
            foreach(var part in WorkshopProgress.TableParts)
            {
                int n=w.PartsNeeded(part.id);
                Mark(part.id+" "+(part.total-n)+"/"+part.total);
                if(n>0) todo??="식탁 부품 · "+ItemCatalog.DisplayName(part.id)+" "+n+"개";
            }
            Mark("식탁 "+w.TableStage);
            Guide(todo??(w.CanStartParty?"반장과 대화해 파티 시작":$"상판 구매 · {WorkshopProgress.TopPrice} 코인 필요"));
        }

        void CheckSave(WorkshopProgress w)
        {
            foreach(var s in new[]{"Dinner","Plate","Pose","Photo","Hat","Envelope","Letter","Credits"})
                Require(seen.Contains(s),"엔딩 "+s);
            photo=JsonUtility.ToJson(w.Memory);
            Require(w.PartyHeld && w.Memory!=null && GameSave.TryRead(out var data) &&
                data.workshop.PartyHeld && !data.workshop.PartyInProgress && JsonUtility.ToJson(data.workshop.Memory)==photo,
                "크레딧 저장과 사진 일치");
        }
    }
}
#endif
