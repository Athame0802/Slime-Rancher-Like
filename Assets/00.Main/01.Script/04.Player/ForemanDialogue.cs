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

            options[0] = Choice("파티 이야기", 0, () => Reply(Face.Joy,
                "다들 좋아하는 음식이 하나씩은 있어야죠!\n저는 당근 접시 옆에 앉을래요."));
            options[1] = Choice("공장 운영", 1, () => Reply(Face.Thinking,
                "농장에서 상점까지 자꾸 오가신다고요?\n운반을 잘하는 친구에게 출발지와 목적지를 알려 주세요."));
            options[2] = Choice("처음 만난 날", 2, () => Reply(Face.Surprise,
                "그날 도시락에 당근 꼬다리 하나밖에 안 남았다고요?!", true));
            options[3] = Choice("대화 종료", 3, () => Close());
            startParty = Choice("파티 시작하기", 0, () =>
            {
                Reply(Face.Joy, "식탁도 다 차렸고, 다섯 지역 친구들도 오고 있대요!\n사장님, 이제 파티를 시작할까요?");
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
            next = Choice("다음", 3, () => Reply(Face.Flustered,
                "한 입씩만 먹자고 했는데…… 친구들이 그렇게 많이 올 줄은 몰랐어요.\n이번엔 사장님 몫을 꼭 챙겨 둘게요."));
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
                ShopLine($"어쩌죠… 상점이 없으면 아무것도 못 팔 텐데요. 아, 잠깐만요!\n제가 작업모 안에 모아 둔 돈이 있어요. 모자란 {missing}코인, 제가 보탤게요!", takeFunds);
            else ShowChoices();
            return true;
        }

        internal void StopOtherConstruction()
        {
            Begin();
            ShopLine("사, 사장님! 잠깐만요! 그건 제가 한 푼씩 모은 돈이라고요…\n먼저 상점부터 지어요. 그래야 당근도 팔고 다른 건물도 지을 수 있잖아요.", understood);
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
            Reply(Face.Joy, "첫 판매에 배급까지 해냈네요! 슬라임 글자로 초대장 다섯 장을 썼어요.\n각 지역의 탐험 슬라임에게 건네면 친구들에게 파티 소식을 전해 줄 거예요.");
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

        void ShowChoices()
        {
            var w = GameManager.Instance.Workshop;
            preparations.gameObject.SetActive(party.Available);
            SetLine(Face.Normal, party.Available
                ? $"사장님, 지금까지 모은 음식은 {w.FoodCount}종이고 남은 초대장은 {w.RemainingInvitations}장이에요.\n회전 식탁 준비도 같이 확인해 볼까요?"
                : "사장님, 어서 오세요! 오늘은 무슨 얘기를 해 볼까요?");
            back.gameObject.SetActive(false);
            next.gameObject.SetActive(false);
            foreach (var button in options) button.gameObject.SetActive(true);
            options[0].gameObject.SetActive(!w.CanStartParty);
            startParty.gameObject.SetActive(w.CanStartParty);
            confirmParty.gameObject.SetActive(false);
            if (w.PartyHeld) SetLine(Face.Joy, "그렇게 큰 식탁이 꽉 찰 줄은 몰랐어요! 다음에도 다 같이 먹어요.");
            bool deferred = GameManager.Instance.Workshop.Transport == TransportLesson.Deferred;
            options[1].gameObject.SetActive(!deferred);
            learn.gameObject.SetActive(deferred);
            accept.gameObject.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(party.Available ? preparations.gameObject : options[0].gameObject);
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
