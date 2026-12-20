import { Alert, AntiforgeryField, Button, Card, Code, Field, FlowLayout } from '../components/ui';
import type { Antiforgery, Product } from '../spa';

interface SetupModel {
  error: string | null;
  username: string | null;
  email: string | null;
  codeInLog: boolean;
  passwordLength: number;
  antiforgery: Antiforgery;
  product: Product;
}

/** Creates the first administrator, with the code that only who runs the server can read. */
export function SetupPage({ model }: { model: SetupModel }) {
  return (
    <FlowLayout title={`Set up ${model.product.name}`} product={model.product}>
      {model.error && <Alert kind="error">{model.error}</Alert>}
      <Card>
        <p className="text-sm">
          There is no administrator yet. Create it with the setup code, which is {model.codeInLog
            ? <>in the log of the server</>
            : <>in its setting <Code>IdP:Setup:Code</Code></>}.
        </p>
        <form method="post" action="/setup" className="space-y-4">
          <AntiforgeryField antiforgery={model.antiforgery} />
          <Field id="code" name="code" label="Setup code" autoComplete="off" autoFocus required spellCheck={false} placeholder={model.codeInLog ? 'XXXX-XXXX-XXXX' : undefined} />
          <Field id="username" name="username" label="User name" autoComplete="username" required defaultValue={model.username ?? ''} />
          <Field id="email" name="email" label="E-mail" type="email" autoComplete="email" defaultValue={model.email ?? ''} hint="Optional. To reset the password if you forget it." />
          <Field id="password" name="password" label="Password" type="password" autoComplete="new-password" required minLength={model.passwordLength} hint={`At least ${model.passwordLength} characters.`} />
          <Field id="confirmPassword" name="confirmPassword" label="Repeat the password" type="password" autoComplete="new-password" required minLength={model.passwordLength} />
          <Button type="submit" className="w-full">Create the administrator</Button>
        </form>
      </Card>
    </FlowLayout>
  );
}
