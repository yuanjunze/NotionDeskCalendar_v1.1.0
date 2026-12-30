# Notion Desk Calendar

[English](README.md)

一款基于 C# 和 WinForms 开发的 Windows 10/11 轻量级桌面日历组件。无需打开浏览器或完整日历应用，即可在桌面查看即将到来的日程。

组件通过 Google Calendar 官方 API 读取日程。如果 Notion Calendar 连接的是同一个 Google 日历，其中的日程也会同步显示在桌面组件上。

## 主要功能

- 极简深色界面，显示日程标题、时间、地点及日历颜色。
- 支持桌面嵌入、自由拖动、位置记忆和多显示器。
- 支持自定义组件宽度和显示日程数量。
- 支持开机自启动和系统托盘管理。
- 每天 08:00–18:00 整点自动同步，随时支持手动刷新。
- 通过 Google Calendar API 只读访问日程，由 Google 服务端处理重复日程。
- 使用 Windows DPAPI 加密本地凭证和离线日历缓存。
- 原生 WinForms 绘制，采用双缓冲和按需重绘，不依赖 Electron、Python 或内嵌浏览器。

## 安装

**系统要求：** Windows 10 或 11、.NET Framework 4.x C# 编译器、Google 账号，以及用于授权和同步的网络连接。

1. 从 GitHub Releases 下载源码压缩包，或在本仓库点击 **Code → Download ZIP**。
2. 完整解压后，双击 `Install.cmd`。
3. 安装脚本会在本机编译程序、运行离线自检，并为当前 Windows 用户设置开机自启。
4. 在系统托盘中找到日历图标，打开 **Settings…** 连接账号。

安装目录：

```text
%USERPROFILE%\MyApps\NotionDeskCalendar
```

通常无需管理员权限、PowerShell 脚本或 Visual Studio。受组织管理的 Windows 设备可能存在额外的运行限制。

## 连接 Google Calendar

每位使用者自行创建 OAuth 客户端，使用与 Notion Calendar 相同的 Google 账号。无需公开日历，也无需使用共享 API 凭证。

### 1. 创建 OAuth 凭证

**个人使用推荐：** 打开 [Google Auth Platform — Personal mode（个人模式）](https://console.cloud.google.com/auth/overview/personal)（如账号支持），创建个人项目，选择 **Desktop app**，下载 OAuth 客户端 JSON 文件。个人模式凭证用于其创建者的 Google 账号。

随后，在同一个项目中打开 [Google Calendar API](https://console.cloud.google.com/apis/library/calendar-json.googleapis.com)，确认 API 已启用。

如果个人模式不可用，可在 [Google Auth Platform](https://console.cloud.google.com/auth/overview) 创建 External 类型的桌面 OAuth 客户端，配置下方只读权限，并在 Testing 状态下通过 **Audience → Test users** 添加自己的账号。External/Testing 模式下，日历授权的刷新令牌通常 7 天过期；长期使用需遵循 Google 的发布与验证政策。

组件请求以下只读权限：

| OAuth 权限 | 用途 |
| --- | --- |
| `https://www.googleapis.com/auth/calendar.events.readonly` | 读取日历事件 |
| `https://www.googleapis.com/auth/calendar.calendarlist.readonly` | 读取日历列表及颜色信息 |

### 2. 授权桌面组件

1. 右键托盘中的日历图标，选择 **Settings…**。
2. **Google Calendar ID** 保持 `primary`，即主日历；也可填写其他有权访问的 Google 日历 ID。
3. 点击 **Select OAuth JSON and sign in…**，选择下载的桌面 OAuth 客户端 JSON 文件。
4. 在浏览器中登录 Google 账号并同意所需的只读权限。
5. 返回软件，确认日历访问验证成功，点击 **Save**。
6. 通过托盘菜单中的 **Refresh now** 检查同步结果。

组件使用系统浏览器、本地回环地址回调、PKCE 和 state 校验，不会收集 Google 账号密码。OAuth JSON 和令牌由使用者自行保管，不应共享。

## 使用方法

| 托盘菜单 | 功能 |
| --- | --- |
| Settings… | 设置日历连接和桌面布局 |
| Refresh now | 立即同步日程 |
| Move widget (drag header) | 嵌入桌面时进入拖动模式 |
| Finish moving widget | 保存位置并恢复桌面嵌入 |
| Open Notion Calendar / Open Google Calendar | 打开对应的日历网页 |
| Show / hide widget | 显示或隐藏组件 |
| Start with Windows | 开启或关闭开机自启动 |
| Exit | 退出程序 |

兼容模式下可直接按住顶部日期区域拖动，重新启动时恢复已保存的位置。

自动同步按照 Windows 本地时区在每天 08:00、09:00、……、18:00 整点执行。在该时段内启动或从休眠恢复时，如果当前小时尚未同步，组件可以补刷一次。手动刷新和授权不受时间限制。断网时显示最近一次成功同步的 API 缓存。

## 常见问题

| 问题 | 解决方法 |
| --- | --- |
| 桌面没有显示组件 | 在设置中取消 **Embed behind desktop icons**，必要时使用 **Show / hide widget** 恢复显示。 |
| 嵌入模式下无法拖动 | 在托盘选择 **Move widget (drag header)**，拖动顶部后选择 **Finish moving widget**。 |
| Google 提示 `403: access_denied` | 检查 OAuth 项目和登录账号；Testing 模式下检查测试用户列表。 |
| 浏览器提示 `127.0.0.1` 拒绝连接 | 关闭旧授权页面，重启组件并发起新的授权，授权期间保持组件运行。 |
| 日程缺失或显示异常 | 检查日历 ID，与 Google Calendar 对照，然后手动刷新。 |
| 授权过期 | 使用 OAuth 客户端 JSON 重新登录。 |
| 安装失败 | 查看安装窗口输出及安装目录中的 `selftest.txt`（如已生成）。 |

桌面嵌入依赖 Windows Explorer 的 WorkerW 实现，不同 Windows 版本的表现可能不同。非置顶兼容模式可能被 Win+D 隐藏。实际资源占用及显示稳定性取决于运行环境。

## 隐私与数据访问

- 仅使用只读日历权限，不会创建、修改、取消线上日程或发送会议邀请。
- 直接请求 Google Calendar API，不经过项目运营的中间服务器，不解析 ICS 订阅文件。
- 日程名称、地点和时间均来自 API。缺失地点时不显示，缺失颜色信息时使用统一默认色。
- 凭证和日程缓存由 Windows DPAPI 按当前用户在本机加密保护。
- 支持读取一个指定的 Google 日历，不直接同步 Notion 数据库或 Outlook 日历。
- 请勿向 GitHub 上传 OAuth JSON、令牌、本地设置、日历缓存或私密日历导出文件。

## 开发与测试

项目提供 `BuildTest.cmd` 用于编译与离线自检，并包含 GitHub Actions 工作流，可在代码提交或 Pull Request 时自动执行 Windows 编译测试。

```text
src/
  Program.cs            界面、桌面挂载和同步调度
  Calendar.cs           Google Calendar API、OAuth 和本地存储
  CalendarEvent.cs      日程数据模型
  EventPresentation.cs  日程显示映射与颜色解析
  Settings.cs           设置窗口
Install.cmd             编译和安装
Uninstall.cmd           卸载本地程序
BuildTest.cmd           编译和离线自检
```

离线测试覆盖 API 查询构建、日程解析、过滤、显示映射及刷新计划。真实 OAuth 授权、桌面嵌入和视觉显示仍应在目标 Windows 设备上验证。

卸载时，先从托盘退出软件，再运行 `Uninstall.cmd`。此操作移除已安装程序、本地配置、缓存及自启动项，不会修改线上日历。

## 参与贡献

欢迎提交 Issue 和 Pull Request。报告问题时，请提供 Windows 版本、复现步骤及相关错误信息。请使用虚构日历数据，并从日志和截图中移除个人信息及凭证。

## 参考文档

- [Google 桌面应用 OAuth 授权](https://developers.google.com/identity/protocols/oauth2/native-app)
- [Google Calendar API：Events.list](https://developers.google.com/workspace/calendar/api/v3/reference/events/list)
- [创建 Google OAuth 凭证](https://developers.google.com/workspace/guides/create-credentials)

Notion Desk Calendar 是独立项目，与 Notion 或 Google 官方无隶属关系，也不代表其官方认可。
