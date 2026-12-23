using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using RewriteRules.Battle;

namespace RewriteRules.BattleUI
{
    // 行动请求事件。字符串参数为当前绑定的稳定技能 ID，供控制器查找并执行技能。
    [Serializable]
    public sealed class SkillRequest : UnityEvent<string>
    {
    }

    // 单个行动键的初始显示配置。skillId 是技能标识，title 是按钮文案，available 是初始可用性。
    [Serializable]
    public sealed class BattleActionBinding
    {
        public string skillId;
        public string title;
        public bool available = true;
    }

    // 单位状态的界面副本。statusId 标识状态，sourceId 记录来源，amount 表示层数或盾量，remainingTurns 表示剩余回合。
    [Serializable]
    public sealed class UnitStatus
    {
        public int instanceId; //状态实例编号
        public string statusId; //状态配置编号
        public string sourceId; //状态来源
        public string displayName;//显示名称
        public string description;//效果描述
        public StatusType statusType; //状态类型
        public bool canDispel; //是否可驱散
        public int amount; //状态数值
        public int remainingTurns; //剩余回合
        public bool isPermanent; //是否永久
    }

    // 管理战斗场景已有的界面组件。接收控制器提供的数值与事件，向外派发玩家操作。
    public sealed class BattleHud : MonoBehaviour
    {
        // actions 按界面顺序保存固定按钮。initialBindings 为各槽提供启动时的同序绑定，开战后由控制器刷新。
        public BattleActionSlot[] actions;
        public BattleActionBinding[] initialBindings;
        // stageLabel 和 roundLabel 显示楼层与回合，playerName 和 enemyName 显示双方名称。
        // playerHP 和 enemyHP 显示当前及最大生命，intent 显示获准查看的敌招名称。
        public Text stageLabel, roundLabel, playerName, playerHP, enemyName, enemyHP, intent;
        // playerFill 和 enemyFill 是双方血条填充图。statusButton 打开独立的状态查看入口。
        public Image playerFill, enemyFill;
        public Button statusButton;
        // playerFloatAnchor 和 enemyFloatAnchor 分别定位双方头顶，floatingTemplate 为每次生命变化提供飘字模板。
        public RectTransform playerFloatAnchor, enemyFloatAnchor;
        public BattleHpFloat floatingTemplate;
        // onSkillRequested 传递技能 ID，onStatusRequested 只通知查看状态，两个入口独立派发。
        public SkillRequest onSkillRequested = new SkillRequest();
        public UnityEvent onStatusRequested = new UnityEvent();
        // playerStatuses 和 enemyStatuses 分别缓存我方与敌方的状态数组，每次开战时重置。
        public UnitStatus[] playerStatuses = new UnitStatus[0], enemyStatuses = new UnitStatus[0];
        // previousPlayer、previousEnemy 保存上次显示的双方生命。hasHP 标记差值基准是否已建立，busy 记录行动键是否锁定。
        int previousPlayer, previousEnemy;
        bool hasHP;
        bool busy;

        // 隐藏飘字模板，按场景配置初始化各键，连接状态按钮并重置界面。技能请求使用点击时的绑定。
        private void Awake()
        {
            floatingTemplate.gameObject.SetActive(false);
            for (int i = 0; i < actions.Length; i++)
            {
                var b = initialBindings[i];
                BindAction(i, b.skillId, b.title, b.available);
            }
            statusButton.onClick.AddListener(() => onStatusRequested.Invoke());
            BeginBattle();
        }

        // 给零基槽 slot 设置 id、title 和 enabled，同时替换派发回调并沿用当前忙碌状态。越界时抛出异常。
        public void BindAction(int slot, string id, string title, bool enabled)
        {
            if (slot < 0 || slot >= actions.Length)
                throw new ArgumentOutOfRangeException("slot");
            actions[slot].Bind(id, title, enabled, skill => onSkillRequested.Invoke(skill));
            actions[slot].SetBusy(busy);
        }

        // 统一锁定或释放行动键。释放后各槽仍受自身可用性限制，状态按钮不参与此锁。
        public void SetBusy(bool value)
        {
            busy = value;
            foreach (var slot in actions)
                slot.SetBusy(value);
        }

        // 清空上一场的生命基准、血条、预告、状态及动态飘字。保留模板，等待控制器提供新场次数据。
        public void BeginBattle()
        {
            hasHP = false;
            intent.text = "";
            playerHP.text = enemyHP.text = "— / —";
            SetBar(playerFill, 0, 1);
            SetBar(enemyFill, 0, 1);
            playerStatuses = new UnitStatus[0];
            enemyStatuses = new UnitStatus[0];
            foreach (var f in GetComponentsInChildren<BattleHpFloat>())
                if (f != floatingTemplate)
                    Destroy(f.gameObject);
            SetBusy(false);
        }

        // 将 stage 写入楼层标签，并把 round 格式化为玩家看到的回合文字。
        public void SetRound(string stage, int round)
        {
            stageLabel.text = stage;
            roundLabel.text = "第 " + round + " 回合";
        }

        // visible 为真时显示 scheduledName，否则立即清空。缺少名称时也显示空字符串。
        public void SetIntent(bool visible, string scheduledName)
        {
            intent.text = visible ? (scheduledName ?? "") : "";
        }

        // 分别接收双方状态数组。缺失的一方用空数组表示，供状态查看逻辑安全遍历。
        public void SetStatuses(UnitStatus[] player, UnitStatus[] enemy)
        {
            playerStatuses = player ?? new UnitStatus[0];
            enemyStatuses = enemy ?? new UnitStatus[0];
        }

        // 按 player 选择我方或敌方头顶，delta 为带符号的真实生命变化，正数回复、负数失血。
        public void ShowLifeChange(bool player, int delta)
        {
            Float(player ? playerFloatAnchor : enemyFloatAnchor, delta);
        }

        // player、enemy 为当前生命，playerMax、enemyMax 为相应上限。先限制显示范围，再更新文本和填充比例。
        // 首次调用只建立基准。后续 showFloat 为真时按差值飘字，为假时仍更新基准，便于控制器按事件单独播放。
        public void SetHP(int player, int playerMax, int enemy, int enemyMax, bool showFloat = true)
        {
            player = Mathf.Clamp(player, 0, Mathf.Max(0, playerMax));
            enemy = Mathf.Clamp(enemy, 0, Mathf.Max(0, enemyMax));
            if (hasHP && showFloat)
            {
                Float(playerFloatAnchor, player - previousPlayer);
                Float(enemyFloatAnchor, enemy - previousEnemy);
            }
            previousPlayer = player;
            previousEnemy = enemy;
            hasHP = true;
            playerHP.text = player + " / " + playerMax;
            enemyHP.text = enemy + " / " + enemyMax;
            SetBar(playerFill, player, playerMax);
            SetBar(enemyFill, enemy, enemyMax);
        }

        // 使用无贴图的矩形，左端固定，右端按生命比例定位。
        static void SetBar(Image bar, int hp, int maximum)
        {
            float fraction = maximum > 0 ? Mathf.Clamp01((float)hp / maximum) : 0f;
            bar.rectTransform.anchorMax = new Vector2(fraction, 1);
            bar.enabled = fraction > 0;
        }

        // 在 anchor 下复制并启用飘字模板，交由副本显示 delta。零变化直接返回，避免创建无意义的对象。
        private void Float(RectTransform anchor, int delta)
        {
            if (delta == 0)
                return;
            var item = Instantiate(floatingTemplate, anchor);
            item.gameObject.SetActive(true);
            item.Show(delta);
        }
    }
}
