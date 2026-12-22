# 发布到 GitHub

本文是给仓库维护者的发布清单，普通用户看 [README](../README.md) 即可。

## 1. 上传源码

本目录已经初始化为 `main` 分支的 git 仓库并连接了远端。把新提交和 tag 推送上去：

```powershell
git push origin main
git push origin v2.1.1
```

如果是在新目录重新开始：

```powershell
git init -b main
git add .
git commit -m "feat: KeyType 2.1.1"
git remote add origin https://github.com/USERNAME/keytype.git
git push -u origin main
```

仓库只需要提交源码、测试页、文档和构建脚本。`dist/` 与 `build/` 已在 `.gitignore` 中忽略，不要把 exe 提交进仓库。

## 2. 创建 Release

### 方式 A：网页上传

1. 在本地执行 `.\build.cmd`，生成单个文件 `dist\KeyType.exe`
2. 打开 GitHub 仓库 → **Releases** → **Draft a new release**
3. Tag 填 `v2.1.1`，标题填 `KeyType 2.1.1`
4. 把 `dist\KeyType.exe` 拖入附件区域
5. 发布

### 方式 B：GitHub CLI

```powershell
gh release create v2.1.1 `
  "dist\KeyType.exe" `
  --title "KeyType 2.1.1" `
  --notes "Single-file portable exe. See CHANGELOG.md."
```

## 3. 使用 Actions 构建

`.github/workflows/windows-build.yml` 会在以下时机运行：

- push 到 `main`
- pull request
- 手动触发（Actions → Windows build → Run workflow）
- push 形如 `v*` 的 tag

在 Actions 运行结果的 **Artifacts** 中下载 `KeyType-Windows`，里面就是单文件 `KeyType.exe`。

如果希望打 tag 时自动创建 Release，可以在 workflow 中追加一个使用
[`softprops/action-gh-release`](https://github.com/softprops/action-gh-release) 的发布 job，
并授予 `contents: write` 权限；当前默认只上传 Artifact，不自动发布。

## 4. 发布前检查

- [ ] `python -m py_compile app.py winapi.py` 通过
- [ ] `.\build.cmd` 成功，`dist` 中只有单个 `KeyType.exe`
- [ ] exe 体积约 13 MB，运行后窗口正常打开；exe 文件属性中的文件版本为 2.1.1
- [ ] 首次启动能在应用数据目录或 exe 同目录正确释放运行组件，第二次启动更快
- [ ] 点击程序底部「许可」能看到完整的 MITNC-1.0 文本
- [ ] `git status` 没有 `dist/`、`build/`、日志或本地设置文件
- [ ] README 截图、下载文件名与实际 Release 一致
- [ ] 在普通权限和管理员权限下各测试一次
- [ ] 更新 `CHANGELOG.md`

## 5. 版本号

当前版本为 `2.1.1`，散落在：

- `version_info.txt`
- `README.md`
- `CHANGELOG.md`

升级版本时一起修改；发布文件名保持为 `KeyType.exe`（版本写在 Release 标题和 exe 属性中）。

## 6. 仓库设置建议

在 GitHub 仓库首页点 **About** 的齿轮，可以填写：

- Description：`Windows 键盘代打：用 SendInput 绕过网页禁止粘贴，支持全局热键、中文和 Emoji。`
- Website：可留空，或填 Release 页面
- Topics：`windows`、`sendinput`、`clipboard`、`automation`、`python`、`tkinter`、`paste-bypass`

如果有条件，建议在 Releases 里保留至少一个可运行的单文件 exe，并在仓库简介里直接引导用户下载。
