import { NavLink, Outlet } from "react-router-dom";
import { useAuth } from "../auth";
import { canCoordinate } from "../types";

export function Layout() {
  const { user, signOut } = useAuth();
  if (!user) return null;

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="brand">
          <strong>STS ServiceDesk</strong>
          <span>Synthetic demo · fictional theaters only</span>
        </div>
        <nav>
          <NavLink to="/work-orders">Work orders</NavLink>
          {canCoordinate(user.role) && <NavLink to="/quotes">Quotes</NavLink>}
          <NavLink to="/sites">Sites</NavLink>
          <span className="muted">
            {user.displayName} · {user.role}
          </span>
          <button type="button" className="ghost" onClick={signOut}>
            Sign out
          </button>
        </nav>
      </header>
      <Outlet />
    </div>
  );
}
