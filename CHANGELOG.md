# Changelog

本项目遵循 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/) 的记录方式。

## [2.1.1] - 2026-12-22

### Fixed

- 修复单文件版在部分环境下启动时提示 `Could not create temporary directory!` 的问题
- 单文件外层改为内置启动器：首次运行时把运行组件释放到本机应用数据目录（不可写时回退到 exe 同目录的 `KeyType-runtime`），之后直接复用，不再依赖系统临时目录

## [2.1.0] - 2026-12-22

### Added

- 单文件 `KeyType.exe` 便携版：直接双击，不再需要 `_internal` 文件夹或 zip
- 界面底部新增「许可」入口，可查看完整的 MITNC-1.0 许可证（许可证同时打包进 exe）

### Changed

- 项目许可证从 MIT 改为 MIT + NO CLAUDE License (MITNC-1.0)；限制对象与条款见 `LICENSE`
- 打包方式由 onedir + zip 改为 PyInstaller 单文件 exe
- GitHub Actions 与发布说明改为上传/下载 `KeyType.exe`

## [2.0.0] - 2026-12-22

### Added

- **文字暂存区**：可以把多条文字先粘贴进暂存区，需要时提取到键入区
- 暂存区支持从输入框存入、从剪贴板存入、复制、删除和双击提取
- 暂存内容随设置持久化到本机，最多保存 100 条
- 键入区新增「暂存区」快捷入口，并在标签栏显示暂存条数
- 新增暂存区界面截图 `docs/stash.png`

### Changed

- 键入区标题明确为「键入区（打印区）」
- 窗口高度调整为 650 逻辑像素，容纳新的标签栏
- 在暂存区视图下禁用全局热键，避免误发送旧的键入内容
- `Ctrl+Enter` 在暂存区中用于「存入暂存区」，在键入区中用于开始键入

## [1.0.0] - 2026-11-04

### Added

- Windows 平台基于 `SendInput` 的逐字键入，绕过网页粘贴限制
- 中文、English、数字、Emoji 和多行文本支持
- 2 / 3 / 5 / 8 秒切换等待，慢 / 标准 / 快三档输入速度
- 回车 / Shift+回车两种换行方式
- 全局热键 `Ctrl+Alt+K`
- 倒计时与输入进度浮层，`Esc` 随时中止
- 目标窗口权限检测：目标以管理员运行时给出明确提示
- 单实例运行，避免热键冲突
- 本地设置持久化，支持 `%APPDATA%` 不可写时回退到程序目录
- 禁用粘贴测试页 `demo/paste-guard-demo.html`
- PyInstaller 打包脚本、管理员启动脚本、Windows 构建 CI

### Fixed

- 修复输入完成后立即抢回焦点导致末尾字符丢失的问题
- 修复目标窗口权限更高时误报“完成”的问题
- 修复带 UTF-8 BOM 的设置文件无法读取的问题
