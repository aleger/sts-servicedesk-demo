import { useState, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import { api, ApiError } from "../api";
import { useAuth } from "../auth";
import type { Equipment, Site, WorkOrderDetail, WorkOrderPriority } from "../types";
import { useAsyncEffect } from "../useAsyncEffect";

export function WorkOrderFormPage() {
  const { token } = useAuth();
  const navigate = useNavigate();
  const [sites, setSites] = useState<Site[]>([]);
  const [equipment, setEquipment] = useState<Equipment[]>([]);
  const [siteId, setSiteId] = useState("");
  const [equipmentId, setEquipmentId] = useState("");
  const [title, setTitle] = useState("");
  const [priority, setPriority] = useState<WorkOrderPriority>("Normal");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState<string | null>(null);

  const sitesError = useAsyncEffect(async (isCurrent) => {
    const loaded = await api<Site[]>("/api/v1/sites", { token });
    if (!isCurrent()) return;
    setSites(loaded);
    if (loaded[0]) setSiteId(loaded[0].id);
  }, [token]);

  const equipmentError = useAsyncEffect(async (isCurrent) => {
    if (!siteId) return;
    const loaded = await api<Equipment[]>(`/api/v1/sites/${siteId}/equipment`, { token });
    if (!isCurrent()) return;
    setEquipment(loaded);
    setEquipmentId(loaded[0]?.id ?? "");
  }, [siteId, token]);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setError(null);
    try {
      const created = await api<WorkOrderDetail>("/api/v1/work-orders", {
        token,
        body: { siteId, equipmentId, title, priority, notes },
      });
      void navigate(`/work-orders/${created.id}`);
    } catch (caught) {
      setError(caught instanceof ApiError ? caught.message : "Could not open the work order.");
    }
  }

  return (
    <section className="panel stack">
      <h1>New work order</h1>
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
          Equipment
          <select value={equipmentId} onChange={(event) => setEquipmentId(event.target.value)}>
            {equipment.map((item) => (
              <option key={item.id} value={item.id}>
                {item.manufacturer} {item.model}
              </option>
            ))}
          </select>
        </label>
        <label>
          Title
          <input value={title} onChange={(event) => setTitle(event.target.value)} required maxLength={120} />
        </label>
        <label>
          Priority
          <select value={priority} onChange={(event) => setPriority(event.target.value as WorkOrderPriority)}>
            <option>Low</option>
            <option>Normal</option>
            <option>High</option>
            <option>Urgent</option>
          </select>
        </label>
        <label>
          Notes
          <textarea value={notes} onChange={(event) => setNotes(event.target.value)} rows={3} />
        </label>
        {(sitesError || equipmentError || error) && (
          <div className="banner">{sitesError || equipmentError || error}</div>
        )}
        <button type="submit">Open work order</button>
      </form>
    </section>
  );
}
