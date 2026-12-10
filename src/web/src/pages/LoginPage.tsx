import { useState, type FormEvent } from "react";
import { Navigate } from "react-router-dom";
import { ApiError } from "../api";
import { useAuth } from "../auth";

const people = [
  { name: "Alex Rivera", role: "Technician", email: "alex.rivera@demo.servicedesk.test" },
  { name: "Jordan Hale", role: "Coordinator", email: "jordan.hale@demo.servicedesk.test" },
  { name: "Morgan Ellis", role: "Manager", email: "morgan.ellis@demo.servicedesk.test" },
];

const demoPassword = "Demo-Passw0rd!";

export function LoginPage() {
  const { user, signIn } = useAuth();
  const [email, setEmail] = useState(people[1].email);
  const [password, setPassword] = useState(demoPassword);
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  if (user) return <Navigate to="/work-orders" replace />;

  async function signInAs(nextEmail: string, nextPassword: string) {
    setPending(true);
    setError(null);
    try {
      await signIn(nextEmail, nextPassword);
    } catch (caught) {
      setError(caught instanceof ApiError ? caught.message : "Sign-in failed.");
    } finally {
      setPending(false);
    }
  }

  async function submit(event: FormEvent) {
    event.preventDefault();
    await signInAs(email, password);
  }

  return (
    <main className="app-shell stack">
      <div className="brand">
        <strong>STS ServiceDesk</strong>
        <span>Synthetic demo for a theater service desk. No real chain, no real customer.</span>
      </div>
      <section className="panel stack">
        <h1>Sign in</h1>
        <p className="note">
          Demo password for every account: <code>{demoPassword}</code>
        </p>
        <div className="login-grid">
          {people.map((person) => (
            <button
              key={person.email}
              type="button"
              className="secondary"
              disabled={pending}
              onClick={() => {
                setEmail(person.email);
                setPassword(demoPassword);
                void signInAs(person.email, demoPassword);
              }}
            >
              {person.name}
              <div className="muted">{person.role}</div>
            </button>
          ))}
        </div>
        <form className="stack" onSubmit={(event) => void submit(event)}>
          <label>
            Email
            <input value={email} onChange={(event) => setEmail(event.target.value)} autoComplete="username" />
          </label>
          <label>
            Password
            <input
              type="password"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              autoComplete="current-password"
            />
          </label>
          {error && <div className="banner">{error}</div>}
          <button type="submit" disabled={pending}>
            {pending ? "Signing in…" : "Sign in"}
          </button>
        </form>
      </section>
    </main>
  );
}
