using UnityEngine;

namespace RewriteRules.Prototype
{
    // Disposable editor playtest view. No package or camera-dependent artwork.
    public sealed class OneFloorBattle : MonoBehaviour
    {
        BattleCore battle = new BattleCore();
        GUIStyle headline, subtitle, stat, button, text, tiny;
        Font gameFont;
        bool started;

        void Setup()
        {
            if (headline != null) return;
            gameFont = Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");
            headline = Style(GUI.skin.label, 39, FontStyle.Bold, TextAnchor.MiddleLeft);
            subtitle = Style(GUI.skin.label, 22, FontStyle.Normal, TextAnchor.MiddleLeft);
            stat = Style(GUI.skin.label, 28, FontStyle.Bold, TextAnchor.MiddleLeft);
            button = Style(GUI.skin.button, 26, FontStyle.Bold, TextAnchor.MiddleCenter);
            text = Style(GUI.skin.label, 23, FontStyle.Normal, TextAnchor.UpperLeft);
            tiny = Style(GUI.skin.button, 18, FontStyle.Normal, TextAnchor.MiddleCenter);
            text.wordWrap = true;
        }

        GUIStyle Style(GUIStyle basis, int size, FontStyle weight, TextAnchor anchor)
        {
            var style = new GUIStyle(basis) { fontSize = size, fontStyle = weight, alignment = anchor };
            if (gameFont != null) style.font = gameFont;
            return style;
        }

        static void Fill(float x, float y, float w, float h, Color tint)
        {
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            Setup();
            float scale = Mathf.Min(Screen.width / 540f, Screen.height / 960f);
            if (scale <= 0) return;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 540f * scale) / 2,
                (Screen.height - 960f * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            try
            {
                Fill(0, 0, 540, 960, new Color32(22, 39, 40, 255));
                Fill(24, 27, 492, 95, new Color32(45, 77, 73, 255));
                GUI.Label(new Rect(39, 34, 460, 50), "打不过就改规则", headline);
                GUI.Label(new Rect(40, 84, 470, 31), "REWRITERULES   /   1F 铸字间", subtitle);
                Meter(150, "校字工", battle.HP, BattleCore.PlayerMax, new Color32(78, 173, 152, 255));
                Meter(223, "运字工", battle.EnemyHP, BattleCore.EnemyMax, new Color32(207, 103, 76, 255));
                GUI.Label(new Rect(35, 298, 475, 37), battle.Result == BattleResult.Playing
                    ? "第 " + battle.Turn + " 回合     敌方预告  " + battle.Intent : "战斗已结束", stat);
                Fill(28, 366, 484, 145, new Color32(32, 57, 55, 255));
                var target = battle.Target == RuleTarget.Enemy ? "敌人" : "自己";
                GUI.Label(new Rect(42, 378, 450, 37), battle.Target == RuleTarget.None
                    ? "试排测试：未启用规则" : "使用架势 → " + target + "失去 4 生命", subtitle);
                GUI.Label(new Rect(42, 415, 450, 28), started ? "规则已锁定，重开后可以换对象。" : "仅开战前可换目标。可保持关闭。", subtitle);
                GUI.enabled = !started;
                if (GUI.Button(new Rect(44, 453, 138, 43), "关闭规则", tiny)) battle.SetTarget(RuleTarget.None);
                if (GUI.Button(new Rect(201, 453, 138, 43), "目标：敌人", tiny)) battle.SetTarget(RuleTarget.Enemy);
                if (GUI.Button(new Rect(358, 453, 138, 43), "目标：自己", tiny)) battle.SetTarget(RuleTarget.Self);
                GUI.enabled = true;
                Fill(28, 533, 484, 146, new Color32(32, 57, 55, 255));
                GUI.Label(new Rect(42, 547, 459, 123), battle.Log, text);
                GUI.enabled = battle.Result == BattleResult.Playing;
                if (GUI.Button(new Rect(28, 706, 484, 54), "重斩   9", button)) Act(Move.Heavy);
                if (GUI.Button(new Rect(28, 766, 484, 54), "三连   3 × 3", button)) Act(Move.Combo);
                if (GUI.Button(new Rect(28, 826, 484, 54), "架势   格挡 9 / 攻击 3", button)) Act(Move.Guard);
                GUI.enabled = true;
                if (GUI.Button(new Rect(321, 900, 191, 40), "重开这一层", tiny))
                { battle = new BattleCore(); started = false; }
            }
            finally { GUI.enabled = true; GUI.matrix = matrix; }
        }

        void Act(Move move) { started = true; battle.Act(move); }
        void Meter(int y, string label, int hp, int max, Color tint)
        {
            GUI.Label(new Rect(36, y, 470, 38), label + "   " + hp + " / " + max, stat);
            Fill(36, y + 43, 468, 15, new Color32(51, 73, 71, 255));
            if (hp > 0) Fill(36, y + 43, 468f * hp / max, 15, tint);
        }
    }
}
