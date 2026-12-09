import { Navigate, Route, Routes } from "react-router-dom";
import { useAuth } from "./auth";
import { Layout } from "./components/Layout";
import { LoginPage } from "./pages/LoginPage";
import { QuoteDetailPage } from "./pages/QuoteDetailPage";
import { QuoteEditorPage } from "./pages/QuoteEditorPage";
import { QuotesPage } from "./pages/QuotesPage";
import { SitesPage } from "./pages/SitesPage";
import { WorkOrderDetailPage } from "./pages/WorkOrderDetailPage";
import { WorkOrderFormPage } from "./pages/WorkOrderFormPage";
import { WorkOrdersPage } from "./pages/WorkOrdersPage";

function RequireAuth() {
  const { user, ready } = useAuth();
  if (!ready) return <p className="app-shell">Loading…</p>;
  if (!user) return <Navigate to="/login" replace />;
  return <Layout />;
}

export function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<RequireAuth />}>
        <Route path="/" element={<Navigate to="/work-orders" replace />} />
        <Route path="/work-orders" element={<WorkOrdersPage />} />
        <Route path="/work-orders/new" element={<WorkOrderFormPage />} />
        <Route path="/work-orders/:id" element={<WorkOrderDetailPage />} />
        <Route path="/quotes" element={<QuotesPage />} />
        <Route path="/quotes/new" element={<QuoteEditorPage />} />
        <Route path="/quotes/:id" element={<QuoteDetailPage />} />
        <Route path="/sites" element={<SitesPage />} />
      </Route>
    </Routes>
  );
}
