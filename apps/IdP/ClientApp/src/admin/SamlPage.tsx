import { useState } from 'react';
import { Alert, Badge, Button, Card, Code, ConfirmDialog, CopyButton, PageHeader, Table, formatDate } from '../components/ui';
import { useAdmin, useBusy, useLoad } from './hooks';
import { BusyAlerts, Loader } from './shared';
import { SamlServerDetails } from './ClientSamlTabs';
import type { SamlServerModel } from './types';

type Certificate = SamlServerModel['certificates'][number];

/** What this server is for the applications of SAML, and the certificate that signs for them. */
export function SamlPage() {
  const { api } = useAdmin();
  const state = useLoad(() => api.get<SamlServerModel>('/api/admin/saml'), [api]);
  const action = useBusy();
  const [activating, setActivating] = useState<Certificate | null>(null);
  const [deleting, setDeleting] = useState<Certificate | null>(null);

  const run = async (call: () => Promise<unknown>, message: string) => {
    const ok = await action.run(() => call().then(() => true), message);
    setActivating(null);
    setDeleting(null);
    if (ok) state.reload();
  };

  return (
    <>
      <PageHeader title="SAML" description="For the applications that do not know OpenID Connect. Each one is a client of the type SAML 2.0." />
      <Loader state={state}>
        {server => (
          <div className="space-y-6">
            {server.certificates[0]?.endsSoon && (
              <Alert kind="warning">The certificate that signs ends on {formatDate(server.certificates[0].expiresAt)}. Create the next one, give the applications time to read it, and then activate it.</Alert>
            )}
            <Card title="This server"><SamlServerDetails server={server} /></Card>
            <Card
              title="Certificates"
              description="Every application has a copy, so they never change on their own. To change it: create the next one, wait until the applications have it, activate it, and delete the old one."
              actions={<Button variant="secondary" loading={action.busy} onClick={() => void run(() => api.post('/api/admin/saml/certificates', {}), 'The next certificate is in the metadata. It does not sign yet.')}>Create the next one</Button>}
            >
              <BusyAlerts state={action} />
              <Table<Certificate>
                rows={server.certificates}
                keyOf={c => c.id}
                columns={[
                  { header: 'Certificate (SHA-256)', cell: c => <><Code className="break-all">{c.thumbprint.slice(0, 32)}…</Code><span className="mt-1 block text-xs text-slate-500">Created {formatDate(c.createdAt)}</span></> },
                  { header: 'State', cell: c => c.active ? <Badge tone="green">Signing</Badge> : c.next ? <Badge tone="indigo">Next</Badge> : <Badge>Old</Badge> },
                  { header: 'Ends', cell: c => <span className="inline-flex flex-wrap items-center gap-1.5">{formatDate(c.expiresAt)}{c.endsSoon && <Badge tone="amber">Soon</Badge>}</span> },
                  {
                    header: '',
                    className: 'text-right',
                    cell: c => (
                      <span className="inline-flex flex-wrap justify-end gap-2">
                        <CopyButton value={c.pem} label="Copy PEM" />
                        {!c.active && <Button variant="secondary" size="sm" onClick={() => { action.clear(); setActivating(c); }}>Activate</Button>}
                        {!c.active && <Button variant="danger" size="sm" onClick={() => { action.clear(); setDeleting(c); }}>Delete</Button>}
                      </span>
                    ),
                  },
                ]}
              />
            </Card>
          </div>
        )}
      </Loader>
      {activating && (
        <ConfirmDialog
          title="Activate the certificate"
          message="It signs from now on. The applications that do not have it yet refuse the sign-ins until they do. The current one stays in the metadata, and you can go back to it."
          confirmLabel="Activate"
          danger={false}
          busy={action.busy}
          onConfirm={() => void run(() => api.post(`/api/admin/saml/certificates/${encodeURIComponent(activating.id)}/activate`, {}), 'The certificate signs now.')}
          onCancel={() => setActivating(null)}
        />
      )}
      {deleting && (
        <ConfirmDialog
          title="Delete the certificate"
          message="It is not in the metadata any more, and its private key is lost. This cannot be undone."
          confirmLabel="Delete"
          busy={action.busy}
          onConfirm={() => void run(() => api.delete(`/api/admin/saml/certificates/${encodeURIComponent(deleting.id)}`), 'Certificate deleted.')}
          onCancel={() => setDeleting(null)}
        />
      )}
    </>
  );
}
