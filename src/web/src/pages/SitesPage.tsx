import { useEffect, useState } from "react";
import { api } from "../api";
import { useAuth } from "../auth";
import { label, type Equipment, type Site } from "../types";

type SiteWithGear = Site & { equipment: Equipment[] };

export function SitesPage() {
  const { token } = useAuth();
  const [sites, setSites] = useState<SiteWithGear[]>([]);

  useEffect(() => {
    api<Site[]>("/api/v1/sites", { token }).then(async (loaded) => {
      const withGear = await Promise.all(
        loaded.map(async (site) => ({
          ...site,
          equipment: await api<Equipment[]>(`/api/v1/sites/${site.id}/equipment`, { token }),
        })),
      );
      setSites(withGear);
    });
  }, [token]);

  return (
    <section className="stack">
      <h1>Sites</h1>
      <p className="note">Fictional houses. The catalog is seeded; this screen does not create theaters.</p>
      <div className="site-grid">
        {sites.map((site) => (
          <article key={site.id} className="panel">
            <h2>{site.name}</h2>
            <p className="muted">
              {site.city}, {site.state}
            </p>
            <ul>
              {site.equipment.map((item) => (
                <li key={item.id}>
                  {label(item.type)} · {item.manufacturer} {item.model}
                  <div className="muted">{item.serialNumber}</div>
                </li>
              ))}
            </ul>
          </article>
        ))}
      </div>
    </section>
  );
}
