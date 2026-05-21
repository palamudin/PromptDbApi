interface IconProps {
  className?: string;
}

function IconBase({ children, className }: React.PropsWithChildren<IconProps>) {
  return (
    <svg className={className ?? 'nav-icon'} viewBox="0 0 24 24" aria-hidden="true" focusable="false">
      {children}
    </svg>
  );
}

export function UploadIcon(props: IconProps) {
  return (
    <IconBase {...props}>
      <path d="M12 16V4" />
      <path d="m7 9 5-5 5 5" />
      <path d="M5 20h14" />
    </IconBase>
  );
}

export function DatasetIcon(props: IconProps) {
  return (
    <IconBase {...props}>
      <ellipse cx="12" cy="5" rx="7" ry="3" />
      <path d="M5 5v7c0 1.7 3.1 3 7 3s7-1.3 7-3V5" />
      <path d="M5 12v7c0 1.7 3.1 3 7 3s7-1.3 7-3v-7" />
    </IconBase>
  );
}

export function AskIcon(props: IconProps) {
  return (
    <IconBase {...props}>
      <path d="M5 6h14" />
      <path d="M5 12h9" />
      <path d="M5 18h6" />
      <path d="m17 16 2 2 3-4" />
    </IconBase>
  );
}

export function ActivityIcon(props: IconProps) {
  return (
    <IconBase {...props}>
      <path d="M4 12h4l2-6 4 12 2-6h4" />
    </IconBase>
  );
}

export function IntegrationIcon(props: IconProps) {
  return (
    <IconBase {...props}>
      <path d="M8 12h8" />
      <path d="M7 7h.01" />
      <path d="M17 17h.01" />
      <path d="M9 7h4a5 5 0 0 1 5 5v0" />
      <path d="M15 17h-4a5 5 0 0 1-5-5v0" />
    </IconBase>
  );
}

export function CollapseIcon(props: IconProps) {
  return (
    <IconBase {...props}>
      <path d="M15 6 9 12l6 6" />
    </IconBase>
  );
}

export function LogoMark() {
  return (
    <svg className="logo-mark" viewBox="0 0 32 32" aria-hidden="true" focusable="false">
      <rect x="5" y="5" width="22" height="22" rx="5" />
      <path d="M10 12h12M10 17h8M10 22h12" />
    </svg>
  );
}
