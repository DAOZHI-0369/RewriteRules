using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RewriteRules.Prototype
{
    public static class PrototypeMenu
    {
        const string ScenePath = "Assets/RewriteRulesPrototype/Prototype1F.unity";

        [MenuItem("RewriteRules/Open 1F Prototype")]
        static void OpenPrototype()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 0, -10);
            var cam = camera.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(12, 21, 22, 255);
            new GameObject("RewriteRules 1F", typeof(OneFloorBattle));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save prototype scene: " + ScenePath);
        }

        [MenuItem("RewriteRules/Run 1F Logic Checks")]
        public static void Check()
        {
            var battle = new BattleCore();
            battle.Act(Move.Heavy);
            Require(battle.HP == 37 && battle.EnemyHP == 9 && battle.Intent == "3 + 3", "First heavy");
            battle.Act(Move.Combo);
            Require(battle.Result == BattleResult.Won && battle.HP == 37, "Victory and no retaliation");
            battle.Act(Move.Guard);
            Require(battle.Turn == 2 && battle.HP == 37, "Terminal state");
            battle = new BattleCore();
            battle.Act(Move.Guard);
            Require(battle.HP == 42 && battle.EnemyHP == 15, "Guard without rule");
            battle = new BattleCore();
            battle.SetTarget(RuleTarget.Enemy);
            battle.Act(Move.Guard);
            Require(battle.HP == 42 && battle.EnemyHP == 11, "Enemy target");
            battle = new BattleCore();
            battle.SetTarget(RuleTarget.Self);
            battle.Act(Move.Guard);
            Require(battle.HP == 38 && battle.EnemyHP == 15, "Self target");
            for (int n = 0; n < 6; n++) battle.Act(Move.Guard);
            Require(battle.Result == BattleResult.Won, "Guard should be able to win with R03 opening numbers");
            Debug.Log("[RewriteRules] 1F logic checks passed.");
        }

        static void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException("[RewriteRules] Failed: " + description);
        }
    }
}
