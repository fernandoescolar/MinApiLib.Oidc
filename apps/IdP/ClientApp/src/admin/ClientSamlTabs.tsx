import { useState, type ChangeEvent } from 'react';
import { Button, Code, CopyButton, DescriptionList, Field, ListField, Modal, Muted, Select, TextArea, Toggle } from '../components/ui';
import { useAdmin, useBusy, useLoad } from './hooks';
import { Errors, Loader } from './shared';
import { Section } from './ClientFormTabs';
import type { SamlAttribute, SamlModel, SamlServerModel } from './types';

interface SamlTabProps {
  saml: SamlModel;
  onChange: (saml: SamlModel) => void;
}

const text = (value: string) => (value.trim() === '' ? null : value);

/** The addresses keep the index they had: the application may ask for one by its index. */
function withUrls(current: SamlModel['consumerServices'], urls: string[]): SamlModel['consumerServices'] {
  const used = new Set(current.filter(s => urls.includes(s.url)).map(s => s.index));
  const next = () => { let i = 0; while (used.has(i)) i++; used.add(i); return i; };
  return urls.map(url => current.find(s => s.url === url) ?? { url, index: next() });
}

export function SamlApplicationTab({ saml, onChange, clientId }: SamlTabProps & { clientId: string | null }) {
  const [importing, setImporting] = useState(false);
  const patch = (p: Partial<SamlModel>) => onChange({ ...saml, ...p });

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-slate-200 bg-slate-50 p-4">
        <Muted>Most applications give a metadata file with everything that this page and the next one ask for.</Muted>
        <Button type="button" variant="secondary" onClick={() => setImporting(true)}>Import metadata</Button>
      </div>
      <Section title="Application">
        <Field id="entityId" label="Entity ID" value={saml.entityId} onChange={e => patch({ entityId: e.target.value })} required spellCheck={false} hint="The identifier of the application, exactly as it sends it. Some call it audience." />
        <ListField id="consumerServices" label="Assertion consumer service URLs (ACS)" value={saml.consumerServices.map(s => s.url)} onChange={urls => patch({ consumerServices: withUrls(saml.consumerServices, urls) })} hint="Where users go back with the assertion. One per line; the first one is the default." placeholder="https://app.example.com/saml/acs" />
      </Section>
      <Section title="Sign-in from this server">
        <Toggle label="Allow a sign-in that starts here" hint="Without a request of the application, it cannot know who started the sign-in. Allow it only if the application needs it." checked={saml.allowIdPInitiated} onChange={allowIdPInitiated => patch({ allowIdPInitiated })} />
        {saml.allowIdPInitiated && (
          <>
            <Field id="defaultRelayState" label="Relay state" value={saml.defaultRelayState ?? ''} onChange={e => patch({ defaultRelayState: text(e.target.value) })} spellCheck={false} hint="What the application gets with the assertion; usually the page to open. Optional." />
            {clientId && <StartAddress clientId={clientId} />}
          </>
        )}
      </Section>
      <Section title="Single logout">
        <Field id="logoutUrl" label="Logout URL" type="url" value={saml.logoutUrl ?? ''} onChange={e => patch({ logoutUrl: text(e.target.value) })} hint="Where the application closes its session when the user signs out. Empty: it does not take part in the logout." />
        {saml.logoutUrl && (
          <div className="grid gap-4 sm:grid-cols-2">
            <Field id="logoutResponseUrl" label="URL for the logout answers" type="url" value={saml.logoutResponseUrl ?? ''} onChange={e => patch({ logoutResponseUrl: text(e.target.value) })} hint="Empty: the same one." />
            <Select id="logoutBinding" label="Binding" value={saml.logoutBinding} onChange={e => patch({ logoutBinding: e.target.value as SamlModel['logoutBinding'] })}>
              <option value="redirect">HTTP-Redirect</option>
              <option value="post">HTTP-POST</option>
            </Select>
          </div>
        )}
      </Section>
      {importing && <ImportModal onClose={() => setImporting(false)} onImported={imported => { onChange({ ...imported, attributes: saml.attributes, allowIdPInitiated: saml.allowIdPInitiated, defaultRelayState: saml.defaultRelayState }); setImporting(false); }} />}
    </div>
  );
}

function StartAddress({ clientId }: { clientId: string }) {
  const { api } = useAdmin();
  const server = useLoad(() => api.get<SamlServerModel>('/api/admin/saml'), [api]);
  return (
    <Loader state={server}>
      {({ startUrl }) => {
        const url = `${startUrl}/${encodeURIComponent(clientId)}`;
        return <div className="flex flex-wrap items-center gap-2 text-sm"><span className="text-slate-600">Users open it at</span><Code className="break-all">{url}</Code><CopyButton value={url} /></div>;
      }}
    </Loader>
  );
}

/** Reads the metadata of the application on the server, which checks it, and fills in the form. Nothing is saved yet. */
function ImportModal({ onClose, onImported }: { onClose: () => void; onImported: (saml: SamlModel) => void }) {
  const { api } = useAdmin();
  const [xml, setXml] = useState('');
  const state = useBusy();

  const readFile = async (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (file) setXml(await file.text());
  };
  const submit = async () => {
    const saml = await state.run(() => api.post<SamlModel>('/api/admin/saml/read-metadata', { xml }));
    if (saml) onImported(saml);
  };

  return (
    <Modal title="Import metadata" onClose={onClose} footer={<><Button type="button" variant="secondary" onClick={onClose}>Cancel</Button><Button type="button" onClick={submit} loading={state.busy} disabled={!xml.trim()}>Import</Button></>}>
      <Errors messages={state.error} />
      <input type="file" aria-label="Metadata file" accept=".xml,application/xml,text/xml,application/samlmetadata+xml" onChange={readFile} className="block w-full text-sm text-slate-600" />
      <TextArea id="metadata" label="Or paste it here" value={xml} onChange={e => setXml(e.target.value)} spellCheck={false} rows={8} hint="It replaces the addresses, the certificates and the identifier of the user. Nothing is saved until you save the client." />
    </Modal>
  );
}

const userIds: { value: SamlModel['userId']; label: string; hint: string }[] = [
  { value: 'persistent', label: 'Persistent: a code for this application', hint: 'Always the same for each user, and different in every application. It does not say who the user is.' },
  { value: 'email', label: 'E-mail address', hint: 'Only users with a verified address can sign in to this application. If the address changes, the application sees another user.' },
  { value: 'userName', label: 'User name', hint: 'If the name changes, the application sees another user. A name that looks like an e-mail address is only sent when the address is theirs and verified.' },
  { value: 'transient', label: 'Transient: another code in each session', hint: 'The application cannot recognize the user the next time.' },
];

/** The names that applications usually ask for. */
const attributeNames: { label: string; names: Record<string, string>; nameFormat: string | null }[] = [
  { label: 'Plain names', names: { email: 'email', given_name: 'given_name', family_name: 'family_name' }, nameFormat: null },
  {
    label: 'LDAP (OID)',
    names: { email: 'urn:oid:0.9.2342.19200300.100.1.3', given_name: 'urn:oid:2.5.4.42', family_name: 'urn:oid:2.5.4.4' },
    nameFormat: 'urn:oasis:names:tc:SAML:2.0:attrname-format:uri',
  },
  {
    label: 'Microsoft',
    names: {
      email: 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress',
      given_name: 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname',
      family_name: 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname',
      name: 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name',
    },
    nameFormat: null,
  },
];

export function SamlUserTab({ saml, onChange }: SamlTabProps) {
  const patch = (p: Partial<SamlModel>) => onChange({ ...saml, ...p });
  const input = 'block min-w-0 flex-1 rounded-lg border border-slate-300 px-3 py-1.5 text-sm';
  const update = (index: number, p: Partial<SamlAttribute>) => patch({ attributes: saml.attributes.map((a, i) => (i === index ? { ...a, ...p } : a)) });

  return (
    <div className="space-y-6">
      <Section title="Identifier (NameID)">
        <Select id="userId" label="How the application knows the user" value={saml.userId} onChange={e => patch({ userId: e.target.value as SamlModel['userId'] })} hint={userIds.find(u => u.value === saml.userId)?.hint}>
          {userIds.map(u => <option key={u.value} value={u.value}>{u.label}</option>)}
        </Select>
      </Section>
      <Section title="Attributes">
        <Muted>What the application gets of the user: a claim of this server, and the name that the application gives it. The claims <Code>role</Code> and <Code>groups</Code> have every value. An attribute that the user does not have is not sent.</Muted>
        <div className="flex flex-wrap items-center gap-2 text-sm text-slate-600">
          Usual names:
          {attributeNames.map(set => (
            <Button key={set.label} type="button" variant="secondary" size="sm" onClick={() => patch({ attributes: Object.entries(set.names).map(([claim, name]) => ({ claim, name, nameFormat: set.nameFormat })) })}>{set.label}</Button>
          ))}
        </div>
        {saml.attributes.length === 0 && <p className="text-xs text-slate-500">None.</p>}
        {saml.attributes.map((attribute, i) => (
          <div key={i} className="flex flex-wrap items-center gap-2">
            <input aria-label="Claim" placeholder="Claim" className={`${input} max-w-44`} value={attribute.claim} onChange={e => update(i, { claim: e.target.value })} spellCheck={false} />
            <span className="text-slate-400" aria-hidden="true">→</span>
            <input aria-label="Attribute name" placeholder="Attribute name" className={`${input} min-w-60`} value={attribute.name} onChange={e => update(i, { name: e.target.value })} spellCheck={false} />
            <Button type="button" variant="ghost" size="sm" onClick={() => patch({ attributes: saml.attributes.filter((_, j) => j !== i) })} aria-label={`Remove attribute ${attribute.claim}`}>Remove</Button>
          </div>
        ))}
        <Button type="button" variant="secondary" size="sm" onClick={() => patch({ attributes: [...saml.attributes, { claim: '', name: '', nameFormat: null }] })}>Add attribute</Button>
      </Section>
    </div>
  );
}

export function SamlSecurityTab({ saml, onChange }: SamlTabProps) {
  const patch = (p: Partial<SamlModel>) => onChange({ ...saml, ...p });
  const certificates = (saml.signingCertificates.length > 0 ? saml.signingCertificates : ['']);

  return (
    <div className="space-y-6">
      <Section title="Messages of the application">
        <Toggle label="Require signed requests" hint="Refuses the requests that the application did not sign. Without a signature, a logout asks the user first." checked={saml.requireSignedRequests} onChange={requireSignedRequests => patch({ requireSignedRequests })} />
        {certificates.map((certificate, i) => (
          <TextArea key={i} id={`signing-${i}`} label={i === 0 ? 'Signing certificate' : `Signing certificate ${i + 1}`} value={certificate} spellCheck={false}
            onChange={e => patch({ signingCertificates: certificates.map((c, j) => (j === i ? e.target.value : c)) })}
            hint={i === 0 ? 'The public certificate of the application, in PEM or Base64. With RSA, of at least 2048 bits.' : 'Empty it to take it off.'} />
        ))}
        <Button type="button" variant="secondary" size="sm" onClick={() => patch({ signingCertificates: [...certificates, ''] })}>Add another, to change it without a break</Button>
      </Section>
      <Section title="Assertions">
        <Toggle label="Sign the whole response too" hint="The assertion is always signed. Some applications also want the signature of the message." checked={saml.signResponse} onChange={signResponse => patch({ signResponse })} />
        <Toggle label="Encrypt the assertions" hint="Only the application can read them, not the browser of the user." checked={saml.encryptAssertions} onChange={encryptAssertions => patch({ encryptAssertions })} />
        <TextArea id="encryptionCertificate" label="Encryption certificate" value={saml.encryptionCertificate ?? ''} spellCheck={false} onChange={e => patch({ encryptionCertificate: text(e.target.value) })} hint="The public certificate of the application for encryption, in PEM or Base64." />
        {saml.encryptAssertions && (
          <Select id="encryptionAlgorithm" label="Encryption algorithm" value={saml.encryptionAlgorithm} onChange={e => patch({ encryptionAlgorithm: e.target.value as SamlModel['encryptionAlgorithm'] })}>
            <option value="aes256Gcm">AES-256-GCM</option>
            <option value="aes256Cbc">AES-256-CBC, for applications that do not know GCM</option>
          </Select>
        )}
        <Field id="assertionLifetime" label="Assertion lifetime (seconds)" type="number" min={30} max={3600} value={saml.assertionLifetime} onChange={e => patch({ assertionLifetime: Number(e.target.value) || 0 })} hint="The time to get to the application, not the length of its session. Between 30 and 3600." />
      </Section>
    </div>
  );
}

/** What the administrator of the application needs of this server. */
export function SamlServerTab() {
  const { api } = useAdmin();
  const server = useLoad(() => api.get<SamlServerModel>('/api/admin/saml'), [api]);
  return (
    <Loader state={server}>
      {data => <SamlServerDetails server={data} />}
    </Loader>
  );
}

export function SamlServerDetails({ server }: { server: SamlServerModel }) {
  const address = (value: string) => <span className="flex flex-wrap items-center gap-2"><Code className="break-all">{value}</Code><CopyButton value={value} /></span>;
  const active = server.certificates[0];
  return (
    <div className="space-y-4">
      <Muted>Give the application the address of the metadata. If it does not read metadata, copy the values.</Muted>
      <DescriptionList items={[
        { label: 'Metadata, and entity ID of this server', value: address(server.entityId) },
        { label: 'Single sign-on URL', value: address(server.signInUrl) },
        { label: 'Single logout URL', value: address(server.logoutUrl) },
        { label: 'Signing certificate', value: active && <span className="flex flex-wrap items-center gap-2"><Code className="break-all">{active.thumbprint.slice(0, 16)}…</Code><CopyButton value={active.pem} label="Copy PEM" /></span> },
      ]} />
    </div>
  );
}
