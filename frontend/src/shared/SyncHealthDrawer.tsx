import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../api/client';

export function SyncHealthDrawer({ onClose }: { onClose: () => void }) {
  const qc = useQueryClient();
  const { data, isLoading } = useQuery({
    queryKey: ['sync-health'],
    queryFn: api.getSyncHealth,
  });

  const refreshMutation = useMutation({
    mutationFn: api.refreshNow,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['sync-health'] });
      qc.invalidateQueries({ queryKey: ['watchlist'] });
    },
  });

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true" aria-label="Sync health">
      <div className="modal-card" style={{ maxWidth: 680 }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
          <h3 style={{ margin: 0 }}>Sync health & ingestion runs</h3>
          <div style={{ display: 'flex', gap: 8 }}>
            <button
              className="btn btn-primary btn-sm"
              onClick={() => refreshMutation.mutate()}
              disabled={refreshMutation.isPending}
            >
              {refreshMutation.isPending ? 'Syncing...' : 'Refresh now'}
            </button>
            <button className="btn btn-sm" onClick={onClose}>Close</button>
          </div>
        </div>

        {isLoading || !data ? (
          <p>Loading sync status...</p>
        ) : (
          <div style={{ display: 'grid', gap: 14 }}>
            <div className="grid-2">
              <div className="card" style={{ marginBottom: 0 }}>
                <div style={{ fontSize: 12, color: 'var(--text-muted)' }}>PostgreSQL 18</div>
                <div style={{ fontWeight: 600 }}>{data.databaseStatus}</div>
              </div>
              <div className="card" style={{ marginBottom: 0 }}>
                <div style={{ fontSize: 12, color: 'var(--text-muted)' }}>Azure Blob / Azurite</div>
                <div style={{ fontWeight: 600 }}>{data.blobStorageStatus}</div>
              </div>
            </div>

            <div>
              <h4 style={{ margin: '4px 0 8px' }}>Scheduled jobs</h4>
              {data.jobs.length === 0 ? (
                <p style={{ color: 'var(--text-muted)', margin: 0 }}>No scheduled run recorded yet. Click Refresh now to run the first sync.</p>
              ) : (
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Job</th>
                      <th>Schedule</th>
                      <th>Status</th>
                      <th>Last completed</th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.jobs.map((j) => (
                      <tr key={j.id}>
                        <td>{j.jobKey}</td>
                        <td>{j.cronOrInterval}</td>
                        <td>{j.lastStatus ?? 'Pending'}</td>
                        <td className="mono">{j.lastCompletedAt ? new Date(j.lastCompletedAt).toLocaleString() : 'Never'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </div>

            <div>
              <h4 style={{ margin: '4px 0 8px' }}>Recent runs</h4>
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Provider</th>
                    <th>Status</th>
                    <th>Upserted</th>
                    <th>Started</th>
                  </tr>
                </thead>
                <tbody>
                  {data.recentRuns.map((r) => (
                    <tr key={r.id}>
                      <td>{r.providerName}</td>
                      <td>{r.status}</td>
                      <td className="mono">{r.recordsUpserted}</td>
                      <td className="mono">{new Date(r.startedAt).toLocaleString()}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
