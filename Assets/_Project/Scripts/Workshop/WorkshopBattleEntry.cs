using UnityEngine;
using UnityEngine.SceneManagement;
using RewriteRules.Battle;

namespace RewriteRules.Workshop
{
    // Existing stamp completion emits the recipe; no change to assembly or stamp timing.
    public sealed class WorkshopBattleEntry:MonoBehaviour
    {
        public WorkshopScene workshop;
        bool entering;
        void Awake() { workshop.onRecipeAccepted.AddListener(EnterBattle); }
        void OnDestroy() { if(workshop) workshop.onRecipeAccepted.RemoveListener(EnterBattle); }
        public void EnterBattle(Recipe recipe)
        {
            if(entering) return;
            entering=true;
            BattleHandoff.Set(recipe);
            // TODO: transition presentation. Direct entry keeps the authored scenes intact.
            SceneManager.LoadScene("BattleA");
        }
    }
}
