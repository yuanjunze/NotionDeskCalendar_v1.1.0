# Notion Desk Calendar v1.1.0 — 通用数据驱动版

Windows 10/11 原生 C# / WinForms 桌面日历。非 Notion 或 Google 官方产品。保留 v1.0.5 的界面、自由拖动、桌面挂载和开机自启。此版本仅通过 Google Calendar API 读取日程，不再下载或解析 ICS。Notion Calendar 与本组件读取同一个 Google 日历。

## 更新安装

1. 通过托盘图标 Exit 退出旧版。完整解压本 ZIP。
2. 双击 Install.cmd（纯 CMD，不调用 PowerShell）。本机编译并运行离线 API 查询/JSON 解析及整点计划自检；成功后替换 EXE。安装目录为 `%USERPROFILE%\MyApps\NotionDeskCalendar`。原有布局、拖动位置和有效 API 授权保留；旧 API 缓存不再读取，新缓存与日历及授权绑定；刷新策略改为每日 08:00–18:00 整点；原 iCal 配置不再使用。
3. 如尚未配置 API 授权，首次启动会提示设置。也可在托盘右键 Settings…。
4. 旧 `cache.dat` 不会被读取；API 专用缓存文件为 `api-cache-v108.dat`。没有成功的 API 同步之前，不显示旧 ICS 日程。旧缓存文件可自行删除（不影响线上日历）。

## 一次性 Google OAuth 配置

**推荐：每位使用者自行创建 Personal mode OAuth Desktop app 凭证。** 在 [Google Auth Platform 的个人模式入口](https://console.cloud.google.com/auth/overview/personal) 创建个人项目和桌面客户端，下载 JSON，并确认该项目已启用 Calendar API。然后直接执行下方第 6–7 步。Personal mode 凭证只能由其创建者使用；请不要上传或共享 JSON。以下第 1–5 步是传统 External 模式的备选流程。

使用与 Notion Calendar 相同的个人 Google 账号。无需公开日历，不需要将凭证发给任何人。

1. https://console.cloud.google.com/ ：创建项目，例如 `Notion Desk Calendar`。选择该项目。
2. https://console.cloud.google.com/apis/library/calendar-json.googleapis.com ：点击 Enable，启用 Google Calendar API。
3. Google Auth Platform → Get started（如果未配置）。Branding 填应用名、用户支持邮箱及联系邮箱。Audience 选择 External（个人 Gmail）；Testing 状态下在 Test users 添加自己的 Gmail。
4. Data Access → Add or remove scopes，添加 `https://www.googleapis.com/auth/calendar.events.readonly` 和 `https://www.googleapis.com/auth/calendar.calendarlist.readonly`。分别读取日程和日历颜色元数据，均为只读权限。
5. Clients → Create client → Application type: Desktop app → Create。下载该 client 的 JSON 文件（不是 API key，也不是 Web application）。
6. 组件 Settings 中Google Calendar ID 保持 `primary`（主日历）或输入目标日历 ID，点击 Select OAuth JSON and sign in…，选择刚下载的 JSON。在默认浏览器选择同一 Google 账号并同意只读权限。程序收到回调、交换 token 并验证指定日历能访问后，显示 `Signed in — calendar access verified`。
7. 点击 Save；同步成功后底部显示 `Google Calendar · API` 与同步时间。托盘 Refresh now 可手动刷新。

**Testing 模式提醒：** Google External + Testing 的日历授权刷新令牌通常 7 天过期；届时需重新授权。长期使用可在 Audience 中按 Google 的流程选择 Publish app / In production；个人自用也要遵守 OAuth 政策，可能仍有未验证提示、配额或验证要求。不要为此关闭账号安全功能。凭证由 Windows DPAPI 当前用户加密保存在本机 settings.json，不需要把 JSON、token 或原 iCal 地址上传给任何人。

Google 官方文档：
- https://developers.google.com/workspace/guides/create-credentials
- https://developers.google.com/identity/protocols/oauth2/native-app
- https://developers.google.com/workspace/calendar/api/v3/reference/events/list
- https://developers.google.com/identity/protocols/oauth2

## 同步机制

- 仅对明确的 Google Calendar ID 请求 events.list，不读取 ICS，不在本地展开 RRULE。
- `singleEvents=true`, `showDeleted=false`, `showHiddenInvitations=false`, `orderBy=startTime`。读取当前时间起未来 180 天内与时间范围相交的事件，服务端展开重复日程，支持翻页。额外过滤已取消实例及本人已拒绝的邀请；不会按标题过滤历史事件。
- 每日 08:00、09:00 … 18:00 自动刷新（Windows 本地时区，定时器最多约 30 秒延迟）；18:00 后停止自动网络请求，次日 08:00 恢复。工作时段首次启动且本小时缓存未更新时补刷一次；唤醒后在工作时段合并补刷，不逐个补历史整点。手动 Refresh now 和首次授权可在任意时间执行，断网显示 API 专用的上次成功缓存；不会回退 ICS。授权过期或权限异常时在底部显示失败提示，重新授权即可。当前版本每次刷新用 refresh token 获取 access token。
- 只读 scope，不创建/修改/取消线上会议，不邀请参会者。其他 Google 日历或 Notion 数据库不自动合并。
- OAuth 使用系统浏览器、本机 loopback 随机端口、PKCE、state 校验。不会在软件窗口收集 Google 密码。

## 桌面设置

- 日程标题和地点直接使用日历返回的数据；颜色通过 API 的 colorId、颜色表和日历背景色获取；无法读取颜色时使用统一默认色，不根据标题猜测颜色。地点缺失时留空。旧授权仍可读取日程；若希望同步真实颜色，用原 OAuth JSON 再授权一次即可，无需新建项目。

- 移除 30 秒无条件窗口重绘及兼容模式重复置底。仅在可见内容变化时主动重绘；只有实际布局或桌面宿主变化才移动窗口。
- 双缓冲并禁止单独擦除背景。Explorer 的 WorkerW 创建消息只在首次挂载、模式切换或 Explorer 重启时尝试，普通同步不重新挂载。
- 自检增加整点计划、18:00 边界和启动补刷规则；Windows 实机闪烁仍需验证。

- 兼容模式下按住顶部日期区域自由拖动，松开自动保存位置；嵌入模式下托盘 Move widget (drag header)，移动后 Finish moving widget。
- 若 WorkerW 嵌入导致不可见，请取消 Embed behind desktop icons，保留原兼容模式。该模式为非置顶窗口，Win+D 可能隐藏；可从托盘恢复。Windows Explorer 的内部桌面层结构不是稳定的公开 Widget API。
- 原有深色 UI、显示条数、显示器、宽度、偏移不变；刷新策略固定为每小时；开机自启由当前用户 Run 注册表项控制。托盘 Exit 退出，Uninstall.cmd 卸载（不影响线上日历）。

## 验证范围

交付为源码 + Windows 本机编译脚本，不含预编译 EXE。制作环境为 Linux，没有 Windows C# 编译器和真实 OAuth 授权，未执行 Windows 编译、离线自检或联网同步；安装脚本在本机执行自检并输出 selftest.txt。自检使用合成 Google API JSON，校验普通/全天事件、取消/拒绝过滤、翻页字段、查询参数、API 颜色映射、原始标题与地点、缺失字段的默认显示。包含 GitHub Actions Windows 编译与离线自检工作流，尚未运行。若编译或自检失败，旧 EXE 不被替换。如果 API 返回意外日程，请检查日历 ID 与服务器端数据。
