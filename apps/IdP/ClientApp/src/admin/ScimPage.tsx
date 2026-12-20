import { useState } from 'react';
import { Badge, Button, Card, Code, ConfirmDialog, CopyButton, Field, Modal, PageHeader, Table, formatDate } from '../components/ui';
import { useAdmin, useBusy, useLoad } from './hooks';
import { BusyAlerts, Dash, Errors, Loader, SecretRevealModal } from './shared';
import type { NewScimTokenResult, ScimSettings, ScimTokenModel } from './types';

/** SCIM provisioning: the endpoint for Entra ID, Okta and the like, and the bearer tokens they authenticate with. */
export function ScimPage() {
  const { api } = useAdmin();
  const settings = useLoad(() => api.get<ScimSettings>('/api/admin/scim'), [api]);
  const action = useBusy();
  const [creating, setCreating] = useState<{ name: string; expiresAt: string } | null>(null);
  const [created, setCreated] = useState<NewScimTokenResult | null>(null);
  const [revoking, setRevoking] = useState<ScimTokenModel | null>(null);

  const create = async () => {
    if (!creating) return;
    const result = await action.run(() => api.post<NewScimTokenResult>('/api/admin/scim/tokens', {
      name: creating.name.trim(),
      expiresAt: creating.expiresAt ? new Date(creating.expiresAt).toISOString() : null,
    }));
    if (result) {
      setCreating(null);
      setCreated(result);
      settings.reload();
    }
  };

  const revoke = async () => {
    if (!revoking) return;
    const ok = await action.run(() => api.delete(`/api/admin/scim/tokens/${revoking.id}`).then(() => true), 'Token revoked.');
    if (ok) { setRevoking(null); settings.reload(); }
  };

  return (
    <>
      <PageHeader
        title="SCIM provisioning"
        description="Provisioning systems (Microsoft Entra ID, Okta, ...) create, update and deactivate users and groups through the SCIM 2.0 API."
        actions={<Button onClick={() => { action.clear(); setCreating({ name: '', expiresAt: '' }); }}>New token</Button>}
      />
      <Loader state={settings}>
        {({ baseUrl, tokens }) => (
          <div className="space-y-6">
            <Card title="Endpoint" description="The tenant URL to give the provisioning system. Authentication is a bearer token from the list below.">
              <div className="flex flex-wrap items-center gap-2 text-sm">
                <Code className="min-w-0 break-all">{baseUrl}</Code>
                <CopyButton value={baseUrl} />
              </div>
              <p className="mt-3 text-xs text-slate-500">
                Supports <Code>/Users</Code> and <Code>/Groups</Code> with filters, paging, sorting and PATCH, the enterprise user extension, and discovery at <Code>/ServiceProviderConfig</Code>, <Code>/ResourceTypes</Code> and <Code>/Schemas</Code>.
                A user's <Code>externalId</Code>, <Code>title</Code>, <Code>department</Code> and the other free attributes become claims under their own name.
              </p>
            </Card>
            <Card title="Tokens" description="A token is shown once, when it is created. Revoking it stops the provisioning system at once.">
              <BusyAlerts state={action} />
              <Table<ScimTokenModel>
                rows={tokens}
                keyOf={t => t.id}
                empty="No tokens. Create one and paste it in the provisioning system."
                columns={[
                  { header: 'Name', cell: t => <span className="font-medium text-slate-800">{t.name}</span> },
                  { header: 'Created', cell: t => <>{formatDate(t.createdAt)}{t.createdBy && <span className="block text-xs text-slate-500">by {t.createdBy}</span>}</> },
                  { header: 'Expires', cell: t => t.expiresAt ? <span className="flex items-center gap-2">{formatDate(t.expiresAt)}{t.expired && <Badge tone="red">Expired</Badge>}</span> : <Badge tone="slate">Never</Badge> },
                  { header: 'Last used', cell: t => t.lastUsedAt ? formatDate(t.lastUsedAt) : <Dash /> },
                  { header: '', className: 'text-right', cell: t => <Button variant="danger" size="sm" onClick={() => setRevoking(t)}>Revoke</Button> },
                ]}
              />
            </Card>
          </div>
        )}
      </Loader>

      {creating && (
        <Modal title="New SCIM token" onClose={() => setCreating(null)} footer={<><Button variant="secondary" onClick={() => setCreating(null)}>Cancel</Button><Button onClick={create} loading={action.busy} disabled={!creating.name.trim()}>Create</Button></>}>
          <Errors messages={action.error} />
          <form onSubmit={e => { e.preventDefault(); void create(); }} className="space-y-4">
            <Field id="scim-token-name" label="Name" value={creating.name} onChange={e => setCreating({ ...creating, name: e.target.value })} placeholder="Entra ID production" required maxLength={100} autoFocus />
            <Field id="scim-token-expires" label="Expiration" type="datetime-local" value={creating.expiresAt} onChange={e => setCreating({ ...creating, expiresAt: e.target.value })} hint="Leave empty for a token that never expires. Most provisioning systems have no way to rotate it on their own." />
          </form>
        </Modal>
      )}
      {created && (
        <SecretRevealModal title={`Token ${created.token.name}`} value={created.value} onClose={() => setCreated(null)}>
          <p className="text-sm text-slate-600">Paste it as the secret token of the provisioning system, with the endpoint URL above.</p>
        </SecretRevealModal>
      )}
      {revoking && (
        <ConfirmDialog
          title="Revoke token"
          message={<>Revoke <strong>{revoking.name}</strong>? The provisioning system using it stops working until it gets a new one.</>}
          confirmLabel="Revoke"
          busy={action.busy}
          onConfirm={revoke}
          onCancel={() => setRevoking(null)}
        />
      )}
    </>
  );
}
