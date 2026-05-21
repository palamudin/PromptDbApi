import { ActivityIcon, AskIcon, CollapseIcon, DatasetIcon, IntegrationIcon, UploadIcon } from './Icons';

export type ActiveView = 'upload' | 'dataset' | 'ask' | 'integrations' | 'activity';

interface SidebarProps {
  activeView: ActiveView;
  collapsed: boolean;
  onChangeView: (view: ActiveView) => void;
  onToggleCollapsed: () => void;
}

const items = [
  { id: 'upload' as const, label: 'Upload', icon: UploadIcon },
  { id: 'dataset' as const, label: 'Schema', icon: DatasetIcon },
  { id: 'ask' as const, label: 'Ask', icon: AskIcon },
  { id: 'integrations' as const, label: 'Integrations', icon: IntegrationIcon },
  { id: 'activity' as const, label: 'Activity', icon: ActivityIcon },
];

export function Sidebar({ activeView, collapsed, onChangeView, onToggleCollapsed }: SidebarProps) {
  return (
    <aside className={`app-sidebar ${collapsed ? 'is-collapsed' : ''}`}>
      <nav aria-label="Workspace">
        {items.map((item) => {
          const Icon = item.icon;
          return (
            <button
              key={item.id}
              type="button"
              className={`sidebar-item ${activeView === item.id ? 'is-active' : ''}`}
              title={collapsed ? item.label : undefined}
              onClick={() => onChangeView(item.id)}
            >
              <Icon />
              <span>{item.label}</span>
            </button>
          );
        })}
      </nav>
      <button
        type="button"
        className="sidebar-item sidebar-collapse"
        title={collapsed ? 'Expand sidebar' : 'Collapse sidebar'}
        onClick={onToggleCollapsed}
      >
        <CollapseIcon />
        <span>Collapse</span>
      </button>
    </aside>
  );
}
