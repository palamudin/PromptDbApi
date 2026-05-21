import { LogoMark } from './Icons';

interface HeaderProps {
  datasetName?: string;
}

export function Header({ datasetName }: HeaderProps) {
  return (
    <header className="app-header">
      <div className="brand-lockup">
        <LogoMark />
        <div>
          <div className="brand-title">PromptDbApi</div>
          <div className="brand-subtitle">Read-only dataset console</div>
        </div>
      </div>
      <div className="header-status">
        <span className="status-pill">Read-only</span>
        <span className="status-dot" aria-hidden="true" />
        <span className="status-label">{datasetName ?? 'No dataset selected'}</span>
      </div>
    </header>
  );
}
