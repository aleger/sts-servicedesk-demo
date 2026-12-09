import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { api, ApiError } from "../api";
import { useAuth } from "../auth";
import { QuoteActions } from "../components/QuoteActions";
import { label, money, type QuoteDetail } from "../types";

export function QuoteDetailPage() {
  const { id } = useParams();
  const { token, user } = useAuth();
  const [quote, setQuote] = useState<QuoteDetail | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api<QuoteDetail>(`/api/v1/quotes/${id}`, { token })
      .then(setQuote)
      .catch((caught) => setError(caught instanceof ApiError ? caught.message : "Could not load the quote."));
  }, [id, token]);

  async function post(action: "approve" | "send" | "accept" | "reject") {
    if (!quote) return;
    setError(null);
    try {
      const updated = await api<QuoteDetail>(`/api/v1/quotes/${quote.id}/${action}`, {
        token,
        body: { rowVersion: quote.rowVersion },
      });
      setQuote(updated);
    } catch (caught) {
      setError(caught instanceof ApiError ? caught.message : "Could not update the quote.");
    }
  }

  if (!quote || !user) return error ? <div className="banner">{error}</div> : <p>Loading…</p>;

  return (
    <section className="stack">
      <div className="row">
        <h1 className="grow">{quote.quoteNumber}</h1>
        <span className={`pill ${quote.status}`}>{label(quote.status)}</span>
      </div>
      <p className="note">
        {quote.siteName}
        {quote.notes ? ` · ${quote.notes}` : ""}
      </p>
      {error && <div className="banner">{error}</div>}
      <QuoteActions
        role={user.role}
        status={quote.status}
        onApprove={() => void post("approve")}
        onSend={() => void post("send")}
        onAccept={() => void post("accept")}
        onReject={() => void post("reject")}
      />
      <div className="panel">
        <table>
          <thead>
            <tr>
              <th>Kind</th>
              <th>Description</th>
              <th>Qty</th>
              <th>Unit</th>
              <th>Line</th>
            </tr>
          </thead>
          <tbody>
            {quote.lines.map((line) => (
              <tr key={line.id}>
                <td>{line.kind}</td>
                <td>{line.description}</td>
                <td>{line.quantity}</td>
                <td>{money(line.unitPrice)}</td>
                <td>{money(line.lineTotal)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        <p className="total">Quoted total {money(quote.total)}</p>
      </div>
    </section>
  );
}
