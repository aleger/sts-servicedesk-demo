export type Role = "Technician" | "Coordinator" | "Manager";

export type WorkOrderStatus = "Open" | "Scheduled" | "InProgress" | "Completed" | "Cancelled";

export type WorkOrderPriority = "Low" | "Normal" | "High" | "Urgent";

export type QuoteStatus = "Draft" | "Approved" | "Sent" | "Accepted" | "Rejected";

export type QuoteLineKind = "Part" | "Labor";

export type EquipmentType =
  | "DigitalProjector"
  | "SoundProcessor"
  | "Screen"
  | "Amplifier"
  | "MediaServer";

export type CurrentUser = {
  id: string;
  email: string;
  displayName: string;
  role: Role;
};

export type LoginResult = {
  accessToken: string;
  expiresAt: string;
  user: CurrentUser;
};

export type Site = {
  id: string;
  name: string;
  city: string;
  state: string;
};

export type Equipment = {
  id: string;
  siteId: string;
  type: EquipmentType;
  manufacturer: string;
  model: string;
  serialNumber: string;
  installDate: string;
};

export type StaffMember = {
  id: string;
  displayName: string;
  email: string;
  role: Role;
};

export type Paged<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export type WorkOrderSummary = {
  id: string;
  title: string;
  status: WorkOrderStatus;
  priority: WorkOrderPriority;
  siteId: string;
  siteName: string;
  city: string;
  state: string;
  equipmentModel: string;
  technicianId: string | null;
  technicianName: string | null;
  updatedAt: string;
};

export type WorkOrderDetail = WorkOrderSummary & {
  notes: string | null;
  equipmentId: string;
  equipmentType: EquipmentType;
  equipmentManufacturer: string;
  scheduledFor: string | null;
  createdAt: string;
  allowedTransitions: WorkOrderStatus[];
};

export type QuoteLine = {
  id: string;
  kind: QuoteLineKind;
  description: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
};

export type QuoteSummary = {
  id: string;
  quoteNumber: string;
  status: QuoteStatus;
  siteId: string;
  siteName: string;
  workOrderId: string | null;
  total: number;
  updatedAt: string;
};

export type QuoteDetail = QuoteSummary & {
  notes: string | null;
  rowVersion: string;
  createdAt: string;
  approvedAt: string | null;
  sentAt: string | null;
  decidedAt: string | null;
  lines: QuoteLine[];
  allowedTransitions: QuoteStatus[];
};

export function canCoordinate(role: Role): boolean {
  return role === "Coordinator" || role === "Manager";
}

export function money(value: number): string {
  return value.toLocaleString("en-US", { style: "currency", currency: "USD" });
}

export function when(value: string | null): string {
  if (!value) return "—";
  return new Date(value).toLocaleString();
}

export function label(value: string): string {
  return value.replace(/([a-z])([A-Z])/g, "$1 $2");
}
