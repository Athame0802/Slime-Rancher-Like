using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    internal sealed class FactoryExpansion : MonoBehaviour
    {
        const int Price = 250;
        const float ExtraWidth = 14.5f;
        readonly List<Transform> formerWall = new();
        Zone zone;
        Transform extension;
        bool expanded;

        internal static void Install(Zone owner)
        {
            var yard = owner.transform.parent;
            if (yard == null || yard.Find("Factory expansion control") != null) return;
            var bounds = owner.GetComponent<BoxCollider>();
            Vector3 center = yard.InverseTransformPoint(owner.transform.TransformPoint(bounds.center));
            float east = center.x + bounds.size.x * .5f;
            float depth = bounds.size.z;
            float back = center.z - depth * .5f;
            float front = center.z + depth * .5f;

            var control = new GameObject("Factory expansion control").AddComponent<FactoryExpansion>();
            control.transform.SetParent(yard, false);
            control.transform.localPosition = new Vector3(east - 1.15f, 0f, center.z);
            control.zone = owner;
            foreach (Transform child in yard)
            {
                if (child.localPosition.x < east - .7f) continue;
                if (child.name is "Side wall" or "Side coping" or "Wall pilaster" or "Wall lamp")
                    control.formerWall.Add(child);
            }

            WorkshopVisuals.Box(control.transform, "Expansion lever base", new Vector3(0f, .57f, 0f),
                new Vector3(.65f, 1.14f, .66f), 0x47837E, solid: true);
            WorkshopVisuals.Box(control.transform, "Expansion lever", new Vector3(0f, 1.23f, 0f),
                new Vector3(.16f, .54f, .17f), 0xC18758, solid: true, rotation: new Vector3(0f, 0f, 28f));
            var icon = new GameObject("Expansion icon").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(control.transform, false);
            icon.transform.localPosition = new Vector3(-.14f, 1.69f, 0f);
            icon.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            icon.transform.localScale = Vector3.one * .26f;
            icon.sprite = HudController.SpriteFor("FactoryExpansion");

            var extension = new GameObject("Factory east extension").transform;
            extension.SetParent(yard, false);
            extension.gameObject.SetActive(false);
            control.extension = extension;
            float middle = east + ExtraWidth * .5f;
            FieldVisuals.Ground(extension, "Expansion paving", new Vector3(middle, .018f, center.z),
                new Vector3(ExtraWidth, .1f, depth), "Paving");
            AddWall(extension, new Vector3(east + ExtraWidth, 0f, center.z), .54f, depth);
            AddWall(extension, new Vector3(middle, 0f, back), ExtraWidth, .54f);
            AddWall(extension, new Vector3(middle, 0f, front), ExtraWidth, .54f);
            for (int row = -1; row <= 1; row++)
            {
                var plot = new GameObject("Expansion build plot " + (row + 2)).transform;
                plot.SetParent(extension, false);
                plot.localPosition = new Vector3(middle, .068f, center.z + row * 10.8f);
                plot.gameObject.AddComponent<BuildSite>();
            }
        }

        static void AddWall(Transform parent, Vector3 center, float width, float depth)
        {
            WorkshopVisuals.Box(parent, "Expansion wall", center + Vector3.up * 1.24f,
                new Vector3(width, 2.45f, depth), 0xE2BA8C, solid: true);
            WorkshopVisuals.Box(parent, "Expansion coping", center + Vector3.up * 2.46f,
                new Vector3(width + .12f, .28f, depth + .12f), 0x47837E);
        }

        internal string Hint(bool near) => near ? "E 공장 확장 · 250코인 + 조립 키트 1개" : "공장 확장 레버";

        internal bool TryExpand(PlayerController player)
        {
            if (expanded) return true;
            if (!player.Inventory.Has(ItemId.AssemblyKit) || GameManager.Instance == null ||
                GameManager.Instance.Money < Price)
            {
                GameManager.ShowMessage("250코인과 조립 키트 1개가 필요합니다.");
                return true;
            }
            expanded = true;
            GameManager.TrySpend(Price);
            player.Inventory.TryTake(ItemId.AssemblyKit);
            zone.ExtendFactoryEast(ExtraWidth);
            extension.gameObject.SetActive(true);
            foreach (var wall in formerWall) wall.gameObject.SetActive(false);
            gameObject.SetActive(false);
            return true;
        }
    }
}
