import { useState, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import { api, ApiError } from "../api";
import { useAuth } from "../auth";
import { money, type QuoteDetail, type QuoteLineKind, type Site } from "../types";
import { useAsyncEffect } from "../useAsyncEffect";

type DraftLine = { kind: QuoteLineKind; description: string; quantity: string; unitPrice: string };

const blank = (): DraftLine => ({ kind: "Part", description: "", quantity: "1", unitPrice: "0" });

export function QuoteEditorPage() {
  const { token } = useAuth();
  const navigate = useNavigate();
  const [sites, setSites] = useState<Site[]>([]);
  const [siteId, setSiteId] = useState("");
  const [notes, setNotes] = useState("");
  const [lines, setLines] = useState<DraftLine[]>([blank()]);
  const [error, setError] = useState<string | null>(null);

  const loadError = useAsyncEffect(async (isCurrent) => {
    const loaded = await api<Site[]>("/api/v1/sites", { token });
    if (!isCurrent()) return;
    setSites(loaded);
    if (loaded[0]) setSiteId(loaded[0].id);
  }, [token]);

  const preview = lines.reduce((sum, line) => {
    const quantity = Number(line.quantity);
    const unitPrice = Number(line.unitPrice);
    if (!Number.isFinite(quantity) || !Number.isFinite(unitPrice)) return sum;
    return sum + Math.round(quantity * unitPrice * 100) / 100;
  }, 0);

  function update(index: number, patch: Partial<DraftLine>) {
    setLines((current) => current.map((line, item) => (item === index ? { ...line, ...patch } : line)));
  }

  async function submit(event: FormEvent) {
    event.preventDefault();
    setError(null);
    try {
      const created = await api<QuoteDetail>("/api/v1/quotes", {
        token,
        body: {
          siteId,
          notes,
          lines: lines.map((line) => ({
            kind: line.kind,
            description: line.description,
            quantity: Number(line.quantity),
            unitPrice: Number(line.unitPrice),
          })),
        },
      });
      void navigate(`/quotes/${created.id}`);
    } catch (caught) {
      setError(caught instanceof ApiError ? caught.message : "Could not save the quote.");
    }
  }

  return (
    <section className="panel stack">
      <h1>New quote</h1>
      <p className="note">The preview is arithmetic in the browser. The saved total is computed by the API.</p>
      <form className="stack" onSubmit={(event) => void submit(event)}>
        <label>
          Site
          <select value={siteId} onChange={(event) => setSiteId(event.target.value)}>
            {sites.map((site) => (
              <option key={site.id} value={site.id}>
                {site.name}
              </option>
            ))}
          </select>
        </label>
        <label>
          Notes
          <textarea value={notes} onChange={(event) => setNotes(event.target.value)} rows={2} />
        </label>
        {lines.map((line, index) => (
          <div className="row" key={index}>
            <label>
              Kind
              <select value={line.kind} onChange={(event) => update(index, { kind: event.target.value as QuoteLineKind })}>
                <option>Part</option>
                <option>Labor</option>
              </select>
            </label>
            <label className="grow">
              Description
              <input value={line.description} onChange={(event) => update(index, { description: event.target.value })} required />
            </label>
            <label>
              Qty
              <input value={line.quantity} onChange={(event) => update(index, { quantity: event.target.value })} required />
            </label>
            <label>
              Unit price
              <input value={line.unitPrice} onChange={(event) => update(index, { unitPrice: event.target.value })} required />
            </label>
          </div>
        ))}
        <div className="row">
          <button type="button" className="secondary" onClick={() => setLines((current) => [...current, blank()])}>
            Add line
          </button>
          <span className="grow" />
          <strong>Preview {money(preview)}</strong>
        </div>
        {(loadError || error) && <div className="banner">{loadError || error}</div>}
        <button type="submit">Save draft</button>
      </form>
    </section>
  );
}
