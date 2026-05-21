import type { ActivityItem } from '../types';

interface ActivityPanelProps {
  items: ActivityItem[];
}

export function ActivityPanel({ items }: ActivityPanelProps) {
  return (
    <section className="workspace-panel" aria-labelledby="activity-title">
      <div className="panel-heading">
        <div>
          <h1 id="activity-title">Activity</h1>
          <p>Local session events for uploads, previews, asks, and errors.</p>
        </div>
      </div>
      <div className="activity-list">
        {items.length === 0 ? (
          <div className="empty-state">No activity yet.</div>
        ) : items.map((item) => (
          <div className={`activity-item is-${item.kind}`} key={item.id}>
            <span className="activity-kind">{item.kind}</span>
            <span className="activity-message">{item.message}</span>
            <time>{item.at}</time>
          </div>
        ))}
      </div>
    </section>
  );
}
