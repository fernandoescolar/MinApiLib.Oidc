import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { Alert, Badge, Button, Card, Code, ConfirmDialog, DescriptionList, Field, Muted, PageHeader, Select, Table, TextArea, Toggle, formatDate } from '../components/ui';
import { useAdmin, useBusy, useLoad } from './hooks';
import { BusyAlerts, Dash, EnabledBadge, KeyValueEditor, Loader } from './shared';
import type { DirectoryModel, DirectorySecurity, DirectorySettings, DirectorySync, DirectoryTest, GroupModel } from './types';

const path = (alias: string) => `/api/admin/directories/${encodeURIComponent(alias)}`;

/** The LDAP servers whose users sign in with their password there. */
export function DirectoriesPage() {
  const { api } = useAdmin();
  const navigate = useNavigate();
  const directories = useLoad(() => api.get<DirectoryModel[]>('/api/admin/directories'), [api]);

  return (
    <>
      <PageHeader title="LDAP directories" description="Active Directory, OpenLDAP and others: their users sign in here with the password they have there." actions={<Button onClick={() => navigate('/directories/new')}>New directory</Button>} />
      <Card>
        <Loader state={directories}>
          {list => (
            <Table<DirectoryModel>
              rows={list}
              keyOf={d => d.alias}
              onRowClick={d => navigate(`/directories/${encodeURIComponent(d.alias)}`)}
              empty="No directories."
              columns={[
                { header: 'Directory', cell: d => <><span className="font-medium text-slate-800">{d.displayName}</span><span className="block"><Code>{d.alias}</Code></span></> },
                { header: 'Server', className: 'max-w-xs', cell: d => <span className="break-all">{d.host}{d.port > 0 && `:${d.port}`}</span> },
                { header: 'Status', cell: d => <span className="flex flex-wrap gap-1"><EnabledBadge enabled={d.enabled} />{d.security === 'none' && <Badge tone="amber">Not encrypted</Badge>}</span> },
                { header: 'Users', cell: d => d.users },
                { header: 'Last synchronization', cell: d => d.lastSync ? <>{formatDate(d.lastSync.startedAt)} {d.lastSync.error && <Badge tone="red">Failed</Badge>}</> : <Dash /> },
              ]}
            />
          )}
        </Loader>
      </Card>
    </>
  );
}

const openLdap: Partial<DirectorySettings> = { userFilter: '(objectClass=inetOrgPerson)', idAttribute: 'entryUUID', userNameAttribute: 'uid' };
const activeDirectory: Partial<DirectorySettings> = {
  userFilter: '(&(objectCategory=person)(objectClass=user)(!(userAccountControl:1.2.840.113556.1.4.803:=2)))',
  idAttribute: 'objectGUID',
  userNameAttribute: 'sAMAccountName',
};

function newDirectory(): DirectorySettings {
  return {
    alias: '', displayName: '', enabled: true, order: 0, host: '', port: 0, security: 'ldaps', trustedCertificates: null, bindDn: null, baseDn: '',
    userFilter: openLdap.userFilter!, idAttribute: openLdap.idAttribute!, userNameAttribute: openLdap.userNameAttribute!,
    emailAttribute: 'mail', firstNameAttribute: 'givenName', lastNameAttribute: 'sn', phoneNumberAttribute: 'telephoneNumber',
    trustEmail: true, attributes: {}, groups: [], syncIntervalMinutes: 60,
  };
}

/** /directories/new and /directories/:alias. */
export function DirectoryEditPage() {
  const { api } = useAdmin();
  const { alias } = useParams();
  const loaded = useLoad(() => (alias === undefined ? Promise.resolve(null) : api.get<DirectoryModel>(path(alias))), [api, alias]);
  const groups = useLoad(() => api.get<GroupModel[]>('/api/admin/groups'), [api]);

  return (
    <Loader state={groups}>
      {list => alias === undefined
        ? <DirectoryForm key="new" directory={null} groups={list} onSaved={() => undefined} />
        : <Loader state={loaded}>{directory => <DirectoryForm key={alias} directory={directory} groups={list} onSaved={loaded.setData} />}</Loader>}
    </Loader>
  );
}

function DirectoryForm({ directory, groups, onSaved }: { directory: DirectoryModel | null; groups: GroupModel[]; onSaved: (directory: DirectoryModel) => void }) {
  const { api } = useAdmin();
  const navigate = useNavigate();
  const isNew = directory === null;
  const [form, setForm] = useState<DirectorySettings>(() => directory ?? newDirectory());
  const [bindPassword, setBindPassword] = useState('');
  const [deleting, setDeleting] = useState(false);
  const save = useBusy();
  const patch = (p: Partial<DirectorySettings>) => setForm(f => ({ ...f, ...p }));
  const aliasValid = /^[A-Za-z0-9_-]+$/.test(form.alias);
  const valid = aliasValid && form.displayName.trim() !== '' && form.host.trim() !== '' && form.baseDn.trim() !== '';

  const submit = async () => {
    // An empty text clears a setting; null would keep it.
    const optional = (value: string | null) => value ?? '';
    const body = {
      ...form,
      bindPassword,
      trustedCertificates: optional(form.trustedCertificates),
      bindDn: optional(form.bindDn),
      emailAttribute: optional(form.emailAttribute),
      firstNameAttribute: optional(form.firstNameAttribute),
      lastNameAttribute: optional(form.lastNameAttribute),
      phoneNumberAttribute: optional(form.phoneNumberAttribute),
    };
    if (isNew) {
      const created = await save.run(() => api.post<DirectoryModel>('/api/admin/directories', body));
      if (created) navigate(`/directories/${encodeURIComponent(created.alias)}`, { replace: true });
    } else {
      const saved = await save.run(() => api.put<DirectoryModel>(path(directory.alias), body), 'Directory saved.');
      if (saved) { onSaved(saved); setForm(saved); setBindPassword(''); }
    }
  };

  const remove = async () => {
    if (!directory) return;
    const ok = await save.run(() => api.delete(path(directory.alias)).then(() => true));
    setDeleting(false);
    if (ok) navigate('/directories');
  };

  return (
    <>
      <PageHeader
        title={isNew ? 'New LDAP directory' : directory.displayName}
        description={isNew ? 'Users are copied here the first time they sign in. Their passwords are not.' : <span className="flex flex-wrap items-center gap-2"><Code>{directory.alias}</Code><EnabledBadge enabled={directory.enabled} /><span>{directory.users} user{directory.users === 1 ? '' : 's'}</span></span>}
        actions={
          <>
            <Button variant="secondary" onClick={() => navigate('/directories')}>Back</Button>
            {!isNew && <Button variant="danger" onClick={() => setDeleting(true)}>Delete</Button>}
          </>
        }
      />
      <div className="space-y-6">
        <form onSubmit={e => { e.preventDefault(); void submit(); }} className="space-y-6">
          <Card title="Server">
            <BusyAlerts state={save} />
            <Toggle label="Enabled" checked={form.enabled} onChange={enabled => patch({ enabled })} />
            <div className="grid gap-4 sm:grid-cols-2">
              <Field id="dir-alias" label="Alias" value={form.alias} onChange={e => patch({ alias: e.target.value })} readOnly={!isNew} required spellCheck={false} hint={isNew ? 'Letters, digits, - and _.' : 'The alias cannot change.'} error={form.alias && !aliasValid ? 'Only letters, digits, - and _.' : undefined} autoFocus={isNew} />
              <Field id="dir-displayName" label="Display name" value={form.displayName} onChange={e => patch({ displayName: e.target.value })} required />
              <Field id="dir-host" label="Host" value={form.host} onChange={e => patch({ host: e.target.value })} required spellCheck={false} placeholder="ldap.example.com" />
              <Field id="dir-port" label="Port" type="number" min={0} max={65535} value={form.port} onChange={e => patch({ port: Number(e.target.value) || 0 })} hint="0 is the usual one: 636 with LDAPS, 389 otherwise." />
            </div>
            <Select id="dir-security" label="Security" value={form.security} onChange={e => patch({ security: e.target.value as DirectorySecurity })}>
              <option value="ldaps">LDAPS: TLS from the start</option>
              <option value="startTls">StartTLS: changes to TLS before anything is sent</option>
              <option value="none">None</option>
            </Select>
            {form.security === 'none' && <Alert kind="warning">The passwords of the users travel in clear to the directory. Only for a trusted network.</Alert>}
            {form.security !== 'none' && (
              <TextArea id="dir-certificates" label="Trusted certificates (PEM)" rows={4} value={form.trustedCertificates ?? ''} onChange={e => patch({ trustedCertificates: e.target.value })} spellCheck={false} className="font-mono" hint="Only for a server with a certificate of a private authority." />
            )}
            <div className="grid gap-4 sm:grid-cols-2">
              <Field id="dir-bindDn" label="Service account (DN)" value={form.bindDn ?? ''} onChange={e => patch({ bindDn: e.target.value })} spellCheck={false} autoComplete="off" placeholder="cn=idp,ou=services,dc=example,dc=com" hint="It searches the users. Empty to search without authenticating." />
              <Field id="dir-bindPassword" label="Its password" type="password" value={bindPassword} onChange={e => setBindPassword(e.target.value)} autoComplete="new-password" hint={directory?.hasBindPassword ? 'Stored. Leave empty to keep it.' : undefined} />
            </div>
          </Card>

          <Card title="Users" actions={isNew && (
            <>
              <Button type="button" variant="secondary" size="sm" onClick={() => patch(openLdap)}>OpenLDAP</Button>
              <Button type="button" variant="secondary" size="sm" onClick={() => patch(activeDirectory)}>Active Directory</Button>
            </>
          )}>
            <Field id="dir-baseDn" label="Base (DN)" value={form.baseDn} onChange={e => patch({ baseDn: e.target.value })} required spellCheck={false} placeholder="ou=people,dc=example,dc=com" />
            <Field id="dir-userFilter" label="Filter" value={form.userFilter} onChange={e => patch({ userFilter: e.target.value })} required spellCheck={false} hint="Only the entries that match can sign in." />
            <div className="grid gap-4 sm:grid-cols-2">
              <Field id="dir-idAttribute" label="Identifier" value={form.idAttribute} onChange={e => patch({ idAttribute: e.target.value })} required spellCheck={false} hint="An attribute that never changes. Changing it here disconnects the users that already signed in." />
              <Field id="dir-userNameAttribute" label="User name" value={form.userNameAttribute} onChange={e => patch({ userNameAttribute: e.target.value })} required spellCheck={false} />
              <Field id="dir-emailAttribute" label="E-mail" value={form.emailAttribute ?? ''} onChange={e => patch({ emailAttribute: e.target.value })} spellCheck={false} hint="Users can also sign in with it." />
              <Field id="dir-phoneNumberAttribute" label="Phone number" value={form.phoneNumberAttribute ?? ''} onChange={e => patch({ phoneNumberAttribute: e.target.value })} spellCheck={false} />
              <Field id="dir-firstNameAttribute" label="First name" value={form.firstNameAttribute ?? ''} onChange={e => patch({ firstNameAttribute: e.target.value })} spellCheck={false} />
              <Field id="dir-lastNameAttribute" label="Last name" value={form.lastNameAttribute ?? ''} onChange={e => patch({ lastNameAttribute: e.target.value })} spellCheck={false} />
            </div>
            <Toggle label="The e-mails are verified" checked={form.trustEmail} onChange={trustEmail => patch({ trustEmail })} />
            <KeyValueEditor label="Other attributes" value={form.attributes} onChange={attributes => patch({ attributes })} keyLabel="Attribute here" valueLabel="Attribute in the directory" />
          </Card>

          <Card title="Groups" description="Members of a group of the directory are in a group here, and get its roles.">
            <GroupsEditor value={form.groups} groups={groups} onChange={value => patch({ groups: value })} />
          </Card>

          <Card title="Synchronization" description="Compares the users that have signed in with the directory, and disables the ones that are gone.">
            <Field id="dir-sync" label="Every (minutes)" type="number" min={0} max={10080} value={form.syncIntervalMinutes} onChange={e => patch({ syncIntervalMinutes: Number(e.target.value) || 0 })} hint="0 for never." className="sm:w-40" />
            <Field id="dir-order" label="Order" type="number" value={form.order} onChange={e => patch({ order: Number(e.target.value) || 0 })} hint="With several directories, the lower one is asked first." className="sm:w-40" />
          </Card>

          <div className="flex justify-end">
            <Button type="submit" loading={save.busy} disabled={!valid}>{isNew ? 'Create directory' : 'Save changes'}</Button>
          </div>
        </form>

        {directory && <CheckSection directory={directory} onSync={lastSync => onSaved({ ...directory, lastSync })} />}
      </div>

      {deleting && directory && (
        <ConfirmDialog
          title="Delete directory"
          message={<>Delete <strong>{directory.displayName}</strong>? {directory.users > 0 ? <>Its {directory.users} user{directory.users === 1 ? '' : 's'} stay here, but cannot sign in with a password until you set one for them.</> : 'It has no users here.'}</>}
          confirmLabel="Delete"
          busy={save.busy}
          onConfirm={remove}
          onCancel={() => setDeleting(false)}
        />
      )}
    </>
  );
}

function GroupsEditor({ value, groups, onChange }: { value: DirectorySettings['groups']; groups: GroupModel[]; onChange: (value: DirectorySettings['groups']) => void }) {
  const [dn, setDn] = useState('');
  const [groupId, setGroupId] = useState('');
  if (groups.length === 0 && value.length === 0) return <Muted>There are no groups here yet. Create one first.</Muted>;

  const add = () => {
    onChange([...value, { dn: dn.trim(), groupId }]);
    setDn('');
    setGroupId('');
  };

  return (
    <div className="space-y-3">
      {value.map((g, i) => (
        <div key={`${g.dn}:${g.groupId}`} className="flex flex-wrap items-center gap-2 text-sm">
          <Code className="break-all">{g.dn}</Code> → <span className="font-medium">{groups.find(x => x.id === g.groupId)?.name ?? g.groupId}</span>
          <Button type="button" variant="ghost" size="sm" onClick={() => onChange(value.filter((_, j) => j !== i))} aria-label={`Remove ${g.dn}`}>Remove</Button>
        </div>
      ))}
      <div className="grid gap-2 sm:grid-cols-[2fr_1fr_auto] sm:items-end">
        <Field id="dir-group-dn" label="Group in the directory (DN)" value={dn} onChange={e => setDn(e.target.value)} spellCheck={false} placeholder="cn=admins,ou=groups,dc=example,dc=com" />
        <Select id="dir-group-id" label="Group here" value={groupId} onChange={e => setGroupId(e.target.value)}>
          <option value="">Pick one</option>
          {groups.map(g => <option key={g.id} value={g.id}>{g.name}</option>)}
        </Select>
        <Button type="button" variant="secondary" onClick={add} disabled={!dn.trim() || !groupId}>Add</Button>
      </div>
    </div>
  );
}

function CheckSection({ directory, onSync }: { directory: DirectoryModel; onSync: (sync: DirectorySync) => void }) {
  const { api } = useAdmin();
  const test = useBusy();
  const sync = useBusy();
  const [userName, setUserName] = useState('');
  const [result, setResult] = useState<DirectoryTest | null>(null);

  const runTest = async () => {
    setResult(null);
    setResult(await test.run(() => api.post<DirectoryTest>(`${path(directory.alias)}/actions/test`, { userName })) ?? null);
  };
  const runSync = async () => {
    const done = await sync.run(() => api.post<DirectorySync>(`${path(directory.alias)}/actions/sync`));
    if (done) onSync(done);
  };

  return (
    <Card title="Check" description="With the settings as they are saved.">
      <BusyAlerts state={test} />
      <form onSubmit={e => { e.preventDefault(); void runTest(); }} className="flex flex-wrap items-end gap-2">
        <Field id="dir-test-user" label="User name" value={userName} onChange={e => setUserName(e.target.value)} spellCheck={false} autoComplete="off" placeholder="Optional" />
        <Button type="submit" variant="secondary" loading={test.busy}>Test</Button>
        <Button type="button" variant="secondary" loading={sync.busy} onClick={() => void runSync()}>Synchronize now</Button>
      </form>
      {result && (result.error ? <Alert kind="error">{result.error}</Alert> : <Alert kind="success">{result.user ? 'The user can sign in.' : 'The directory answers, and has users.'}</Alert>)}
      {result?.user && (
        <DescriptionList items={[
          { label: 'DN', value: <Code className="break-all">{result.user.dn}</Code> },
          { label: 'Identifier', value: result.user.id ?? <Dash /> },
          { label: 'User name', value: result.user.userName },
          { label: 'E-mail', value: result.user.email ?? <Dash /> },
          { label: 'Name', value: [result.user.firstName, result.user.lastName].filter(Boolean).join(' ') || <Dash /> },
          { label: 'Phone number', value: result.user.phoneNumber ?? <Dash /> },
          { label: 'Other attributes', value: Object.entries(result.user.attributes).map(([k, v]) => `${k}: ${v}`).join(', ') || <Dash /> },
          { label: 'Groups', value: result.user.groups.join(', ') || <Dash /> },
        ]} />
      )}
      <BusyAlerts state={sync} />
      {directory.lastSync && (
        <Muted>
          Last synchronization: {formatDate(directory.lastSync.startedAt)}, {directory.lastSync.updated} updated, {directory.lastSync.disabled} disabled.
        </Muted>
      )}
      {directory.lastSync?.error && <Alert kind="error">{directory.lastSync.error}</Alert>}
    </Card>
  );
}
