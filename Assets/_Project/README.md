# 项目目录

- Art/Backgrounds：战斗、工坊、商店背景。
- Art/Characters：战斗角色与商人。
- Art/Props：场景及道具图片。
- Art/UI：Buttons、Panels、RuleIcons、RuleSlots、Titles，通用界面图片仅在此保留一份。
- Art/StartMenu/Textures：开始菜单的建筑、人物、纸带和装饰原图。
- Art/StartMenu/Sprites：从原图有效矩形生成的 Sprite 资源，不是重复贴图；场景引用它们。
- Data/StartMenu：封面位置、层级和动画时序说明；总层级表含明确 assetPath 与 spriteAssetPath。
- Data/UI：UI 九切边距清单，含明确 assetPath。
- Resources/Fonts：运行时按路径加载的唯一 Noto 字体及许可证。
- Scenes：StartMenu 开始菜单、CreateRules 铸字间；战斗使用后续独立场景。
- Scripts/StartMenu、Scripts/Workshop：开始菜单和铸字间运行脚本。
- Editor/StartMenu：手动重建菜单工具，不会启动时自动重建。
- RewriteRulesPrototype：早期原型及其独立测试场景。

素材按用途归类，不按交付包版本重复堆放。移动资源时同时移动 .meta 保持 GUID；删除旧资源前检查引用。运行时 Resources 路径、编辑器构建路径及清单中的 assetPath 必须一起更新。
