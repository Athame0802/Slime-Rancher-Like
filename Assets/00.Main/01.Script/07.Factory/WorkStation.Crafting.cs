using UnityEngine;

namespace SlimeRancher
{
    public sealed partial class WorkStation
    {
        CraftingWorkshopVisuals crafting;
        int recipeIndex;
        float retrySetAsideAt = float.PositiveInfinity;

        internal int RecipeIndex => recipeIndex;
        CraftingRecipe SelectedRecipe => CraftingRecipe.At(recipeIndex);
        bool CanFitProduction => OutputSpace >= BatchOutputCount;

        bool CraftMaterialsReady()
        {
            foreach (var ingredient in SelectedRecipe.Ingredients)
                if (AvailableMaterial(ingredient.id) < ingredient.count) return false;
            return true;
        }

        internal void SetCraftRecipe(int index)
        {
            if (kind != StationKind.Crafting || !IsReady || index == recipeIndex ||
                index < 0 || index >= CraftingRecipe.Count) return;
            recipeIndex = index;
            ReleaseIncompatibleIncoming();
            SetAsideUnusedMaterials();
            SyncProductionMode();
        }

        void SetAsideUnusedMaterials()
        {
            retrySetAsideAt = SetAsideMaterials(item => !Accepts(item.id),
                (item, index) => (kind == StationKind.Farm && TryReturn(item)) || TrySetAside(item, index))
                ? float.PositiveInfinity : Time.time + .7f;
        }

        void RetrySetAsideMaterials()
        {
            if (Time.time >= retrySetAsideAt) SetAsideUnusedMaterials();
        }

        internal bool RefusesCraftMaterial(ItemStack item) => item.id != ItemId.Slime &&
            kind == StationKind.Crafting && IsReady && !CanStore(item);
        internal bool UsesCraftMaterial(ItemId item) => SelectedRecipe.Uses(item);

        internal bool TryFindSetAsidePosition(int index, float radius, out Vector3 position)
        {
            for (int attempt = 0; attempt < 18; attempt++)
            {
                int slot = (index + attempt) % 18;
                float side = slot % 2 == 0 ? 1f : -1f;
                float along = (slot / 2 % 3 - 1) * .72f;
                float outward = 4.3f + slot / 6 * .75f;
                Vector3 sample = transform.TransformPoint(new Vector3(outward * side, 1.8f, 2.3f + along));
                if (!Physics.Raycast(sample, Vector3.down, out var floor, 3.8f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < .65f ||
                    floor.collider.GetComponentInParent<StockPoint>() != null) continue;

                position = floor.point + Vector3.up * (radius + .05f);
                if (!Physics.CheckSphere(position, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    return true;
            }
            position = default;
            return false;
        }

        internal bool TrySetAside(ItemStack item, int index)
        {
            if (!TryFindSetAsidePosition(index, .28f, out var position)) return false;
            FieldPickup.DropLoose(item, position, Vector3.down * .35f);
            Physics.SyncTransforms();
            return true;
        }

        internal override bool TryReceive(IFieldItem item)
        {
            if (base.TryReceive(item)) return true;
            if (!item.CanCollect || !item.IsLaunched || !RefusesCraftMaterial(item.GetItem()) ||
                item is not Component actor || !actor.TryGetComponent<Rigidbody>(out var rigidbody) ||
                !TryFindSetAsidePosition(0, .28f, out var position)) return false;
            rigidbody.position = position;
            rigidbody.angularVelocity = Vector3.zero;
            item.Reject(Vector3.down * .35f);
            return true;
        }

        internal bool TryGetIntakeTarget(ItemStack item, out Vector3 target)
        {
            target = default;
            if (kind is not (StationKind.Crafting or StationKind.Ranch or StationKind.FishTank) || !CanStore(item)) return false;
            target = kind switch
            {
                StationKind.Crafting => crafting.Intake.position,
                StationKind.FishTank => transform.TransformPoint(new Vector3(0f, 1.5f, 0f)),
                _ => RanchThrowTarget
            };
            return true;
        }

        void StartCrafting()
        {
            var prefab = CraftingWorkshopVisuals.Prefab;
            if (prefab == null)
            {
                Debug.LogError("Crafting workshop prefab is missing.", this);
                return;
            }

            crafting = Instantiate(prefab, transform, false);
            DisplayStockAt(transform.InverseTransformPoint(crafting.Harvest.position));
            DisplayMaterialsAt(transform.InverseTransformPoint(crafting.Intake.position), tray: false);
            BuildingAssembly.ApplyIfRequested(this, crafting.AssemblyOrder);
            var indicator = new GameObject("Crafting status").AddComponent<CraftingStatusIndicator>();
            indicator.transform.SetParent(transform, false);
            indicator.transform.localPosition = new Vector3(0f, 5.2f, 0f);
            indicator.Initialize(this);
        }

        internal bool CraftingInProgress => (producingWorkers.Count > 0 || HasWindEcho) && HasRecipe;

        internal string CraftingStateIcon => CraftingInProgress ? null :
            !CraftMaterialsReady() ? "MaterialsNeeded" : !CanFitProduction && !HasRecipe ? "OutputFull" : "WorkerNeeded";
    }
}
