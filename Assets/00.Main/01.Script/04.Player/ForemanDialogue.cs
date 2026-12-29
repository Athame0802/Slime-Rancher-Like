using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SlimeRancher.HudController;

namespace SlimeRancher
{
    internal sealed class ForemanDialogue
    {
        enum Face { Normal, Joy, Surprise, Thinking, Flustered }

        readonly PlayerController player;
        readonly PlayerRigBuilder rig;
        readonly GameObject status;
        readonly RectTransform safe, root;
        readonly RawImage portrait;
        readonly TMP_Text speech;
        readonly Button[] options = new Button[4];
        readonly Button back, next, learn, accept;
        readonly Button takeFunds, understood;
        readonly Button preparations;
        readonly Button startParty, confirmParty;
        readonly PartyStatus party;
        float previousScale;

        internal bool IsOpen => root.gameObject.activeSelf;
        internal bool CanTalkTo(Transform target) => rig.CanTalkTo(target);

        internal ForemanDialogue(RectTransform safe, PlayerController player, GameObject status, PartyStatus party)
        {
            this.party = party;
            this.safe = safe;
            this.player = player;
            this.status = status;
            rig = player.GetComponent<PlayerRigBuilder>();
            Vector2 center = Vector2.one * .5f;
            root = HudController.Rect(safe, "Foreman dialogue", new Vector2(.5f, 0), Vector2.zero, new Vector2(980, 490));
            root.pivot = new Vector2(.5f, 0);
            root.anchoredPosition = new Vector2(0, 26);

            portrait = HudController.Rect(root, "Foreman portrait", center, new Vector2(-288, 76),
                new Vector2(360, 360)).gameObject.AddComponent<RawImage>();
            portrait.texture = Resources.Load<Texture2D>("WorkshopUI/ForemanFaces");
            portrait.raycastTarget = false;
            var panel = Card(root, "Dialogue", center, new Vector2(0, -155), new Vector2(960, 180), UiPalette.Ivory, 36);
            var name = Label(panel.transform, "Speaker", new Vector2(0, 47), new Vector2(860, 40),
                24, UiPalette.Headline, true, false);
            name.text = "작업반장";
            speech = Label(panel.transform, "Speech", new Vector2(0, -22), new Vector2(860, 88), 24, Ink, false, false);

            options[0] = Choice("파티 이야기", 0, PartyStory);
            options[1] = Choice("공장 운영", 1, WorkshopAdvice);
            options[2] = Choice("처음 만난 날", 2, () => Reply(Face.Surprise,
                "그날 제일 놀란 건 저였어요. 당근 한 입만 부탁했는데,\n사장님이 도시락을 통째로 건네주셨잖아요!", true));
            options[3] = Choice("대화 종료", 3, () => Close());
            startParty = Choice("파티 시작하기", 0, () =>
            {
                Reply(Face.Joy, "설계도에 적어 둔 약속, 오늘 지키네요. 아, 저기 좀 보세요!\n벌써 마당에 줄을 섰어요. 사장님, 이제 식탁을 돌릴까요?");
                confirmParty.gameObject.SetActive(true);
                EventSystem.current?.SetSelectedGameObject(confirmParty.gameObject);
            });
            confirmParty = Choice("네, 시작해요!", 2, () =>
            {
                var yard = Object.FindFirstObjectByType<PartyYard>();
                if (!yard || !GameManager.Instance.Workshop.CanStartParty) return;
                if (!GameManager.Instance.Workshop.TryStartParty())
                {
                    SetLine(Face.Flustered, "파티 시작을 저장하지 못했어요. 저장 공간을 확인하고 다시 시도해 주세요.");
                    return;
                }
                Close(false);
                StorybookIntro.BeginEnding(player, yard);
            });
            preparations = Choice("파티 준비 현황", -1, () =>
            {
                Close(false);
                party.Open();
            });
            learn = Choice("운반 자동화 배우기", 1, () =>
            {
                GameManager.Instance.Workshop.LearnTransport();
                Close();
            });
            accept = Choice("초대장 받기", 3, () => Close());
            takeFunds = Choice("건축비 받기", 3, () =>
            {
                GameManager.Instance.Workshop.AcceptShopFunds();
                Close();
            });
            understood = Choice("알겠어요", 3, () => Close());
            back = Choice("돌아가기", 3, ShowChoices);
            next = Choice("다음", 3, () =>
            {
                if (GameManager.Instance.Workshop.PartyHeld)
                    Reply(Face.Joy, "그땐 당근 꼬다리 하나를 둘이 나눴죠. 이번엔 하나씩 먹으려고\n두 개를 구웠어요. 작업모 안이 어찌나 뜨끈하던지!");
                else
                    Reply(Face.Flustered, "다들 딱 한 입씩 먹었는데, 남은 건 당근 꼬다리 하나였죠.\n그걸 반으로 나누면서 맘먹었어요. 다음엔 제가 대접하겠다고요.");
            });
            root.gameObject.SetActive(false);
        }

        Button Choice(string text, int row, UnityEngine.Events.UnityAction action) =>
            PauseMenu.AddButton(root, text, new Vector2(316, 165 - row * 64), new Vector2(302, 54),
                row == 3 ? UiPalette.Beige : UiPalette.YellowSoft, action);

        internal bool Open(Transform target)
        {
            if (IsOpen || !CanTalkTo(target)) return false;
            Begin();
            int missing = GameManager.Instance.Workshop.ShopShortfall;
            if (missing > 0)
                ShopLine($"어쩌죠, 상점을 다시 지으려면 {missing}코인이 모자라네요…\n아, 작업모 안에 조금씩 모아 둔 게 있어요. 그걸 보태면 딱 맞겠어요!", takeFunds);
            else ShowChoices();
            return true;
        }

        internal void StopOtherConstruction()
        {
            Begin();
            ShopLine("사, 사장님! 잠깐만요! 그 돈까지 써 버리면 상점을 못 지어요.\n상점부터 지어요. 그래야 우리 물건을 팔아서 다음 건물도 짓죠.", understood);
        }

        void ShopLine(string text, Button action)
        {
            Reply(Face.Flustered, text);
            back.gameObject.SetActive(false);
            action.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(action.gameObject);
        }

        internal void Handover()
        {
            Begin();
            Reply(Face.Joy, "첫 판매에 밥까지 챙겼으니, 이제 약속을 지킬 차례네요!\n슬라임 글자로 쓴 초대장이에요. 탐색 슬라임에게 한 장씩 건네주세요.");
            back.gameObject.SetActive(false);
            accept.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(accept.gameObject);
            GameManager.Instance.Workshop.AnnounceInvitations();
        }

        void Begin()
        {
            takeFunds.gameObject.SetActive(false);
            understood.gameObject.SetActive(false);
            previousScale = Time.timeScale;
            Time.timeScale = 0f;
            player.FreeCursor();
            status.SetActive(false);
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            Fit();
        }

        void PartyStory()
        {
            var w = GameManager.Instance.Workshop;
            if (w.PartyHeld)
                Reply(Face.Joy, "사장님이 사진 찍을 때 다 같이 ‘퐁!’ 했잖아요. 책을 펼치면\n그 소리까지 들리는 것 같아요. 사장님도 들리세요?");
            else if (!w.PartyUnlocked)
                Reply(Face.Joy, "설계도에 쓴 대로 다섯 지역 친구들을 다 부르는 거예요.\n우리 공장에서 기른 당근으로 제가 첫 접시를 차릴게요.");
            else if (w.RemainingInvitations > 0)
                Reply(Face.Normal, "‘이웃에게도 알려 줘.’ 초대장 끝에 제가 이렇게 써 놨어요.\n탐색 슬라임들은 방방곡곡 다니니까 금방 소문이 날 거예요!");
            else if (w.FoodCount < WorkshopProgress.FoodGoal)
                Reply(Face.Thinking, "누가 오든 좋아하는 음식이 하나는 있어야죠. 사장님 도시락에 든 당근처럼요.\n아직 못 챙긴 음식은 제가 목록에 표시해 뒀어요.");
            else if (w.TableStage == 2)
                Reply(Face.Joy, $"이제 식탁에 얹을 원목 상판만 있으면 돼요. 공장에서 번 돈으로\n{WorkshopProgress.TopPrice:N0}코인짜리 상판을 주문하면, 드디어 다 같이 먹을 수 있어요!");
            else
                Reply(Face.Thinking, "긴 식탁 끝에 앉으면 저쪽 끝에 있는 당근은 구경도 못 하잖아요.\n그래서 생각했죠. 식탁을 빙글빙글 돌리면 어떨까 하고요!");
        }

        void WorkshopAdvice()
        {
            var w = GameManager.Instance.Workshop;
            if (w.ShopFunded)
                Reply(Face.Flustered, "제가 보탠 돈은 잘 갖고 계시죠? 빈 부지에 상점부터 다시 지어요.\n팔 곳이 생기면 그다음엔 뭘 지을지 같이 골라 봐요.");
            else if (!w.HasDone(FactoryLesson.PlantCarrot))
                Reply(Face.Normal, "도시락에 있던 그 당근, 이번엔 우리가 직접 길러 볼까요?\n초원에서 당근을 하나 캐서 농장에 심어 주세요.");
            else if (!w.HasDone(FactoryLesson.AssignFarm))
                Reply(Face.Normal, "지시 모드에서 마법을 쓸 줄 아는 친구를 고르고 농장을 짚어 주세요.\n당근을 쑥쑥 키워 달라고 제가 얘기할게요!");
            else if (!w.HasDone(FactoryLesson.HarvestCarrot))
                Reply(Face.Normal, "당근이 자라면 농장에 모아 둘게요. 사장님이 직접 거둬 보실래요?");
            else if (!w.HasDone(FactoryLesson.SellCarrot))
                Reply(Face.Normal, "농장에서 당근이 나오면 상점에 한 번 팔아 보세요.\n당근이 얼마나 잘 팔릴지 저도 궁금해요!");
            else if (!w.HasDone(FactoryLesson.BuildDepot))
                Reply(Face.Normal, "이제 일하는 친구들도 배가 고플 거예요.\n빈 부지에 배급소를 지어 주시면 제가 밥 먹을 곳을 알려 줄게요.");
            else if (!w.PartyUnlocked)
                Reply(Face.Normal, "팔 당근도 좋지만 일하는 친구들 밥부터 챙겨야죠.\n배급소에 당근을 넣어 두면 배고픈 친구들이 찾아와요.");
            else
                Reply(Face.Normal, "운반할 친구를 고르고 출발지부터 짚어 주세요. 목적지를 상점으로 정하면\n가져간 물건을 팔고, 배급소로 정하면 먹을 걸 채워 놔요.");
        }

        void Greet(WorkshopProgress w)
        {
            if (w.PartyHeld)
                SetLine(Face.Joy, "사장님, 옆에 있는 책 한번 펼쳐 보세요. 도시락을 처음 나눠 먹던 날부터\n우리 파티까지, 제가 한 장 한 장 접어 만든 거예요.");
            else if (w.CanStartParty)
                SetLine(Face.Joy, "음식도 다 차렸고 식탁도 잘 돌아가요. 초대장도 다섯 장, 맞죠?\n그런데 저기 오는 친구들은… 하나, 둘… 사장님, 같이 세어 봐요!");
            else if (!w.PartyUnlocked)
                SetLine(Face.Normal, "사장님, 오셨어요? 친구들한테 전할 말이 있으면 저한테 맡기세요.\n사람 말도 슬라임 말도 제가 다 알아들으니까요.");
            else if (w.RemainingInvitations > 0)
                SetLine(Face.Normal, $"남은 초대장은 {w.RemainingInvitations}장이에요. 탐색 슬라임과 교감한 뒤에 건네주세요.\n제가 할 말은 다 적어 놨어요. 그 친구가 온 동네에 알려 줄 거예요.");
            else if (w.FoodCount < WorkshopProgress.FoodGoal)
                SetLine(Face.Joy, $"다섯 지역에 다 소식이 갔대요! 음식은 이제 {WorkshopProgress.FoodGoal - w.FoodCount}가지만 더 챙기면 돼요.\n누가 어떤 접시 앞에 앉을지 벌써 궁금하네요.");
            else
                SetLine(Face.Thinking, w.TableStage switch
                {
                    0 => "음식은 다 모였어요. 이제 회전 식탁을 만들 차례예요.\n조립 키트랑 철제 체결구로 튼튼하게 골조부터 세워 봐요.",
                    1 => "골조가 아주 튼튼해요! 이제 구동 모듈이랑 피복 전선을 달면\n식탁이 스스로 빙글빙글 돌 거예요.",
                    _ => "구동부도 다 달았어요. 마당에 있는 작업대에서 원목 상판만 주문하면 돼요.\n첫 바퀴에 제 앞엔 무슨 접시가 올까요?"
                });
        }

        void ShowChoices()
        {
            var w = GameManager.Instance.Workshop;
            preparations.gameObject.SetActive(party.Available && !w.PartyHeld);
            Greet(w);
            back.gameObject.SetActive(false);
            next.gameObject.SetActive(false);
            foreach (var button in options) button.gameObject.SetActive(true);
            options[0].gameObject.SetActive(!w.CanStartParty);
            startParty.gameObject.SetActive(w.CanStartParty);
            confirmParty.gameObject.SetActive(false);
            bool deferred = GameManager.Instance.Workshop.Transport == TransportLesson.Deferred;
            options[1].gameObject.SetActive(!deferred);
            learn.gameObject.SetActive(deferred);
            accept.gameObject.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(w.CanStartParty ? startParty.gameObject :
                preparations.gameObject.activeSelf ? preparations.gameObject : options[0].gameObject);
        }

        void Reply(Face face, string text, bool hasNext = false)
        {
            SetLine(face, text);
            foreach (var button in options) button.gameObject.SetActive(false);
            preparations.gameObject.SetActive(false);
            startParty.gameObject.SetActive(false);
            confirmParty.gameObject.SetActive(false);
            learn.gameObject.SetActive(false);
            accept.gameObject.SetActive(false);
            next.gameObject.SetActive(hasNext);
            back.gameObject.SetActive(!hasNext);
            EventSystem.current?.SetSelectedGameObject(hasNext ? next.gameObject : back.gameObject);
        }

        void SetLine(Face face, string line)
        {
            // Portrait sheet is arranged from the upper left, UVs from the lower left.
            int index = (int)face;
            portrait.uvRect = new UnityEngine.Rect(index % 3 / 3f, (1 - index / 3) * .5f, 1f / 3f, .5f);
            speech.text = line;
        }

        void Fit()
        {
            float scale = Mathf.Min((safe.rect.width - 32f) / root.rect.width, (safe.rect.height - 56f) / root.rect.height);
            root.localScale = Vector3.one * Mathf.Clamp01(scale);
        }

        internal void Tick(bool escape)
        {
            Fit();
            if (escape) Close();
        }

        internal void Close(bool resume = true)
        {
            if (root == null || !IsOpen) return;
            EventSystem.current?.SetSelectedGameObject(null);
            root.gameObject.SetActive(false);
            status.SetActive(true);
            Time.timeScale = previousScale;
            if (resume) player.ResumeWorldInput();
        }
    }
}
