using System;
using UnityEngine;
using UnityEngine.Events;
namespace RewriteRules.Workshop {
[Serializable]public sealed class RecipeAcceptedEvent:UnityEvent<Recipe>{}
public sealed class WorkshopScene:MonoBehaviour {
 public RecipeAcceptedEvent onRecipeAccepted=new RecipeAcceptedEvent();
 public Recipe ConfirmedRecipe {get;private set;}
 public bool HasConfirmedRecipe {get;private set;}
 public WorkshopView view;
 void Start(){ResetAssembly();}
 public void ResetAssembly(){HasConfirmedRecipe=false;view.Open(recipe=>{ConfirmedRecipe=recipe;HasConfirmedRecipe=true;onRecipeAccepted.Invoke(recipe);});}
}
}
