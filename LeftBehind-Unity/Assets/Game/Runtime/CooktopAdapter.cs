namespace LeftBehind.Runtime
{
    public sealed class CooktopAdapter : InteractableAdapterBase
    {
        // The first meal is shared immediately. Only debit the recipe, with no skill roll or bag output.
        public static bool PrepareFirstMeal(GameSession game)
        {
            if (!LeftBehind.Crafting.RecipeCatalog.TryGet("CookedRice", out var recipe) ||
                !game.Crafting.TryBuildCosts(recipe, out var costs) || costs.Count != 1 ||
                !costs.TryGetValue("Rice", out int count) || count != 1) return false;
            game.Inventory.ReserveRice = false;
            bool ok = game.Inventory.TryRemove(LeftBehind.Core.Container.Bag, "Rice", count);
            game.Inventory.ReserveRice = !ok;
            return ok;
        }

        public override string InteractionPrompt => "E 조리대 요리";

        public override bool TryInteract(string actorId)
        {
            session.ShowCraftPanel = false;
            session.ShowCookPanel = !session.ShowCookPanel;
            session.LastMessage = session.ShowCookPanel ? "조리대 요리 메뉴 열림" : "조리대 요리 메뉴 닫힘";
            return true;
        }
    }
}
