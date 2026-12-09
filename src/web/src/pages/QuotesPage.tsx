import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { api, ApiError } from "../api";
import { useAuth } from "../auth";
import { label, money, type Paged, type QuoteSummary } from "../types";

export function QuotesPage() {
  const { token } = useAuth();
  const navigate = useNavigate();
  const [page, setPage] = useState<Paged<QuoteSummary> | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api<Paged<QuoteSummary>>("/api/v1/quotes?pageSize=50", { token })
      .then(setPage)
      .catch((caught) => setError(caught instanceof ApiError ? caught.message : "Could not load quotes."));
  }, [token]);

  return (
    <section className="stack">
      <div className="row">
        <h1 className="grow">Quotes</h1>
        <button type="button" onClick={() => void navigate("/quotes/new")}>
          New quote
        </button>
      </div>
      <p className="note">Draft, then a manager approves, then a manager sends. Accepted and rejected come after that.</p>
      {error && <div className="banner">{error}</div>}
      <div className="panel">
        <table>
          <thead>
            <tr>
              <th>Number</th>
              <th>Site</th>
              <th>Status</th>
              <th>Total</th>
            </tr>
          </thead>
          <tbody>
            {page?.items.map((quote) => (
              <tr key={quote.id} className="clickable" onClick={() => void navigate(`/quotes/${quote.id}`)}>
                <td>{quote.quoteNumber}</td>
                <td>{quote.siteName}</td>
                <td>
                  <span className={`pill ${quote.status}`}>{label(quote.status)}</span>
                </td>
                <td>{money(quote.total)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  );
}
