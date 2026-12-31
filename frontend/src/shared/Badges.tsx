import type { EvidenceGrade, ThesisStatus } from '../api/client';

export function EvidenceBadge({ grade }: { grade: EvidenceGrade | string }) {
  return <span className={`badge grade-${grade}`}>Grade {grade}</span>;
}

export function ThesisStatusBadge({ status }: { status: ThesisStatus | null | undefined }) {
  if (!status) return <span className="badge grade-C">No thesis</span>;
  const label = status === 'RedFlag' ? 'Red Flag' : status;
  return <span className={`badge status-${status}`}>{label}</span>;
}

export function NdValue({
  value,
  decimals = 2,
  prefix = '',
  suffix = '',
}: {
  value: number | null | undefined;
  decimals?: number;
  prefix?: string;
  suffix?: string;
}) {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return <span style={{ color: 'var(--text-muted)' }}>N/D</span>;
  }
  return (
    <span className="mono">
      {prefix}
      {value.toFixed(decimals)}
      {suffix}
    </span>
  );
}
