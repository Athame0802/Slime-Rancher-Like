using UnityEngine;

namespace SlimeRancher
{
    public sealed class StorageChest : StockPoint
    {
        public override string StockName => "보관 상자";
        protected override float GatheringRadius => 2.56f;

        void Start()
        {
            MakeCollider(new(3.64f, 0.99f, 2.18f), new(0f, 0.50f, 0f));
            WorkshopAssets.Place("StorageChest", transform);
            DisplayStockAt(new(0f, 0.60f, 0.10f));
            BuildingAssembly.ApplyIfRequested(this);
        }
    }
}
