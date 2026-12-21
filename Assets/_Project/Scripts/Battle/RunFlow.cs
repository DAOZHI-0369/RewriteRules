using RewriteRules.Workshop;
using UnityEngine.SceneManagement;

namespace RewriteRules.Battle
{
    // 唯一的场景跳转入口。配方和剩余库存一起交接，避免跨场景只取走一半。
    public static class RunFlow
    {
        static TowerRun run;
        static (Recipe? recipe, FourTypeInventory stock) pending;
        public static TowerRun Run => run ?? (run = new TowerRun(TowerFloors.Count));

        public static void StartGame(int? seed = null)
        {
            run = new TowerRun(TowerFloors.Count, seed);
            pending = default;
            Load(RunDestination.Workshop);
        }

        public static void EnterBattle(Recipe? recipe, FourTypeInventory inventory)
        {
            pending = (recipe, inventory.Carry(recipe.HasValue));
            SceneManager.LoadScene("BattleA");
        }

        public static (Recipe? recipe, FourTypeInventory stock) TakeBattle()
        {
            var battle = pending;
            pending = default;
            return battle;
        }

        public static void ExitFloor(FloorAction action) => Load(Run.Exit(action));

        static void Load(RunDestination destination)
        {
            switch (destination)
            {
                case RunDestination.Workshop:
#if UNITY_EDITOR
                    if (Run.Floor == 1) UnityEngine.Debug.Log($"[RewriteRules] 本局种子 {Run.Seed}");
#endif
                    SceneManager.LoadScene("CreateRules");
                    break;
                case RunDestination.Menu: SceneManager.LoadScene("StartMenu"); break;
            }
        }
    }
}
