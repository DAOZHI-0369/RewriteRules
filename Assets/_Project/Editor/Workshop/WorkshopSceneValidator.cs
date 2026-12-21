using System;
using RewriteRules.Workshop;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 只检查当前打开的场景，不切换场景、重建 Canvas 或写入资源。
public static class WorkshopSceneValidator
{
    [MenuItem("RewriteRules/Tests/Check Workshop Scene")]
    public static void Check()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/_Project/Scenes/CreateRules.unity")
        {
            Debug.LogWarning("请先打开 CreateRules 场景。");
            return;
        }

        var controllers = new System.Collections.Generic.List<WorkshopScene>();
        foreach (var root in scene.GetRootGameObjects())
            controllers.AddRange(root.GetComponentsInChildren<WorkshopScene>(true));
        if (controllers.Count != 1)
            throw new InvalidOperationException("请检查 WorkshopScene 的数量。");

        var controller = controllers[0];
        var entry = controller.GetComponent<WorkshopBattleEntry>();
        if (!controller.view || !entry || entry.workshop != controller)
            throw new InvalidOperationException("缺少铸字间界面或战斗入口。");

        var view = new SerializedObject(controller.view);
        foreach (var field in new[] { "stage", "world", "safe", "assembler" })
            if (!view.FindProperty(field).objectReferenceValue)
                throw new InvalidOperationException("WorkshopView 缺少引用 " + field);

        var assembler = controller.view.GetComponent<FourTypeAssembler>();
        if (!assembler || view.FindProperty("assembler").objectReferenceValue != assembler ||
             !assembler.confirm || !assembler.skip || !assembler.tray || !assembler.sentence)
            throw new InvalidOperationException("请检查试印、跳过、托盘和规则文本引用。");

        if (assembler.slots.Length != 4 || assembler.selection.Length != 4)
            throw new InvalidOperationException("铸字间需要四个槽位和四个选中框。");

        for (int i = 0; i < 4; i++)
            if (!assembler.slots[i] || !assembler.selection[i] ||
                !assembler.slots[i].GetComponent<UnityEngine.UI.Button>())
                throw new InvalidOperationException("槽位引用不完整 " + (i + 1));

        Debug.Log("CreateRules 场景引用检查通过。");
    }
}
