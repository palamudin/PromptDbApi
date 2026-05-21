interface DataTableProps {
  rows: Record<string, unknown>[];
  emptyText: string;
}

export function DataTable({ rows, emptyText }: DataTableProps) {
  if (rows.length === 0) {
    return <div className="empty-state">{emptyText}</div>;
  }

  const columns = Object.keys(rows[0]);

  return (
    <div className="table-scroll">
      <table className="table table-sm align-middle data-table">
        <thead>
          <tr>
            {columns.map((column) => (
              <th key={column}>{column}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row, rowIndex) => (
            <tr key={rowIndex}>
              {columns.map((column) => (
                <td key={column}>{formatCell(row[column])}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function formatCell(value: unknown): string {
  if (value === null || value === undefined) {
    return '';
  }

  if (typeof value === 'object') {
    return JSON.stringify(value);
  }

  return String(value);
}
