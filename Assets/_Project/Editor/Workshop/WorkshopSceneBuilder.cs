using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using RewriteRules.Workshop;
public static class WorkshopSceneBuilder {
[MenuItem("RewriteRules/Build Workshop Scene UI")]public static void Build(){
if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play mode first");
var scene=SceneManager.GetActiveScene();if(scene.name!="CreateRules")scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/CreateRules.unity");
var controller=Object.FindObjectOfType<WorkshopScene>();if(!controller)controller=new GameObject("Workshop").AddComponent<WorkshopScene>();
if(controller.view)Object.DestroyImmediate(controller.view.gameObject);
var go=new GameObject("Workshop Canvas",typeof(RectTransform));go.transform.SetParent(controller.transform,false);var view=go.AddComponent<WorkshopView>();view.Build();controller.view=view;
var assembler=go.GetComponent<FourTypeAssembler>();assembler.ResetRun(new TrialConfig(),null);
Canvas.ForceUpdateCanvases();EditorUtility.SetDirty(controller);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Selection.activeGameObject=go;
}
}
