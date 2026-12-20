import { Badge, Card, Code, CopyButton, Muted, PageHeader, Table, formatDate } from '../components/ui';
import { useAdmin, useLoad } from './hooks';
import { Loader, isPostQuantum } from './shared';
import type { KeysModel } from './types';

export function KeysPage() {
  const { api } = useAdmin();
  const state = useLoad(() => api.get<KeysModel>('/api/admin/keys'), [api]);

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
            <Card title="Keys" description="Newest first. The newest key of each algorithm signs; the older ones stay published until their retention ends.">
              <Table<KeysModel['keys'][number]>
                rows={keys}
                keyOf={k => k.id}
                empty="No keys yet. The first one is created on the first token."
                columns={[
                  { header: 'Key id', cell: k => <Code>{k.id}</Code> },
                  { header: 'Algorithm', cell: k => <span className="inline-flex flex-wrap gap-1.5 whitespace-nowrap"><Badge tone="indigo">{k.algorithm}</Badge>{isPostQuantum(k.algorithm) && <Badge tone="green">Post-quantum</Badge>}</span> },
                  { header: 'Created', cell: k => formatDate(k.created) },
                  { header: 'Protected at rest', cell: k => k.dataProtected ? <Badge tone="green">Yes</Badge> : <Badge tone="amber">No</Badge> },
                  { header: 'Version', cell: k => k.version },
                ]}
              />
            </Card>
          </div>
        )}
      </Loader>
    </>
  );
}
