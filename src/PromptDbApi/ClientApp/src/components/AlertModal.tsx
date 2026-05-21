import { useEffect } from 'react';

export type AlertKind = 'danger' | 'warning' | 'info';

interface AlertModalProps {
  kind: AlertKind;
  title: string;
  message: string;
  onClose: () => void;
}

export function AlertModal({ kind, title, message, onClose }: AlertModalProps) {
  useEffect(() => {
    function closeOnEscape(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        onClose();
      }
    }

    document.addEventListener('keydown', closeOnEscape);
    return () => document.removeEventListener('keydown', closeOnEscape);
  }, [onClose]);

  return (
    <div className="alert-modal-backdrop" role="presentation" onMouseDown={onClose}>
      <section
        className={`alert-modal is-${kind}`}
        role="dialog"
        aria-modal="true"
        aria-labelledby="alert-modal-title"
        onMouseDown={(event) => event.stopPropagation()}
      >
        <div className="alert-modal-heading">
          <h2 id="alert-modal-title">{title}</h2>
          <button
            type="button"
            className="alert-modal-close"
            aria-label="Close alert"
            onClick={onClose}
          >
            x
          </button>
        </div>
        <p>{message}</p>
        <div className="alert-modal-actions">
          <button type="button" className="btn btn-primary action-button" onClick={onClose}>
            Acknowledge
          </button>
        </div>
      </section>
    </div>
  );
}
