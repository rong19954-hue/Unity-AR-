import { useCallback, useEffect, useMemo, useState } from "react";
import { fetchIssues, updateIssueStatus } from "./api";
import type { Issue, IssueStatus, Priority } from "./types";

const statusLabels: Record<IssueStatus, string> = {
  open: "待处理",
  in_progress: "处理中",
  resolved: "已解决",
};

const priorityLabels: Record<Priority, string> = {
  low: "低",
  medium: "中",
  high: "高",
};

export default function App() {
  const [issues, setIssues] = useState<Issue[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [updatingId, setUpdatingId] = useState<string | null>(null);
  const [statusFilter, setStatusFilter] = useState<IssueStatus | "all">("all");

  const loadIssues = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const response = await fetchIssues();
      setIssues(response.items);
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "加载失败，请稍后重试。");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadIssues();
  }, [loadIssues]);

  const visibleIssues = useMemo(
    () => (statusFilter === "all" ? issues : issues.filter((issue) => issue.status === statusFilter)),
    [issues, statusFilter],
  );

  async function changeStatus(issue: Issue, status: IssueStatus) {
    if (issue.status === status) return;
    setUpdatingId(issue.id);
    setError("");
    try {
      const updated = await updateIssueStatus(issue.id, status);
      setIssues((current) => current.map((item) => (item.id === updated.id ? updated : item)));
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "状态更新失败。");
    } finally {
      setUpdatingId(null);
    }
  }

  return (
    <main className="page-shell">
      <header className="hero">
        <div>
          <p className="eyebrow">PARK INSPECTION</p>
          <h1>现场巡检问题管理台</h1>
          <p className="subtitle">查看 Unity AR 现场上报，并跟踪问题处理状态。</p>
        </div>
        <button className="refresh-button" type="button" onClick={() => void loadIssues()} disabled={loading}>
          {loading ? "刷新中…" : "刷新数据"}
        </button>
      </header>

      <section className="toolbar" aria-label="问题筛选">
        <strong>{issues.length} 条问题</strong>
        <label>
          状态
          <select value={statusFilter} onChange={(event) => setStatusFilter(event.target.value as IssueStatus | "all")}>
            <option value="all">全部</option>
            <option value="open">待处理</option>
            <option value="in_progress">处理中</option>
            <option value="resolved">已解决</option>
          </select>
        </label>
      </section>

      {error && (
        <div className="error-panel" role="alert">
          <span>{error}</span>
          <button type="button" onClick={() => void loadIssues()}>重试</button>
        </div>
      )}

      {loading && issues.length === 0 ? (
        <div className="state-panel">正在加载问题…</div>
      ) : visibleIssues.length === 0 ? (
        <div className="state-panel">当前没有符合条件的问题。</div>
      ) : (
        <section className="issue-grid" aria-label="巡检问题列表">
          {visibleIssues.map((issue) => (
            <article className="issue-card" key={issue.id}>
              <div className="card-heading">
                <span className={`priority priority-${issue.priority}`}>{priorityLabels[issue.priority]}优先级</span>
                <time dateTime={issue.createdAt}>{new Date(issue.createdAt).toLocaleString("zh-CN")}</time>
              </div>
              <h2>{issue.title}</h2>
              <p className={issue.description ? "description" : "description muted"}>
                {issue.description || "未填写问题描述"}
              </p>
              <dl className="metadata">
                <div><dt>位置</dt><dd>{issue.position.x.toFixed(2)}, {issue.position.y.toFixed(2)}, {issue.position.z.toFixed(2)}</dd></div>
                <div><dt>编号</dt><dd title={issue.id}>{issue.id.slice(0, 10)}</dd></div>
              </dl>
              <label className="status-control">
                处理状态
                <select
                  value={issue.status}
                  disabled={updatingId === issue.id}
                  onChange={(event) => void changeStatus(issue, event.target.value as IssueStatus)}
                >
                  {(Object.keys(statusLabels) as IssueStatus[]).map((status) => (
                    <option key={status} value={status}>{statusLabels[status]}</option>
                  ))}
                </select>
              </label>
            </article>
          ))}
        </section>
      )}
    </main>
  );
}
