# DeskPet · 小云桌宠

Windows 桌面上的小伙伴。拖动它试试四种落地动作，右键喂一条小鱼干，或让它陪你专注 25 分钟。支持导入自己的图片，角色、互动台词和养成进度都保存在本机。

<p align="center">
  <img src="docs/images/poses-preview.png" width="570" alt="宠物小鱼摸头、抱抱、睡觉、吃鱼、读书等姿势">
</p>

**Windows x64** · **C# / WPF** · **v0.5** · [使用手册](docs/guide.md) · [完整构建](#完整构建) · [问题反馈](https://github.com/cucsecmodan/DeskPet/issues)

## 先跑起来

在 64 位 Windows 上安装 Git 和 .NET Framework 4.8 后，打开 PowerShell 执行以下命令。构建脚本使用系统的 C# 编译器，基础版不需要 Python 或 Visual Studio。

```powershell
git clone https://github.com/cucsecmodan/DeskPet.git
Set-Location DeskPet
.\build.ps1 -Test
.\bin\CloudPet.exe
```

初次启动时，小猫出现在主屏右下角。**左键轻点摸头，按住拖动，右键打开互动菜单**。如果宠物被隐藏或开启了鼠标穿透，双击系统托盘中的小云图标即可找回。右键菜单中的「收起」只关闭菜单，「关闭程序」退出桌宠。

<p align="center">
  <img src="docs/images/preview.png" width="210" alt="启动时的内置小云">
  <img src="docs/images/menu.png" width="300" alt="右键互动菜单">
</p>

## 可以做什么

| 想做的事 | 操作与反馈 |
| --- | --- |
| 养一只自己的桌宠 | 个性装扮 → 换宠物 → 导入图片。基础版推荐透明 PNG，完整构建还支持本地抠图。 |
| 给角色设计互动 | 个性装扮 → 编辑动作。填写名称、随机台词和动效，右键动作可固定到快捷栏。 |
| 查看成长 | 查看状态 → 直接喂食、梳毛或抱抱。数值条会更新，同时显示本次实际变化。每 100 点成长升一级，离线不扣数值。 |
| 一起工作 | 陪伴模式 → 专注 25 分钟、休息 5 分钟或设置喝水提醒。退出程序会结束计时。 |
| 安静办公 | 桌面控制 → 暂停走动、调整大小、隐藏或启用鼠标穿透。 |

### 拖动演示

从上到下依次是惊讶蹬腿、张手滑翔、捂脸偷看和抱枕犯困。每行前两张是拖动时的交替姿势，后两张是松手后的落地与收尾。每只宠物分别记住下一组动作。

<p align="center"><img src="docs/images/drag-preview.png" width="480" alt="四组拖动与落地动作分镜"></p>

**关于演示角色**　上面的紫发角色「宠物小鱼」使用 64 张预绘关键帧。当前版本按原图 SHA-256 匹配这套素材，仓库不附带用户原图，因此全新安装默认使用矢量小猫。其他导入图片使用单图动效，可校准眨眼，没有自动生成整套姿势的功能。

## 完整构建

想让普通照片自动去背景，可在基础版步骤之后安装本地抠图组件。以下命令使用 Python 3.10 x64 和独立虚拟环境。重新编译前请先退出运行中的桌宠。

```powershell
py -3.10 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -r tools/cutout/requirements.txt
.\build.ps1 -WithCutout -Test
.\bin\CloudPet.exe
```

首次完整构建需要联网下载依赖和 [U²-Net 轻量模型](https://github.com/danielgatis/rembg/releases/download/v0.0.0/u2netp.onnx)。脚本会校验模型的 SHA-256，也可以预先放到 `bin/u2netp.onnx`。抠图由 ONNX Runtime 在本机 CPU 上执行，图片不会上传。复杂背景或多个主体可能影响结果，可以在「个性装扮」中恢复原图。

制作便携包时，请将下列三项放在同一目录，再压缩整个目录。不要只复制主程序。

```text
CloudPet.exe
cutout/          # 含 cutout.exe 及其运行库
u2netp.onnx
```

## 开发与验证

| 路径 | 用途 |
| --- | --- |
| [src/](src/) | 窗口与托盘、菜单、动画、养成和状态面板 |
| [assets/](assets/) | 内置矢量小猫与四张透明姿势图集 |
| [tools/cutout/](tools/cutout/) | 抠图算法、Python 依赖和 PyInstaller 配置 |
| [build.ps1](build.ps1) | 编译、打包抠图组件、运行离屏检查 |
| [docs/design/](docs/design/) | 早期设计稿和 HTML 原型，部分设想尚未实现 |

- `.\build.ps1 -Test` 会校验图集、菜单和互动逻辑，在 `bin/` 输出预览图。GitHub Actions 在 Windows 上运行同一命令。
- 开发时可用 `.\build.ps1 -Output bin\CloudPet-next.exe -Test` 避开正在运行的主程序。
- 在有交互式桌面的 Windows 环境运行 `Start-Process .\bin\CloudPet.exe -ArgumentList '--smoke' -Wait -PassThru`，检查托盘、穿透恢复、菜单和退出。成功退出码为 0，异常信息写入 `test-error.txt`。

## 数据与反馈

角色图片副本、抠图缓存和配置保存在 `%LOCALAPPDATA%\CloudPet`。备份前请退出程序。配置中含有本机文件路径，反馈问题时请勿直接附上完整存档。建议提供 Windows 版本、屏幕缩放、复现步骤和预期结果。

本仓库没有指定开源许可证。发布衍生版本前请核对代码、插画、模型及各依赖的授权范围。
