# 现场巡检问题标注（Unity AR + Go + React）

一个园区现场巡检原型：巡检人员在支持 AR 的手机上检测水平面、放置问题标记并上报；管理人员在 React 网页查看问题并修改处理状态；Go 服务负责统一 API 和本地持久化。

```text
Unity AR（现场上报） → Go API（JSON 持久化） → React（查看与处理）
```

## 技术版本

| 部分 | 版本 / 技术 |
| --- | --- |
| 移动端 | Unity `2022.3.62f1` LTS、C#、AR Foundation `5.1.5`、ARCore XR Plugin `5.1.5`、Input System `1.7.0` |
| 管理端 | React、TypeScript、Vite |
| 后端 | Go `1.22+`、标准库 `net/http`、本地 JSON 文件 |

## 目录

```text
.
├─ unity/      # Unity AR 移动端
├─ admin/      # React + TypeScript 管理端
├─ backend/    # Go API 与 JSON 持久化
├─ AI_LOG.md   # AI 使用记录
└─ README.md
```

## 快速启动

### 1. 启动 Go 后端

```bash
cd backend
go run .
```

默认监听 `0.0.0.0:8080`，数据写入 `backend/data/issues.json`。可通过环境变量覆盖：

```bash
ADDR=:8080 DATA_FILE=./data/issues.json go run .
```

检查服务：

```bash
curl http://localhost:8080/health
```

预期响应：

```json
{"status":"ok"}
```

### 2. 启动 React 管理端

```bash
cd admin
npm install
npm run dev
```

浏览器打开 `http://localhost:5173`。默认 API 地址是 `http://localhost:8080`；如需修改，复制 `.env.example` 为 `.env` 并设置：

```text
VITE_API_BASE_URL=http://localhost:8080
```

### 3. 配置 Unity Android 真机

1. 使用 Unity Hub 安装并打开 Unity `2022.3.62f1`，同时安装 Android Build Support、SDK、NDK 与 OpenJDK。
2. 在 Unity Hub 中打开 `unity/` 目录，等待 Package Manager 完成依赖恢复。
3. 执行菜单 **Tools → Inspection → Prepare Android Build**，生成并加入运行场景。
4. 打开 **Edit → Project Settings → XR Plug-in Management → Android**，启用 **ARCore**。
5. 确认 **Player → Active Input Handling** 为 `Input System Package (New)` 或 `Both`。
6. 将支持 ARCore 的 Android 手机通过 USB 连接电脑，启用开发者模式与 USB 调试。
7. 使用 **File → Build Settings → Android → Build And Run** 安装到真机。

> iOS 可改用 ARKit XR Plugin，但本仓库默认以 Android + ARCore 为验证目标。

## Unity 如何配置 Go 后端地址

手机不能使用 `localhost` 访问电脑。请确保手机与电脑连接同一局域网，并完成以下步骤：

1. 在电脑运行 `ipconfig`（Windows）或 `ifconfig` / `ip addr`（macOS/Linux），找到局域网 IPv4，例如 `192.168.1.10`。
2. 启动 Go 服务并允许系统防火墙放行 TCP `8080` 端口。
3. 打开手机 App，在底部“后端地址”输入框填写 `http://192.168.1.10:8080`。
4. 输入完成后点击其他区域，地址会保存到 `PlayerPrefs`，下次启动继续使用。

Android 工程已允许开发环境访问局域网 HTTP。正式发布时应使用 HTTPS 并限制网络安全配置。

## 使用流程

1. 移动手机扫描地面或桌面等水平面。
2. 点击检测到的平面，在命中位置放置红色球形标记。
3. 填写标题、描述和优先级，点击“提交问题”。
4. React 管理端点击“刷新数据”，查看新问题。
5. 将状态修改为 `待处理`、`处理中` 或 `已解决`。
6. 重启 Go 服务后刷新网页，确认问题仍然存在。

Unity 使用 Event System 判断触点是否位于 UI 上；点击输入框、下拉框和提交按钮时不会触发 AR 标记放置。

## API

三端统一使用以下数据结构：

```json
{
  "id": "后端生成",
  "title": "入口墙面破损",
  "description": "左侧墙体存在裂缝",
  "priority": "high",
  "status": "open",
  "position": { "x": 0.42, "y": 0.03, "z": 1.26 },
  "createdAt": "2026-09-02T12:00:00Z",
  "updatedAt": "2026-09-02T12:00:00Z"
}
```

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| `GET` | `/health` | 服务状态检查 |
| `POST` | `/api/issues` | 新建问题；后端生成 ID、时间并设置默认状态 `open` |
| `GET` | `/api/issues` | 返回 `{ "items": [...] }`，按创建时间倒序 |
| `PATCH` | `/api/issues/{id}/status` | 请求体 `{ "status": "in_progress" }` |

参数错误统一返回 HTTP `400`：

```json
{"error":"priority must be one of: low, medium, high"}
```

### 创建问题示例

```bash
curl -X POST http://localhost:8080/api/issues \
  -H "Content-Type: application/json" \
  -d '{"title":"入口墙面破损","description":"左侧墙体存在裂缝","priority":"high","position":{"x":0.42,"y":0.03,"z":1.26}}'
```

## 验证

### 后端自动测试

```bash
cd backend
go test ./...
```

测试覆盖：创建问题、唯一 ID 与默认状态、状态修改、参数校验、CORS 预检，以及重新创建 Store 后的数据持久化。

### React 构建检查

```bash
cd admin
npm run build
```

### 推荐的演示录制顺序

手机视频（3～5 分钟）：扫描真实水平面 → 点击放置标记 → 填写并提交 → 展示成功提示。

电脑视频（3～5 分钟）：启动 Go 与 React → 刷新看到手机上报 → 修改状态 → 停止并重启 Go → 再次刷新确认数据保留。

## 已完成

- AR Foundation 水平平面检测、半透明平面可视化与平面内射线命中
- 真机触摸放置、移动单个标记并记录世界坐标
- 标题、描述、优先级表单和成功/失败反馈
- UI 点击防止误放置 AR 标记
- Go 健康检查、创建、列表与状态更新 API
- 标题、优先级和状态枚举校验及明确错误响应
- 唯一 ID、默认状态、UTC 创建/更新时间
- JSON 文件持久化与并发读写保护
- React 问题列表、状态筛选、状态修改和错误兜底
- 浏览器跨域访问支持

## 未完成

- 未提交 APK（题目不强制）
- 未提交演示视频；需要在支持 ARCore 的真机和录屏环境中录制
- 未实现登录、权限、删除、WebSocket、跨会话空间锚点等加分项

## 已知问题与边界

- 当前仓库在本开发环境中无法运行 Unity Editor 或进行 ARCore 真机验证；Unity 代码和配置仍需在目标真机按上述步骤做最终验收。
- AR 标记只存在于当前运行会话；历史问题不会恢复到完全相同的真实物理位置，符合题目要求。
- 数据库使用单机 JSON 文件，适合原型与单实例运行；多实例部署应改用 SQLite/PostgreSQL。
- CORS 当前允许任意来源，方便局域网演示；生产环境应限制为实际管理端域名。
- Android 为便于局域网调试允许明文 HTTP；生产环境应改用 HTTPS。

## 安全说明

仓库不包含 API Key、Token 或账号凭据。提交前请再次检查录屏、日志和本地 `.env`，避免泄露局域网以外的敏感信息。
