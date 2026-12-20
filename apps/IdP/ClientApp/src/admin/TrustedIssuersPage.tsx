import { useState } from 'react';
import { Button, Card, Checkbox, Code, ConfirmDialog, Field, ListField, Modal, PageHeader, Select, Table, TextArea } from '../components/ui';
import { useAdmin, useBusy, useLoad } from './hooks';
import { AlgorithmsField, BusyAlerts, Dash, EnabledBadge, Errors, Loader } from './shared';
import type { IdentityProviderModel, TrustedIssuerModel } from './types';

const subjectTypes: Record<TrustedIssuerModel['subjectType'], string> = {
  subjectId: 'User id',
  userName: 'User name',
  externalLogin: 'External login',
};

function newIssuer(): TrustedIssuerModel {
  return { issuer: '', displayName: null, enabled: true, jwksUri: null, jsonWebKeySet: null, allowedSigningAlgorithms: [], allowedClients: [], allowedScopes: [], subjectType: 'subjectId', externalLoginProvider: null };
}

/** The issuers whose JWTs clients exchange for access tokens, with the JWT bearer grant. */
export function TrustedIssuersPage() {
  const { api } = useAdmin();
  const issuers = useLoad(() => api.get<TrustedIssuerModel[]>('/api/admin/trusted-issuers'), [api]);
  const action = useBusy();
  const [editing, setEditing] = useState<{ issuer: TrustedIssuerModel; isNew: boolean } | null>(null);
  const [deleting, setDeleting] = useState<TrustedIssuerModel | null>(null);

  const remove = async () => {
    if (!deleting) return;
    const ok = await action.run(() => api.delete(`/api/admin/trusted-issuers?issuer=${encodeURIComponent(deleting.issuer)}`).then(() => true), `${deleting.issuer} deleted.`);
    setDeleting(null);
    if (ok) issuers.reload();
  };

  return (
    <>
      <PageHeader
        title="Trusted issuers"
        description="Their JWTs are accepted as grants (JWT bearer, RFC 7523): a client gets access tokens for the user they name."
        actions={<Button onClick={() => { action.clear(); setEditing({ issuer: newIssuer(), isNew: true }); }}>New issuer</Button>}
      />
      <Card>
        <BusyAlerts state={action} />
        <Loader state={issuers}>
          {rows => (
            <Table<TrustedIssuerModel>
              rows={rows}
              keyOf={i => i.issuer}
              empty="No trusted issuers."
              columns={[
                { header: 'Issuer', cell: i => <>{i.displayName && <span className="block font-medium text-slate-800">{i.displayName}</span>}<Code>{i.issuer}</Code></> },
                { header: 'Subject', cell: i => subjectTypes[i.subjectType] },
                { header: 'Clients', cell: i => (i.allowedClients.length === 0 ? 'Any with the grant' : i.allowedClients.join(', ')) },
                { header: 'Scopes', cell: i => (i.allowedScopes.length === 0 ? <Dash /> : i.allowedScopes.join(' ')) },
                { header: 'Status', cell: i => <EnabledBadge enabled={i.enabled} /> },
                {
                  header: '',
                  className: 'text-right',
                  cell: i => (
                    <span className="inline-flex gap-2">
                      <Button variant="secondary" size="sm" onClick={() => { action.clear(); setEditing({ issuer: i, isNew: false }); }}>Edit</Button>
                      <Button variant="danger" size="sm" onClick={() => setDeleting(i)}>Delete</Button>
                    </span>
                  ),
                },
              ]}
            />
          )}
        </Loader>
      </Card>
      {editing && <IssuerModal issuer={editing.issuer} isNew={editing.isNew} onClose={() => setEditing(null)} onSaved={() => { setEditing(null); issuers.reload(); }} />}
      {deleting && (
        <ConfirmDialog
          title="Delete trusted issuer"
          message={<>Stop trusting <Code>{deleting.issuer}</Code>? Clients cannot use its JWTs any more.</>}
          confirmLabel="Delete"
          busy={action.busy}
          onConfirm={remove}
          onCancel={() => setDeleting(null)}
        />
      )}
    </>
  );
}

function IssuerModal({ issuer, isNew, onClose, onSaved }: { issuer: TrustedIssuerModel; isNew: boolean; onClose: () => void; onSaved: () => void }) {
  const { api } = useAdmin();
  const [form, setForm] = useState(issuer);
  const save = useBusy();
  const providers = useLoad(() => api.get<IdentityProviderModel[]>('/api/admin/identity-providers'), [api]);
  const patch = (p: Partial<TrustedIssuerModel>) => setForm(f => ({ ...f, ...p }));
  const text = (value: string) => (value.trim() === '' ? null : value);

  const submit = async () => {
    const ok = await save.run(() => api.put('/api/admin/trusted-issuers', { ...form, issuer: form.issuer.trim() }).then(() => true));
    if (ok) onSaved();
  };

  return (
    <Modal title={isNew ? 'New trusted issuer' : 'Edit trusted issuer'} onClose={onClose} footer={<><Button variant="secondary" onClick={onClose}>Cancel</Button><Button onClick={submit} loading={save.busy} disabled={form.issuer.trim() === ''}>{isNew ? 'Create' : 'Save'}</Button></>}>
      <Errors messages={save.error} />
      <form onSubmit={e => { e.preventDefault(); void submit(); }} className="max-h-[70vh] space-y-4 overflow-y-auto pr-1">
        <Field id="issuer-issuer" label="Issuer" value={form.issuer} onChange={e => patch({ issuer: e.target.value })} readOnly={!isNew} required spellCheck={false} autoFocus={isNew} hint={isNew ? 'The iss of its JWTs, exactly.' : 'The issuer cannot change.'} />
        <Field id="issuer-displayName" label="Display name" value={form.displayName ?? ''} onChange={e => patch({ displayName: text(e.target.value) })} />
        <Checkbox id="issuer-enabled" label="Enabled" checked={form.enabled} onChange={e => patch({ enabled: e.target.checked })} />
        <Field id="issuer-jwksUri" label="Key set URL" type="url" value={form.jwksUri ?? ''} onChange={e => patch({ jwksUri: text(e.target.value) })} hint="Its jwks_uri, over HTTPS." />
        <TextArea id="issuer-jwks" label="Key set" value={form.jsonWebKeySet ?? ''} onChange={e => patch({ jsonWebKeySet: text(e.target.value) })} hint="Or its JSON Web Key Set, which takes precedence over the URL." />
        <Select id="issuer-subjectType" label="The subject of its JWTs is" value={form.subjectType} onChange={e => patch({ subjectType: e.target.value as TrustedIssuerModel['subjectType'], externalLoginProvider: null })}>
          {Object.entries(subjectTypes).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
        </Select>
        {form.subjectType === 'externalLogin' && (
          <Loader state={providers}>
            {list => (
              <Select id="issuer-provider" label="Identity provider" value={form.externalLoginProvider ?? ''} onChange={e => patch({ externalLoginProvider: text(e.target.value) })}>
                <option value="">Pick one</option>
                {list.map(p => <option key={p.alias} value={p.alias}>{p.displayName}</option>)}
              </Select>
            )}
          </Loader>
        )}
        <ListField id="issuer-clients" label="Allowed clients" value={form.allowedClients} onChange={allowedClients => patch({ allowedClients })} hint="Client ids, one per line. Empty: any client with the JWT bearer grant type." />
        <ListField id="issuer-scopes" label="Allowed scopes" value={form.allowedScopes} onChange={allowedScopes => patch({ allowedScopes })} hint="One per line. Empty: those of the client." />
        <AlgorithmsField id="issuer-algs" of="supportedAlgorithms" label="Allowed signing algorithms" value={form.allowedSigningAlgorithms} onChange={allowedSigningAlgorithms => patch({ allowedSigningAlgorithms })} hint="None: any of them." />
      </form>
    </Modal>
  );
}
