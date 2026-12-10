import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { api, ApiError } from "../api";
import { useAuth } from "../auth";
import { canCoordinate, label, when, type StaffMember, type WorkOrderDetail, type WorkOrderStatus } from "../types";
import { useAsyncEffect } from "../useAsyncEffect";

export function WorkOrderDetailPage() {
  const { id } = useParams();
  const { token, user } = useAuth();
  const [order, setOrder] = useState<WorkOrderDetail | null>(null);
  const [staff, setStaff] = useState<StaffMember[]>([]);
  const [technicianId, setTechnicianId] = useState("");
  const [scheduledFor, setScheduledFor] = useState("");
  const [error, setError] = useState<string | null>(null);

  function load() {
    api<WorkOrderDetail>(`/api/v1/work-orders/${id}`, { token })
      .then(setOrder)
      .catch((caught) => setError(caught instanceof ApiError ? caught.message : "Could not load the work order."));
  }

  useEffect(load, [id, token]);

  const staffError = useAsyncEffect(async (isCurrent) => {
    if (!user || !canCoordinate(user.role)) return;
    const people = await api<StaffMember[]>("/api/v1/staff", { token });
    if (!isCurrent()) return;
    const technicians = people.filter((person) => person.role === "Technician");
    setStaff(technicians);
    if (technicians[0]) setTechnicianId(technicians[0].id);
  }, [token, user]);

  async function transition(status: WorkOrderStatus) {
    setError(null);
    try {
      const updated = await api<WorkOrderDetail>(`/api/v1/work-orders/${id}/transitions`, {
        token,
        body: { status },
      });
      setOrder(updated);
    } catch (caught) {
      setError(caught instanceof ApiError ? caught.message : "Could not change status.");
    }
  }

  async function assign() {
    setError(null);
    try {
      const updated = await api<WorkOrderDetail>(`/api/v1/work-orders/${id}/assignment`, {
        token,
        body: {
          technicianId,
          scheduledFor: scheduledFor ? new Date(scheduledFor).toISOString() : null,
        },
      });
      setOrder(updated);
    } catch (caught) {
      setError(caught instanceof ApiError ? caught.message : "Could not assign the work order.");
    }
  }

  if (!order) return error ? <div className="banner">{error}</div> : <p>Loading…</p>;

  return (
    <section className="stack">
      <h1>{order.title}</h1>
      <div className="row">
        <span className={`pill ${order.status}`}>{label(order.status)}</span>
        <span className={`pill ${order.priority}`}>{order.priority}</span>
        <span className="muted">
          {order.siteName} · {order.equipmentManufacturer} {order.equipmentModel}
        </span>
      </div>
      <p>{order.notes || "No notes."}</p>
      <p className="note">
        Technician: {order.technicianName ?? "Unassigned"}
        {order.scheduledFor ? ` · Scheduled ${when(order.scheduledFor)}` : ""}
      </p>
      {(staffError || error) && <div className="banner">{staffError || error}</div>}
      <div className="actions">
        {order.allowedTransitions.map((status) => (
          <button key={status} type="button" onClick={() => void transition(status)}>
            {verb(status)}
          </button>
        ))}
      </div>
      {user && canCoordinate(user.role) && (
        <form
          className="panel row"
          onSubmit={(event) => {
            event.preventDefault();
            void assign();
          }}
        >
          <label className="grow">
            Assign technician
            <select value={technicianId} onChange={(event) => setTechnicianId(event.target.value)}>
              {staff.map((person) => (
                <option key={person.id} value={person.id}>
                  {person.displayName}
                </option>
              ))}
            </select>
          </label>
          <label>
            Scheduled for
            <input type="datetime-local" value={scheduledFor} onChange={(event) => setScheduledFor(event.target.value)} />
          </label>
          <button type="submit">Assign</button>
        </form>
      )}
    </section>
  );
}

function verb(status: WorkOrderStatus): string {
  switch (status) {
    case "Scheduled":
      return "Mark scheduled";
    case "InProgress":
      return "Start work";
    case "Completed":
      return "Complete";
    case "Cancelled":
      return "Cancel";
    default:
      return label(status);
  }
}
