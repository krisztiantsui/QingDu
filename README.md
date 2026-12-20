# 轻读 QingDu

适用于 Windows 11 和 macOS 13+（测试版）的桌面朗读工具。选中文字后按 **Alt + Q**，Mac 使用 **⌥ Q**，也可粘贴文字朗读。

## v1.5.0 下载

请在 [Releases](https://github.com/krisztiantsui/QingDu/releases/latest) 按处理器选择文件。

| 系统 | 下载文件 |
| --- | --- |
| Windows 11 x64 | QingDu-v1.5.0-win-x64.zip |
| macOS 13+，Apple 芯片（M 系列） | QingDu-1.5.0-macOS-Apple-Silicon.zip |
| macOS 13+，Intel | QingDu-1.5.0-macOS-Intel.zip |

**Mac 测试版尚未在 Mac 实机验证，未使用 Apple Developer ID 签名或公证，系统可能阻止打开。** 解压后将轻读.app 移入应用程序文件夹。已包含微软在线语音运行环境。划词需要辅助功能和自动化权限，Apple Vision 框选识别需要屏幕录制权限。可用 ⌥O 代替 F4。在线语音会将文字发送至对应服务，DeepSeek 需自备密钥并计费。翻译时向 MyMemory 发送识别文字，截图仅在本机处理。详见 [Mac 使用说明](mac/使用说明.txt)。

![轻读音色置顶](pinned.png)

## 外观主题

点击右上角齿轮，在「外观主题」中选择跟随系统、浅色或深色。轻读会记住选择。点击键盘图标可查看全部快捷键。

## 常用音色置顶

默认顺序为 **云扬、云希、云夏、云健**，手动置顶的音色优先。

点击右上角齿轮打开设置，可切换音色、试听及管理密钥。选中音色后，点击音色框旁的「☆ 置顶」。可同时置顶多个音色，最近置顶的排在最前。点击「★ 已置顶」即可取消。启动时自动选中置顶列表中的第一个可用音色。标题栏上的置顶按钮只控制窗口位置。

![设置面板](settings.png)

## Windows 下载与使用

下载 QingDu-v1.5.0-win-x64.zip，完整解压后运行轻读.exe。适用于 Windows 11 x64 和 .NET Framework 4.8。程序未做代码签名。

| 快捷键 | 功能 |
| --- | --- |
| Alt + Q | 复制并朗读选区，会覆盖剪贴板 |
| Alt + W | 朗读剪贴板 |
| Alt + J | 停止 |
| Alt + T | 识别并翻译（Mac 使用 ⌥T） |
| F4 或 Alt + O | 框选截图并在本机识别文字 |

选区朗读要求目标程序支持 Ctrl+C。快捷键冲突时请先退出其他版本。横杠最小化到任务栏。关闭窗口默认收至系统托盘，双击托盘图标恢复，右键选择退出。

## Windows 使用说明

- **截图识别**使用 Windows OCR，无需天若。请在系统中安装中文 OCR 语言组件。拖动选择区域，按 Esc 或右键取消。若 F4 被占用，可用 Alt + O。
- **识别并翻译**支持中英文互译。经本次运行授权后，识别出的文字会发送给 MyMemory，截图留在本机。请勿翻译敏感内容。在线服务有额度限制，失败时可保留原文。
- **长文朗读**按段播放，在线合成失败时最多重试两次。中断后可从当前段续读，可能重复该段的部分内容。付费服务重试可能产生费用。
- **开机启动**与关闭到托盘均默认开启，在右上角齿轮设置中可关闭。开启后，当前用户登录 Windows 时轻读将自动启动到托盘。移动程序前请关闭此开关，在新位置重新开启。重复打开会唤回已有窗口。

## 语音与隐私

- 离线模式默认使用 Windows 桌面语音，支持调速。请安装可供 SAPI 使用的中文语音。文本只在本机处理。
- 微软在线模式提供云希、云健、云扬、云夏。它使用第三方 edge-tts 客户端，文本会发送给微软，服务可用性取决于网络和接口。需另装 Python 3 和 FFmpeg 并加入 PATH，然后在解压目录运行下面的命令。使用自定义位置时可设置 QINGDU_PYTHON 和 QINGDU_FFMPEG 为对应可执行文件的完整路径。
- DeepSeek 模式提供海星和暗潮。文本将发送给 DeepSeek，使用自己的 API Key 并按服务商规则付费。点击保存后使用 Windows DPAPI 当前用户加密，存放在 %LOCALAPPDATA%\QingDu\deepseek.bin。点击清除可删除已保存密钥。请勿在 Issues 中提交密钥或私人文本。

安装微软在线模式所需 Python 包

~~~powershell
python -m pip install -r requirements.txt
~~~

## 从源码构建 Windows 版

在 Windows 11 x64 上使用 PowerShell，需要 Windows 10 或 11 SDK 中的 UnionMetadata 目录及 Windows.winmd。构建脚本使用系统 .NET Framework 4.x 编译器和 WPF 程序集。

~~~powershell
.\build-fluent.ps1
.\轻读.exe
~~~

Integration.cs 实现框选识别与翻译，Continuous.cs 处理分段重试和单实例运行。Fluent.xaml 定义界面，FluentReader.cs 实现交互、快捷键和音频播放。使用 --preview 参数可生成预览及运行界面自检，测试密钥使用独立临时文件。建议在独立目录运行自检，预览文件会写入当前目录。
