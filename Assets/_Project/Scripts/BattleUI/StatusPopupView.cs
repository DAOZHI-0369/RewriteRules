using System.Collections;
using System.Collections.Generic;
using RewriteRules.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace RewriteRules.BattleUI
{
    public sealed class StatusPopupView : MonoBehaviour
    {
        [SerializeField] private BattleHud hud; //战斗界面数据来源
        [SerializeField] private ScrollRect scrollView;//滚动列表
        [SerializeField] private StatusRowView rowPrefab; //状态条目预制体
        [SerializeField] private Text playerLabel; //玩家页签名称
        [SerializeField] private Text enemyLabel; //敌人页签名称

        [Header("页签背景")]
        [SerializeField] private Image playerTab; //玩家页签背景
        [SerializeField] private Image enemyTab; //敌人页签背景
        [Header("页签边框")]
        [SerializeField] private Image playerBorder; //玩家页签边框
        [SerializeField] private Image enemyBorder; //敌人页签边框
        [Header("页签颜色")]
        [SerializeField] private Color selectedColor; //选中背景颜色
        [SerializeField] private Color unselectedColor; //未选中背景颜色
        [SerializeField] private Color selectedBorderColor; //选中边框颜色
        [SerializeField] private Color unselectedBorderColor; //未选中边框颜色

        private readonly List<StatusRowView> rows = new List<StatusRowView>();

        public void ShowPlayer()
        {
            UpdateTabVisuals(true); //高亮玩家页签
            RefreshRows(hud.playerStatuses); //刷新玩家状态条目
        }
        public void ShowEnemy()
        {
            UpdateTabVisuals(false); //高亮敌人页签
            RefreshRows(hud.enemyStatuses); //刷新敌人状态条目
        }
        private void RefreshRows(UnitStatus[] statuses)
        {
            while(rows.Count < statuses.Length)
            {
                StatusRowView row = Instantiate(rowPrefab, scrollView.content);
                rows.Add(row);
            }

            for(int i = 0; i < rows.Count; i++)
            {
                bool visible = i < statuses.Length; //当前条目是否有数据

                rows[i].gameObject.SetActive(visible); //显示或隐藏条目

                if (visible)
                {
                    rows[i].Bind(statuses[i]); //更新条目数据
                }
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollView.content);

            scrollView.StopMovement();  //停止上一次滑动的惯性
            scrollView.verticalNormalizedPosition = 1f; //返回列表顶部
        }

        private void OnEnable()
        {
            playerLabel.text = "校字工";
            enemyLabel.text = RewriteRules.Battle.TowerFloors.NameAt(RunFlow.Run.Floor);
            ShowPlayer();
        }

        private void UpdateTabVisuals(bool isPlayer)
        {
            playerTab.color = isPlayer ? selectedColor : unselectedColor;
            enemyTab.color = isPlayer ? unselectedColor : selectedColor;
            playerBorder.color = isPlayer ? selectedBorderColor : unselectedBorderColor;
            enemyBorder.color = isPlayer ? unselectedBorderColor : selectedBorderColor;
        }
        
    }
}
