using System;

namespace SlimeRancher
{
    internal sealed class CraftingRecipe
    {
        static readonly CraftingRecipe[] recipes =
        {
            new(ItemId.CopperIronAlloy, 2, 55f, new(ItemId.CopperIngot, 3), new(ItemId.IronIngot, 1)),
            new(ItemId.CopperWire, 3, 26f, new ItemStack(ItemId.CopperIngot, 1)),
            new(ItemId.IronFastener, 2, 32f, new ItemStack(ItemId.IronIngot, 1)),
            new(ItemId.WovenWire, 2, 44f, new(ItemId.CopperWire, 2), new(ItemId.CleanLaundry, 1)),
            new(ItemId.ReinforcedPart, 1, 66f, new(ItemId.CopperIronAlloy, 1), new(ItemId.IronFastener, 2), new(ItemId.FiredClay, 1)),
            new(ItemId.AssemblyKit, 1, 82f, new(ItemId.ReinforcedPart, 1), new(ItemId.WovenWire, 1), new(ItemId.IronIngot, 1)),
            new(ItemId.IronPlate, 3, 40f, new ItemStack(ItemId.IronIngot, 2)),
            new(ItemId.AlloyTerminal, 3, 57f, new(ItemId.CopperIronAlloy, 1), new(ItemId.CopperWire, 1), new(ItemId.Glass, 1)),
            new(ItemId.DriveModule, 1, 85f, new(ItemId.IronPlate, 1), new(ItemId.AlloyTerminal, 2), new(ItemId.WovenWire, 1), new(ItemId.Glass, 1)),
            new(ItemId.PrecisionToolSet, 1, 108f, new(ItemId.AssemblyKit, 1), new(ItemId.DriveModule, 1), new(ItemId.CleanLaundry, 1)),
            new(ItemId.GlassBottle, 2, 36f, new ItemStack(ItemId.Glass, 2)),
            new(ItemId.FruitJam, 1, 48f, new(ItemId.WindPear, 3), new(ItemId.GlassBottle, 1)),
            new(ItemId.FruitJam, 1, 48f, new(ItemId.EchoBerry, 3), new(ItemId.GlassBottle, 1)),
            new(ItemId.PickledMushrooms, 1, 54f, new(ItemId.ShellcapMushroom, 2), new(ItemId.RockSalt, 1), new(ItemId.GlassBottle, 1)),
            new(ItemId.PickledMushrooms, 1, 54f, new(ItemId.EmbercapMushroom, 2), new(ItemId.RockSalt, 1), new(ItemId.GlassBottle, 1)),
            new(ItemId.PickledMushrooms, 1, 54f, new(ItemId.WhiteVeinMushroom, 2), new(ItemId.RockSalt, 1), new(ItemId.GlassBottle, 1)),
            new(ItemId.DriedMeat, 1, 49f, new(ItemId.FieldRabbitMeat, 2), new(ItemId.RockSalt, 1)),
            new(ItemId.DriedMeat, 1, 49f, new(ItemId.StonebackQuailMeat, 2), new(ItemId.RockSalt, 1)),
            new(ItemId.ExpeditionPack, 1, 72f, new(ItemId.FruitJam, 1), new(ItemId.DriedMeat, 1), new(ItemId.CleanLaundry, 1))
        };

        readonly ItemStack[] ingredients;
        internal readonly ItemStack Output;
        internal readonly float Labor;
        internal ReadOnlySpan<ItemStack> Ingredients => ingredients;
        internal static int Count => recipes.Length;
        internal static CraftingRecipe At(int index) => recipes[index];
        internal string Name => Output.id is ItemId.FruitJam or ItemId.PickledMushrooms or ItemId.DriedMeat
            ? $"{ItemCatalog.DisplayName(Output)} ({ItemCatalog.DisplayName(ingredients[0].id)})"
            : ItemCatalog.DisplayName(Output);

        internal static bool IsProduct(ItemId item)
        {
            foreach (var recipe in recipes)
                if (recipe.Output.id == item) return true;
            return false;
        }

        internal static bool IsIngredient(ItemId item)
        {
            foreach (var recipe in recipes)
                if (recipe.Uses(item)) return true;
            return false;
        }

        CraftingRecipe(ItemId output, int amount, float labor, params ItemStack[] ingredients)
        {
            Output = new ItemStack(output, amount);
            Labor = labor;
            this.ingredients = ingredients;
        }

        internal bool Uses(ItemId item)
        {
            foreach (var ingredient in ingredients)
                if (ingredient.id == item) return true;
            return false;
        }

        internal string Description()
        {
            var required = new string[ingredients.Length];
            for (int i = 0; i < ingredients.Length; i++)
                required[i] = $"{ItemCatalog.DisplayName(ingredients[i])} ×{ingredients[i].count}";
            return $"{string.Join(" + ", required)}\n→ {ItemCatalog.DisplayName(Output)} ×{Output.count}";
        }
    }
}
