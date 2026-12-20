import { useState } from 'react';
import { Badge, Button, Card, Code, ConfirmDialog, CopyButton, Muted, PageHeader, Table, formatDate } from '../components/ui';
import { useAdmin, useBusy, useLoad } from './hooks';
import { BusyAlerts, Loader, isPostQuantum } from './shared';
import type { KeysModel } from './types';

type Key = KeysModel['keys'][number];

function StateBadge({ state }: { state: Key['state'] }) {
  if (state === 'signing') return <Badge tone="green">Signing</Badge>;
  if (state === 'next') return <Badge tone="indigo">Next</Badge>;
  if (state === 'retired') return <Badge>Retired</Badge>;
  return <Badge tone="amber">Not readable</Badge>;
}

function schedule(key: Key): string {
  if (key.state === 'next') return `Signs from ${formatDate(key.signingFrom)}`;
  if (key.state === 'signing') return `Signs until ${formatDate(key.signingUntil)}`;
  if (key.state === 'retired') return `Published until ${formatDate(key.publishedUntil)}`;
  return 'Protected with a key this server does not have.';
}

export function KeysPage() {
  const { api } = useAdmin();
  const state = useLoad(() => api.get<KeysModel>('/api/admin/keys'), [api]);
  const action = useBusy();
  const [rotating, setRotating] = useState<string | null>(null);
  const [revoking, setRevoking] = useState<Key | null>(null);

  const rotate = async () => {
    if (!rotating) return;
    const ok = await action.run(() => api.post('/api/admin/keys/rotate', { algorithm: rotating }).then(() => true), `Another ${rotating} key signs in a minute.`);
    setRotating(null);
    if (ok) state.reload();
  };

  const revoke = async () => {
    if (!revoking) return;
    const ok = await action.run(() => api.delete(`/api/admin/keys/${encodeURIComponent(revoking.id)}`).then(() => true), `Key ${revoking.id} revoked.`);
    setRevoking(null);
    if (ok) state.reload();
  };

  return (
    <>
      <PageHeader title="Signing keys" description="The keys of automatic key management. Their public parts are published at the JWKS endpoint." />
      <Loader state={state}>
        {({ jwksUri, signingAlgorithms, supportedAlgorithms, keys }) => (
          <div className="space-y-6">
            <Card title="JWKS">
              <div className="flex flex-wrap items-center gap-2 text-sm">
                <a href={jwksUri} target="_blank" rel="noreferrer" className="min-w-0 break-all font-medium text-indigo-600 hover:text-indigo-500">{jwksUri}</a>
                <CopyButton value={jwksUri} />
              </div>
            </Card>
            <Card title="Algorithms" description="A client or an API resource can ask for any of them; the rest get the default.">
              <ul className="flex flex-wrap gap-3 text-sm">
                {signingAlgorithms.map((a, i) => (
                  <li key={a} className="flex items-center gap-1.5">
                    <Badge tone="indigo">{a}</Badge>
                    {i === 0 && <span className="text-slate-500">default</span>}
                    {isPostQuantum(a) && <Badge tone="green">Post-quantum</Badge>}
                    <Button variant="secondary" size="sm" onClick={() => { action.clear(); setRotating(a); }}>Rotate {a}</Button>
                  </li>
                ))}
              </ul>
              {!signingAlgorithms.some(isPostQuantum) && (
                <Muted className="mt-3">
                  {supportedAlgorithms.some(isPostQuantum)
                    ? <>No token is signed against quantum computers. Add <Code>ML-DSA-65</Code> to the setting <Code>IdP:SigningAlgorithms</Code> to have a key for the clients and APIs that support it.</>
                    : 'The cryptographic library of this server has no post-quantum signatures (ML-DSA).'}
                </Muted>
              )}
            </Card>
            <Card title="Keys" description="Newest first. They change on their own: the next key is published before it signs, and the old one stays until its tokens have expired.">
              <BusyAlerts state={action} />
              <Table<Key>
                rows={keys}
                keyOf={k => k.id}
                empty="No keys yet. The first one is created on the first token."
                columns={[
                  { header: 'Key id', cell: k => (
                    <>
                      <Code>{k.id}</Code>
                      <span className="mt-1 flex flex-wrap items-center gap-1.5 text-xs text-slate-500">
                        Created {formatDate(k.created)}
                        {!k.dataProtected && <Badge tone="amber">Not encrypted at rest</Badge>}
                      </span>
                    </>
                  ) },
                  { header: 'Algorithm', cell: k => <span className="inline-flex flex-wrap gap-1.5 whitespace-nowrap"><Badge tone="indigo">{k.algorithm}</Badge>{isPostQuantum(k.algorithm) && <Badge tone="green">Post-quantum</Badge>}</span> },
                  { header: 'State', cell: k => <><StateBadge state={k.state} /><span className="mt-1 block text-xs text-slate-500">{schedule(k)}</span></> },
                  { header: '', className: 'text-right', cell: k => <Button variant="danger" size="sm" onClick={() => { action.clear(); setRevoking(k); }}>Revoke</Button> },
                ]}
              />
            </Card>
          </div>
        )}
      </Loader>
      {rotating && (
        <ConfirmDialog
          title={`Rotate the ${rotating} key`}
          message="Another key signs in a minute. The current one stays published, so the tokens it signed are still valid. If somebody else may have the key, revoke it instead."
          confirmLabel="Rotate"
          danger={false}
          onConfirm={rotate}
          onCancel={() => setRotating(null)}
          busy={action.busy}
        />
      )}
      {revoking && (
        <ConfirmDialog
          title="Revoke signing key"
          message={<>The key <Code>{revoking.id}</Code> is deleted, and the tokens it signed stop being valid: users may have to sign in to their applications again. Applications and APIs accept the key until they read the JWKS again, and the ones that have not read it since the next key was published refuse the new tokens until then. This cannot be undone.</>}
          confirmLabel="Revoke"
          onConfirm={revoke}
          onCancel={() => setRevoking(null)}
          busy={action.busy}
        />
      )}
    </>
  );
}
