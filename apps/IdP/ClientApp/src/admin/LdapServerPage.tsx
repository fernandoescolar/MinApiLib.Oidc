import { useState } from 'react';
import { Badge, Button, Card, Code, ConfirmDialog, CopyButton, Field, Modal, PageHeader, Table, formatDate } from '../components/ui';
import { useAdmin, useBusy, useLoad } from './hooks';
import { BusyAlerts, Dash, Errors, Loader, SecretRevealModal } from './shared';
import type { LdapAccountModel, LdapServerModel, NewLdapAccountResult } from './types';

/** The LDAP server: how to reach it, and the accounts of the applications that read it. */
export function LdapServerPage() {
  const { api } = useAdmin();
  const server = useLoad(() => api.get<LdapServerModel>('/api/admin/ldap'), [api]);
  const action = useBusy();
  const [creating, setCreating] = useState<{ name: string; expiresAt: string } | null>(null);
  const [created, setCreated] = useState<NewLdapAccountResult | null>(null);
  const [deleting, setDeleting] = useState<LdapAccountModel | null>(null);

  const create = async () => {
    if (!creating) return;
    const result = await action.run(() => api.post<NewLdapAccountResult>('/api/admin/ldap/accounts', {
      name: creating.name.trim(),
      expiresAt: creating.expiresAt ? new Date(creating.expiresAt).toISOString() : null,
    }));
    if (result) {
      setCreating(null);
      setCreated(result);
      server.reload();
    }
  };

  const remove = async () => {
    if (!deleting) return;
    const ok = await action.run(() => api.delete(`/api/admin/ldap/accounts/${encodeURIComponent(deleting.name)}`).then(() => true), 'Account deleted.');
    if (ok) { setDeleting(null); server.reload(); }
  };

  return (
    <>
      <PageHeader
        title="LDAP server"
        description="Applications that only speak LDAP read the users and groups of this server, and can change nothing."
        actions={<Button onClick={() => { action.clear(); setCreating({ name: '', expiresAt: '' }); }}>New account</Button>}
      />
      <Loader state={server}>
        {model => (
          <div className="space-y-6">
            <Card title="Connection" description="These settings come from the configuration of the server.">
              {model.enabled ? (
                <dl className="grid gap-x-6 gap-y-3 text-sm sm:grid-cols-[auto_1fr]">
                  <dt className="text-slate-500">Ports</dt>
                  <dd className="flex flex-wrap gap-2">
                    {model.tlsPort != null && <Badge tone="green">{model.tlsPort} LDAPS</Badge>}
                    {model.port != null && <Badge tone={model.startTls ? 'green' : 'red'}>{model.port} {model.startTls ? 'StartTLS' : 'without TLS'}</Badge>}
                    {model.startTls && model.passwordsInClear && <Badge tone="red">Accepts passwords without TLS</Badge>}
                  </dd>
                  <dt className="text-slate-500">Base</dt>
                  <dd className="flex flex-wrap items-center gap-2"><Code className="min-w-0 break-all">{model.baseDn}</Code><CopyButton value={model.baseDn} /></dd>
                  <dt className="text-slate-500">Users</dt>
                  <dd><Code className="break-all">{`uid=<user name>,ou=users,${model.baseDn}`}</Code></dd>
                  <dt className="text-slate-500">Groups</dt>
                  <dd><Code className="break-all">{`cn=<group>,ou=groups,${model.baseDn}`}</Code></dd>
                  <dt className="text-slate-500">User passwords</dt>
                  <dd className="text-slate-700">{model.usersCanBind ? 'Applications can check them, except those of users with a second factor.' : 'Applications cannot check them.'}</dd>
                </dl>
              ) : (
                <p className="text-sm text-slate-600">
                  The LDAP server is off. Set <Code>IdP:Ldap:Enabled</Code>, <Code>IdP:Ldap:BaseDn</Code> and <Code>IdP:Ldap:Certificate:Path</Code>, then restart.
                </p>
              )}
            </Card>
            <Card title="Accounts" description="Each application binds with its own account and reads every enabled user and group. The password is shown once, when the account is created.">
              <BusyAlerts state={action} />
              <Table<LdapAccountModel>
                rows={model.accounts}
                keyOf={a => a.name}
                empty="No accounts. Create one for each application."
                columns={[
                  { header: 'Name', cell: a => <><span className="font-medium text-slate-800">{a.name}</span><span className="block break-all text-xs text-slate-500">{a.dn}</span></> },
                  { header: 'Created', cell: a => <>{formatDate(a.createdAt)}{a.createdBy && <span className="block text-xs text-slate-500">by {a.createdBy}</span>}</> },
                  { header: 'Expires', cell: a => a.expiresAt ? <span className="flex items-center gap-2">{formatDate(a.expiresAt)}{a.expired && <Badge tone="red">Expired</Badge>}</span> : <Badge tone="slate">Never</Badge> },
                  { header: 'Last used', cell: a => a.lastUsedAt ? formatDate(a.lastUsedAt) : <Dash /> },
                  { header: '', className: 'text-right', cell: a => <Button variant="danger" size="sm" onClick={() => setDeleting(a)}>Delete</Button> },
                ]}
              />
            </Card>
          </div>
        )}
      </Loader>

      {creating && (
        <Modal title="New LDAP account" onClose={() => setCreating(null)} footer={<><Button variant="secondary" onClick={() => setCreating(null)}>Cancel</Button><Button onClick={create} loading={action.busy} disabled={!creating.name.trim()}>Create</Button></>}>
          <Errors messages={action.error} />
          <form onSubmit={e => { e.preventDefault(); void create(); }} className="space-y-4">
            <Field id="ldap-account-name" label="Name" value={creating.name} onChange={e => setCreating({ ...creating, name: e.target.value.toLowerCase() })} placeholder="wiki" hint="Lower-case letters, digits, '.', '-' and '_'." required maxLength={64} autoFocus />
            <Field id="ldap-account-expires" label="Expiration" type="datetime-local" value={creating.expiresAt} onChange={e => setCreating({ ...creating, expiresAt: e.target.value })} hint="Leave empty for an account that never expires." />
          </form>
        </Modal>
      )}
      {created && (
        <SecretRevealModal title={`Password of ${created.account.name}`} value={created.password} onClose={() => setCreated(null)}>
          <p className="text-sm text-slate-600">The application binds with this password as:</p>
          <p className="mt-2 flex items-center gap-2"><Code className="min-w-0 break-all">{created.account.dn}</Code><CopyButton value={created.account.dn} /></p>
        </SecretRevealModal>
      )}
      {deleting && (
        <ConfirmDialog
          title="Delete account"
          message={<>Delete <strong>{deleting.name}</strong>? The application that uses it can no longer read the users.</>}
          confirmLabel="Delete"
          busy={action.busy}
          onConfirm={remove}
          onCancel={() => setDeleting(null)}
        />
      )}
    </>
  );
}
