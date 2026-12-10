import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { api, ApiError } from "../api";
import { useAuth } from "../auth";
import { canCoordinate, label, type Paged, type WorkOrderStatus, type WorkOrderSummary } from "../types";

const statuses: Array<WorkOrderStatus | ""> = ["", "Open", "Scheduled", "InProgress", "Completed", "Cancelled"];

export function WorkOrdersPage() {
  const { token, user } = useAuth();
  const navigate = useNavigate();
  const [status, setStatus] = useState<WorkOrderStatus | "">("");
  const [page, setPage] = useState<Paged<WorkOrderSummary> | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const query = status ? `?status=${status}&pageSize=50` : "?pageSize=50";
    api<Paged<WorkOrderSummary>>(`/api/v1/work-orders${query}`, { token })
      .then(setPage)
      .catch((caught) => setError(caught instanceof ApiError ? caught.message : "Could not load work orders."));
  }, [status, token]);

  return (
    <section className="stack">
      <div className="row">
        <h1 className="grow">Work orders</h1>
        {user && canCoordinate(user.role) && (
          <button type="button" onClick={() => void navigate("/work-orders/new")}>
            New work order
          </button>
        )}
      </div>
      <label>
        Status
        <select value={status} onChange={(event) => setStatus(event.target.value as WorkOrderStatus | "")}>
          {statuses.map((item) => (
            <option key={item || "all"} value={item}>
              {item ? label(item) : "All"}
            </option>
          ))}
        </select>
      </label>
      {error && <div className="banner">{error}</div>}
      {user?.role === "Technician" && <p className="note">You see work assigned to you.</p>}
      <div className="panel">
        <table>
          <thead>
            <tr>
              <th>Title</th>
              <th>Site</th>
              <th>Equipment</th>
              <th>Priority</th>
              <th>Status</th>
              <th>Technician</th>
            </tr>
          </thead>
          <tbody>
            {page?.items.map((item) => (
              <tr key={item.id} className="clickable" onClick={() => void navigate(`/work-orders/${item.id}`)}>
                <td>{item.title}</td>
                <td>
                  {item.siteName}
                  <div className="muted">
                    {item.city}, {item.state}
                  </div>
                </td>
                <td>{item.equipmentModel}</td>
                <td>
                  <span className={`pill ${item.priority}`}>{item.priority}</span>
                </td>
                <td>
                  <span className={`pill ${item.status}`}>{label(item.status)}</span>
                </td>
                <td>{item.technicianName ?? "Unassigned"}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {page && page.items.length === 0 && <p className="note">Nothing on the board for this filter.</p>}
      </div>
    </section>
  );
}
