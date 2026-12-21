using System;
using UnityEngine;
using UnityEngine.Events;

namespace RewriteRules.Workshop
{
    [Serializable]
    public sealed class RecipeAcceptedEvent : UnityEvent<Recipe>
    {
    }

    // 打开时重置拼装状态，盖章完成后通知战斗入口。
    public sealed class WorkshopScene : MonoBehaviour
    {
        public RecipeAcceptedEvent onRecipeAccepted = new RecipeAcceptedEvent();
        public Recipe ConfirmedRecipe { get; private set; }
        public bool HasConfirmedRecipe { get; private set; }
        public WorkshopView view;

        private void Start()
        {
            ResetAssembly();
        }

        public void ResetAssembly()
        {
            HasConfirmedRecipe = false;
            view.Open(AcceptRecipe);
        }

        private void AcceptRecipe(Recipe recipe)
        {
            ConfirmedRecipe = recipe;
            HasConfirmedRecipe = true;
            onRecipeAccepted.Invoke(recipe);
        }
    }
}
