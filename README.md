# 轻读 QingDu

Windows 11 桌面朗读工具。选中文字后按 **Alt + Q**，或将文字粘贴到窗口中朗读。支持置顶、暂停、试听和最小化到托盘。

![轻读音色置顶](pinned.png)

## 常用音色置顶

选中音色后，点击音色框旁的「☆ 置顶」。可同时置顶多个音色，最近置顶的排在最前。点击「★ 已置顶」即可取消。排序保存在本机，重启后仍然有效。标题栏上的置顶按钮只控制窗口位置。

## 下载与使用

从 [Releases](https://github.com/krisztiantsui/QingDu/releases/latest) 下载 QingDu-v1.1.0-win-x64.zip，完整解压后运行轻读Fluent.exe。适用于 Windows 11 x64 和 .NET Framework 4.8。程序未做代码签名。

| 快捷键 | 功能 |
| --- | --- |
| Alt + Q | 复制并朗读选区，会覆盖剪贴板 |
| Alt + W | 朗读剪贴板 |
| Alt + J | 停止 |

选区朗读要求目标程序支持 Ctrl+C。快捷键冲突时请先退出其他版本。最小化后双击托盘图标恢复窗口。

## 语音与隐私

- 离线模式默认使用 Windows 桌面语音，支持调速。请安装可供 SAPI 使用的中文语音。文本只在本机处理。
- 微软在线模式提供云希、云健、云扬、云夏。它使用第三方 edge-tts 客户端，文本会发送给微软，服务可用性取决于网络和接口。需另装 Python 3 和 FFmpeg 并加入 PATH，然后在解压目录运行下面的命令。使用自定义位置时可设置 QINGDU_PYTHON 和 QINGDU_FFMPEG 为对应可执行文件的完整路径。
- DeepSeek 模式提供海星和暗潮。文本将发送给 DeepSeek，使用自己的 API Key 并按服务商规则付费。点击保存后使用 Windows DPAPI 当前用户加密，存放在 %LOCALAPPDATA%\QingDu\deepseek.bin。点击清除可删除已保存密钥。请勿在 Issues 中提交密钥或私人文本。

安装微软在线模式所需 Python 包

~~~powershell
python -m pip install -r requirements.txt
~~~

## 从源码构建

在 Windows 11 x64 上使用 PowerShell，构建脚本使用系统 .NET Framework 4.x 编译器和 WPF 程序集。

~~~powershell
.\build-fluent.ps1
.\轻读Fluent.exe
~~~

Fluent.xaml 定义界面，FluentReader.cs 实现交互、快捷键和音频播放。使用 --preview 参数可生成预览及运行界面自检，测试密钥使用独立临时文件。建议在独立目录运行自检，预览文件会写入当前目录。
