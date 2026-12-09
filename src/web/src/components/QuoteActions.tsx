import type { QuoteStatus, Role } from "../types";

type Props = {
  role: Role;
  status: QuoteStatus;
  onApprove: () => void;
  onSend: () => void;
  onAccept: () => void;
  onReject: () => void;
};

export function QuoteActions({ role, status, onApprove, onSend, onAccept, onReject }: Props) {
  if (role !== "Manager") {
    return (
      <p className="note">A manager approves a draft, sends it, and records the customer's answer.</p>
    );
  }

  return (
    <div className="actions">
      {status === "Draft" && (
        <button type="button" onClick={onApprove}>
          Approve quote
        </button>
      )}
      {status === "Approved" && (
        <button type="button" onClick={onSend}>
          Send quote
        </button>
      )}
      {status === "Sent" && (
        <>
          <button type="button" onClick={onAccept}>
            Mark accepted
          </button>
          <button type="button" className="secondary" onClick={onReject}>
            Mark rejected
          </button>
        </>
      )}
    </div>
  );
}
