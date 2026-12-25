# 均衡字体

保存场景和文案后，退出播放模式，手动点击 Unity 菜单 Tools → RewriteRules → 重新生成均衡字体。成功时控制台会输出 kept、bytes、lost。只更新字体，不会自动打包。发布前重新生成并转换微信小游戏，在手机检查文案。

依赖 Python 3 和 fonttools（本机验证 Python 3.13、fonttools 4.65.0）。可用 python -m pip install fonttools==4.65.0 安装。可在启动 Unity 前设置 RR_FONT_PYTHON 指向解释器完整路径。

Original.otf 为 Noto Sans CJK SC Regular 2.004 原版，保留在 Assets 外。请随工具保存，授权及版权见 ../../Assets/_Project/Resources/Fonts/OFL.txt 和 COPYRIGHT.txt。游戏内同名字体为本项目的精简版。不要将原版重复导入 Assets。

扫描 Assets/_Project 内已保存的文本场景、预制件、配置、运行脚本等，含注释和 Unicode 转义。保留 GB 2312 一级汉字、常用符号及扫描字符。动态拼接的码点、外部数据或新语言可写入同目录 UTF-8 extra.txt 后重跑。Unsupported in source 表示原字体本身没有的字符。此时需检查文案或准备补充字体。重新生成会覆盖游戏内目标字体，请勿手工改写原始备份。
