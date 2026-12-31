using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using static SlimeRancher.HudController;
using static SlimeRancher.UiPalette;
using Plot = SlimeRancher.FactoryExpansion.Plot;
using Object = UnityEngine.Object;

namespace SlimeRancher
{
    internal sealed partial class FactoryUI
    {
        enum ScreenMode { Closed, Actions, Confirm, Buy, Move, Desk }
        ScreenMode mode;
        readonly PlayerController player;
        readonly RectTransform safe;
        readonly Image overlay;
        readonly GameObject status;
        FactoryExpansion Plan => FactoryExpansion.Active;
        Camera Camera => player.ViewCamera;
        Plot source, purchase;
        Vector3 cameraPosition;
        Quaternion cameraRotation;
        float oldScale, oldFov, oldNear, oldFar;
        bool oldOrtho;
        internal bool IsOpen => mode != ScreenMode.Closed;
        bool Overhead => mode is ScreenMode.Buy or ScreenMode.Move;
        RectTransform page;
        TMP_Text notice;
        Transform originGhost, targetGhost;
        Plot previewPlot;
        Material previewMaterial;
        readonly List<Renderer> hidden = new();
        Material blue, green, red;
        static readonly Vector2 Mid = Vector2.one * .5f;

        internal FactoryUI(RectTransform safe, PlayerController player, GameObject status)
        {
            this.status = status;
            this.safe = safe;
            this.player = player;
            overlay = Box(safe, "Factory overlay", Mid, default, default);
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.raycastTarget = true;
            overlay.gameObject.SetActive(false);
        }

        static Image Tile(Transform parent, string name, float x, float y, float w, float h, Color tint, float radius = 15)
        {
            if (tint == Ivory || tint == Beige)
                return MenuArt.Inset(parent, name, new(x,y), new(w,h));
            if (name is "Food balance" or "Transport")
            {
                // Sprite import can scale both the texture and its pixels-per-unit.
                // Match horizontal cap scaling to the displayed height.
                var sprite = MenuArt.Get("Satin");
                float scale = sprite.rect.height * parent.GetComponentInParent<Canvas>().referencePixelsPerUnit
                              / (sprite.pixelsPerUnit * h);
                var face = MenuArt.Art(parent, name, new(x,y), new(w,h), "Satin", scale);
                face.color = tint == Mint ? new Color32(126, 231, 199, 255) : tint;
                return face;
            }
            // Route lines and map markers carry their own data colours.
            return UiShapes.Rounded(parent, name, new(x,y), new(w,h), tint, radius);
        }
        static TMP_Text Text(Transform parent, string value, float x, float y, float width, int size = 17,
            bool left = false, Color? color = null, float height = 32)
        {
            var label = Label(parent, "Label", new(x,y), new(width,height), size, color ?? HudController.TextInk, true, !left);
            if (!color.HasValue) MenuArt.Letter(label);
            label.text = value;
            return label;
        }
        static void Click(Image image, UnityEngine.Events.UnityAction action)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<HoverButton>();
            button.onClick.AddListener(GameAudio.PlayUiSlot);
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }
        static Image Action(Transform parent, string label, float x, float y, float width, Color tint,
            UnityEngine.Events.UnityAction click, float height = 42)
        {
            var image = MenuArt.ButtonFace(parent, label, new(x,y), new(width,height), tint);
            float inset = Mathf.Min(width * .18f, height * .44f);
            Text(image.transform,label,0,0,width-2*inset,height >= 40 ? 18 : 16, height: height-10);
            Click(image,click);
            return image;
        }

        void ClearPage()
        {
            if (page != null) { page.gameObject.SetActive(false); Object.Destroy(page.gameObject); }
            notice = null;
        }

        void Page(ScreenMode next, float w, float h)
        {
            ClearPage();
            mode = next;
            overlay.color = Overhead ? new Color(.06f,.16f,.19f,.09f) : new Color(.16f,.12f,.08f,.55f);
            page = MenuArt.Frame(overlay.transform, "Factory panel", default, new(w,h)).rectTransform;
            Fit();
        }

        void Fit()
        {
            float scale = Mathf.Min(1f,(safe.rect.width-32)/page.sizeDelta.x,(safe.rect.height-34)/page.sizeDelta.y);
            page.localScale = Vector3.one * Mathf.Max(.05f,scale);
            if (Overhead) page.anchoredPosition = new(0,-safe.rect.height*.5f + 20 + page.sizeDelta.y*scale*.5f);
        }

        void Begin()
        {
            status.SetActive(false);
            oldScale = Time.timeScale;
            Time.timeScale = 0f;
            GameManager.ClearSelection();
            player.FreeCursor();
            overlay.gameObject.SetActive(true);
            overlay.transform.SetAsLastSibling();
        }

        Plot FindInteractionPlot(Transform target)
        {
            if (Plan == null || target == null) return null;
            var p = Plan.plots.Find(p => p.owned && p.occupant != null && target.IsChildOf(p.occupant));
            if (p == null || p.Empty != null || p.Stock is { IsReady: false }) return null;
            return GameManager.Instance.IsWorkMode || p.Table != null ? p : null;
        }

        internal string InteractionLabel(Transform target)
        {
            if (FindInteractionPlot(target) == null) return "";
            return GameManager.Instance.IsWorkMode ? "건물 관리" : "작업 관리";
        }

        internal bool Open(Transform target)
        {
            var plot = FindInteractionPlot(target);
            if (plot == null) return false;
            source = plot;
            Begin();
            if (plot.Table != null && !GameManager.Instance.IsWorkMode) OpenDesk();
            else Actions();
            return true;
        }

        void Actions()
        {
            Page(ScreenMode.Actions, 490, 278);
            Box(page,"Building",Mid,new(-158,81),new(76,76),source.Icon);
            Text(page,source.Name,27,83,268,26);
            var point = source.Stock;
            if (point is WorkStation || point is Shop || source.Table != null)
                Action(page,source.Table != null ? "작업 관리" : point is Shop ? "상점 열기" : "작업장 설정 · 수령함",0,14,412,Yellow,() =>
                {
                    if (source.Table != null) { OpenDesk(); return; }
                    Close();
                    player.Workshop.Open(point.transform);
                });
            else Text(page,$"보관 중  {point.Count} / {point.Capacity}",0,14,380);
            Action(page,"이동",-106,-43,200,Mint,() => TopView(true));
            Action(page,"철거",106,-43,200,AlertFill,ConfirmDemolition);
            Action(page,"닫기 · ESC",0,-99,166,Beige,Close,34);
        }

        void ConfirmDemolition()
        {
            Page(ScreenMode.Confirm,520,246);
            Text(page,source.Name+" 철거",0,76,460,24);
            Text(page,"작업 배정을 해제하고 보관품과 동물을 부지에 내려놓습니다.\n건축비와 진행 중인 작업은 복구되지 않습니다.",0,10,480,16,false,null,72);
            Action(page,"취소",-113,-72,210,Beige,Actions);
            Action(page,"철거 확정",113,-72,210,AlertFill,() => { Plan.Demolish(source); Close(); });
        }

        internal void Expand()
        {
            if (Plan == null || IsOpen) return;
            Begin();
            TopView(false);
        }

        void TopView(bool move)
        {
            var view = Camera;
            cameraPosition = view.transform.localPosition;
            cameraRotation = view.transform.localRotation;
            oldNear = view.nearClipPlane;
            oldFar = view.farClipPlane;
            oldOrtho = view.orthographic;
            oldFov = view.fieldOfView;
            view.orthographic = false;
            view.farClipPlane = 140;
            view.nearClipPlane = 5;
            purchase = null;
            if (move)
            {
                var shader = Resources.Load<Shader>("FactoryGhost");
                blue = new Material(shader) { color = new Color(.12f,.54f,1f,.48f) };
                green = new Material(shader) { color = new Color(.55f,1f,.18f,.54f) };
                red = new Material(shader) { color = new Color(1f,.14f,.15f,.52f) };
                originGhost = new GameObject("Original site").transform;
                targetGhost = new GameObject("Proposed site").transform;
                originGhost.position = targetGhost.position = source.occupant.position;
                foreach (var r in source.occupant.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || r.forceRenderingOff) continue;
                    if (r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                    {
                        CopyMesh(filter,originGhost,blue);
                        CopyMesh(filter,targetGhost,green);
                    }
                    hidden.Add(r);
                    r.forceRenderingOff = true;
                }
            }
            DrawOverhead(move);
        }

        readonly List<(Plot plot, Image tile)> markers = new();
        void DrawOverhead(bool move)
        {
            Page(move ? ScreenMode.Move : ScreenMode.Buy, 990,100);
            markers.Clear();
            foreach (var p in Plan.plots)
            {
                if (!move && !Plan.Available(p)) continue;
                var marker = Tile(page,"Parcel",0,0,112,70,Color.clear,13);
                markers.Add((p,marker));
                if (move)
                {
                    Click(marker, () => { if (Plan.Move(source,p)) Close(); });
                }
                else
                {
                    marker.color = p == purchase ? Yellow : new Color(.93f,1f,.93f,.89f);
                    Text(marker.transform,p == purchase ? "선택됨" : "+ 부지",0,0,96,17);
                    Click(marker, () =>
                    {
                        purchase = p;
                        DrawOverhead(false);
                    });
                }
            }
            Text(page,move ? source.Name+" 이동" : $"공장 확장   {Plan.Purchased} / {FactoryExpansion.Capacity}",-353,17,237,21,true);
            Action(page,"닫기 · ESC",402,0,142,Beige,Close);
            if (move)
            {
                Text(page,"파랑  기존 위치     연두  설치 가능     빨강  설치 불가",37,17,545);
                notice = Text(page,"", -75,-19,790,16);
            }
            else
            {
                var bag = player.Inventory;
                bool done = Plan.Purchased == FactoryExpansion.Capacity;
                string price = done ? "모든 부지를 구매했습니다." :
                    $"코인 {GameManager.Instance.Money:N0}/{Plan.Price}   구리 주괴 {bag.CountOf(ItemId.CopperIngot)}/{Plan.Copper}" +
                    (Plan.Iron == 0 ? "" : $"   철 주괴 {bag.CountOf(ItemId.IronIngot)}/{Plan.Iron}");
                Text(page,price,-35,17,408,16);
                notice = Text(page,done ? "" : purchase == null ? "안쪽 부지를 구매하면 바깥쪽 부지가 열립니다." : "선택한 부지 한 칸을 구매합니다.",-158,-19,620,16,true,Soft);
                if (!done) Action(page,"구매",243,0,141,purchase == null ? BeigeDeep : Yellow,() =>
                {
                    if (purchase == null) return;
                    if (!Plan.Buy(purchase,bag)) { notice.text = "코인과 주괴 보유량을 확인하세요."; return; }
                    purchase = null;
                    DrawOverhead(false);
                });
            }
            LayoutTop();
        }

        void LayoutTop()
        {
            var camera = Camera;
            var center = Plan.Yard.center;
            // Keep the yard within the player camera’s 50 m shadow range.
            const float altitude = 36f;
            float halfHeight = Mathf.Max(31f, (Plan.OuterEdge + 7.5f) / camera.aspect);
            camera.fieldOfView = 2f * Mathf.Atan(halfHeight / altitude) * Mathf.Rad2Deg;
            center.y = Plan.Yard.min.y + .068f;
            camera.transform.SetPositionAndRotation(center + Vector3.up*altitude - Vector3.forward*3.5f, Quaternion.Euler(90,0,0));
            Plot aimed = null;
            foreach (var (plot,tile) in markers)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(page,camera.WorldToScreenPoint(plot.center + (mode == ScreenMode.Buy ? Vector3.right * plot.side * 1.25f : Vector3.zero)),null,out var pos);
                tile.rectTransform.anchoredPosition = pos;
                float units = camera.pixelHeight / (2f * halfHeight * page.lossyScale.y);
                tile.rectTransform.sizeDelta = (mode == ScreenMode.Buy ? new Vector2(10.6f,9.4f) : new Vector2(12.5f,10.35f))*units;
                if (RectTransformUtility.RectangleContainsScreenPoint(tile.rectTransform,Input.mousePosition,null)) aimed = plot;
            }
            if (mode != ScreenMode.Move) return;
            Preview(aimed);
        }

        void Preview(Plot aimed)
        {
            if (previewPlot == aimed && previewMaterial != null) return;
            previewPlot = aimed;
            bool canPlace = Plan.CanMove(source,aimed);
            targetGhost.gameObject.SetActive(aimed != null && aimed != source);
            if (aimed != null) targetGhost.position = aimed.center;
            var tint = canPlace ? green : red;
            if (previewMaterial != tint)
            {
                foreach (var r in targetGhost.GetComponentsInChildren<MeshRenderer>(true)) Tint(r,tint);
                previewMaterial = tint;
            }
            notice.text = aimed == null || aimed == source ? "빈 부지를 조준하고 클릭하세요." :
                canPlace ? "클릭하여 이동" : !aimed.owned ? "구매하지 않은 부지입니다." :
                aimed.Empty == null ? "이미 건물이 있습니다." : "부지 안에 사람이나 물체가 있습니다.";
        }

        static void CopyMesh(MeshFilter original, Transform root, Material material)
        {
            var copy = new GameObject("Preview mesh",typeof(MeshFilter),typeof(MeshRenderer));
            copy.transform.SetPositionAndRotation(original.transform.position, original.transform.rotation);
            copy.transform.localScale = original.transform.lossyScale;
            copy.transform.SetParent(root,true);
            copy.GetComponent<MeshFilter>().sharedMesh = original.sharedMesh;
            var r = copy.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Tint(r,material);
        }

        static void Tint(MeshRenderer r,Material material)
        {
            var materials = new Material[r.GetComponent<MeshFilter>().sharedMesh.subMeshCount];
            System.Array.Fill(materials,material);
            r.sharedMaterials = materials;
        }

        internal void Tick(bool escape)
        {
            if (!IsOpen) return;
            if (escape || (Overhead && (player.Bindings.Pressed(PlayerCommand.Expand) || Input.GetMouseButtonDown(1))))
            {
                if (mode == ScreenMode.Confirm) Actions();
                else if (mode == ScreenMode.Desk && routing) CancelRoute();
                else if (mode == ScreenMode.Desk && (foodOpen || inspected != null)) BackToTasks();
                else Close();
                return;
            }
            Fit();
            if (Overhead) LayoutTop();
        }

        internal void Close()
        {
            if (!IsOpen) return;
            if (Overhead && Camera != null)
            {
                Camera.transform.SetLocalPositionAndRotation(cameraPosition,cameraRotation);
                Camera.orthographic = oldOrtho;
                Camera.fieldOfView = oldFov;
                Camera.nearClipPlane = oldNear;
                Camera.farClipPlane = oldFar;
            }
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = false;
            hidden.Clear();
            if (originGhost != null) Object.Destroy(originGhost.gameObject);
            if (targetGhost != null) Object.Destroy(targetGhost.gameObject);
            previewPlot = null;
            previewMaterial = null;
            ReleaseMap();
            EndDrag();
            markers.Clear();
            if (blue != null) { Object.Destroy(blue); Object.Destroy(green); Object.Destroy(red); }
            ClearPage();
            overlay.gameObject.SetActive(false);
            source = null;
            mode = ScreenMode.Closed;
            status.SetActive(true);
            Time.timeScale = oldScale;
            player.ResumeWorldInput();
        }
    }
}
