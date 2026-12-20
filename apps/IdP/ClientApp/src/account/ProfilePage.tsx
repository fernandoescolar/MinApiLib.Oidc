import { useState, type FormEvent } from 'react';
import { Alert, Button, Card, Field, PageHeader } from '../components/ui';
import { errorMessage, fieldErrors, type ProfileModel, type ProfileUpdateResult } from './api';
import { useAccount } from './context';
import { Loading } from './common';

export function ProfilePage() {
  const { profile } = useAccount();
  return (
    <>
      <PageHeader title="Profile" description="Your personal details and the attributes applications receive about you." />
      <Loading of={profile}>{data => <ProfileForm key={data.id} initial={data} />}</Loading>
    </>
  );
}

const knownLabels: Record<string, string> = { zoneinfo: 'Time zone', birthdate: 'Birth date', profile: 'Profile page', website: 'Web site', picture: 'Picture (address)' };

/** `employeeNumber` and `middle_name` as `Employee number` and `Middle name`. */
function attributeLabel(name: string): string {
  const words = name.replace(/_/g, ' ').replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
  return knownLabels[name] ?? words.charAt(0).toUpperCase() + words.slice(1);
}

function ProfileForm({ initial }: { initial: ProfileModel }) {
  const { api, profile } = useAccount();
  const [firstName, setFirstName] = useState(initial.firstName ?? '');
  const [lastName, setLastName] = useState(initial.lastName ?? '');
  const [phoneNumber, setPhoneNumber] = useState(initial.phoneNumber ?? '');
  const [email, setEmail] = useState(initial.email ?? '');
  const editable = initial.editableAttributes;
  const others = Object.entries(initial.attributes).filter(([key]) => !editable.includes(key));
  const [attributes, setAttributes] = useState<Record<string, string>>(() => Object.fromEntries(editable.map(key => [key, initial.attributes[key] ?? ''])));
  const [saving, setSaving] = useState(false);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState<ProfileUpdateResult | null>(null);

  // The directory has them, and they would come back on the next sign-in.
  const managed = initial.directory !== null;
  const emailChanged = email.trim() !== (initial.email ?? '') && email.trim() !== '';

  async function save(event: FormEvent) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    setErrors({});
    setSaved(null);

    try {
      const result = await api.put<ProfileUpdateResult>('/api/account/profile', {
        firstName: firstName.trim() || null,
        lastName: lastName.trim() || null,
        phoneNumber: phoneNumber.trim() || null,
        email: email.trim() || null,
        attributes,
      });
      profile.setData(result.profile);
      setSaved(result);
      if (!result.emailChangePending) setEmail(result.profile.email ?? '');
    } catch (failure) {
      const fields = fieldErrors(failure);
      if (fields) setErrors(fields);
      setError(errorMessage(failure));
    } finally {
      setSaving(false);
    }
  }

  return (
    <form onSubmit={save} className="max-w-3xl space-y-6" noValidate>
      {saved && (
        <Alert kind="success" onClose={() => setSaved(null)}>
          Profile saved.
          {saved.emailChangePending && <> We sent a verification link to <strong>{saved.pendingEmail}</strong>; your e-mail changes once you click it.</>}
        </Alert>
      )}
      {error && <Alert kind="error" onClose={() => setError(null)}>{error}</Alert>}

      <Card title="Personal details" description={managed ? 'They come from your organization. Change them there.' : undefined}>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="First name" id="firstName" value={firstName} onChange={e => setFirstName(e.target.value)} readOnly={managed} error={errors.firstName} autoComplete="given-name" />
          <Field label="Last name" id="lastName" value={lastName} onChange={e => setLastName(e.target.value)} readOnly={managed} error={errors.lastName} autoComplete="family-name" />
        </div>
        <Field label="Phone number" id="phoneNumber" type="tel" value={phoneNumber} onChange={e => setPhoneNumber(e.target.value)} readOnly={managed} error={errors.phoneNumber} autoComplete="tel" />
        <Field
          label="E-mail"
          id="email"
          type="email"
          value={email}
          onChange={e => setEmail(e.target.value)} readOnly={managed}
          error={errors.email}
          autoComplete="email"
          hint={managed ? undefined : emailChanged ? 'We will send a verification link to the new address. The change applies once you click it.' : 'Changing it requires verifying the new address.'}
        />
        <p className="text-xs text-slate-500">User name: <span className="font-medium text-slate-700">{initial.userName}</span>. It cannot be changed here.</p>
      </Card>

      <Card title="About you" description="Applications may receive them. Leave empty what you do not want to share.">
        <div className="grid gap-4 sm:grid-cols-2">
          {editable.map(key => (
            <Field key={key} label={attributeLabel(key)} id={`attr-${key}`} value={attributes[key] ?? ''} onChange={e => setAttributes({ ...attributes, [key]: e.target.value })} />
          ))}
        </div>
        {errors.attributes && <p className="text-xs text-red-600">{errors.attributes}</p>}
      </Card>

      {others.length > 0 && (
        <Card title="From your organization" description="Applications may receive them too. Only an administrator can change them.">
          <dl className="grid gap-x-4 gap-y-2 text-sm sm:grid-cols-[1fr_2fr]">
            {others.map(([key, value]) => (
              <div key={key} className="contents">
                <dt className="text-slate-500">{attributeLabel(key)}</dt>
                <dd className="break-words text-slate-800">{value}</dd>
              </div>
            ))}
          </dl>
        </Card>
      )}

      <div className="flex justify-end">
        <Button type="submit" loading={saving}>Save changes</Button>
      </div>
    </form>
  );
}
