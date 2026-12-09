import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { QuoteActions } from "./QuoteActions";

const noop = () => undefined;

describe("QuoteActions", () => {
  it("lets a manager approve a draft", () => {
    const onApprove = vi.fn();
    render(
      <QuoteActions
        role="Manager"
        status="Draft"
        onApprove={onApprove}
        onSend={noop}
        onAccept={noop}
        onReject={noop}
      />,
    );

    fireEvent.click(screen.getByRole("button", { name: "Approve quote" }));
    expect(onApprove).toHaveBeenCalledOnce();
    expect(screen.queryByRole("button", { name: "Send quote" })).not.toBeInTheDocument();
  });

  it("does not offer approval to a coordinator", () => {
    render(
      <QuoteActions role="Coordinator" status="Draft" onApprove={noop} onSend={noop} onAccept={noop} onReject={noop} />,
    );

    expect(screen.queryByRole("button", { name: "Approve quote" })).not.toBeInTheDocument();
    expect(screen.getByText(/manager approves a draft/i)).toBeInTheDocument();
  });

  it("offers send only after the quote is approved", () => {
    render(
      <QuoteActions role="Manager" status="Approved" onApprove={noop} onSend={noop} onAccept={noop} onReject={noop} />,
    );

    expect(screen.getByRole("button", { name: "Send quote" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Approve quote" })).not.toBeInTheDocument();
  });
});
