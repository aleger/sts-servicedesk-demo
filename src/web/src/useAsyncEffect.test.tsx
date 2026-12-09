import { fireEvent, render, screen } from "@testing-library/react";
import { StrictMode, useState } from "react";
import { describe, expect, it } from "vitest";
import { ApiError } from "./api";
import { useAsyncEffect } from "./useAsyncEffect";

function Banner({ fail }: { fail: boolean }) {
  const error = useAsyncEffect(() => {
    if (fail) return Promise.reject(new ApiError(500, "The board is down."));
    return Promise.resolve();
  }, [fail]);
  return <p>{error ?? "ok"}</p>;
}

function Harness() {
  const [fail, setFail] = useState(true);
  return (
    <>
      <button type="button" onClick={() => setFail(false)}>
        Retry
      </button>
      <Banner fail={fail} />
    </>
  );
}

describe("useAsyncEffect", () => {
  it("replaces a failed request's banner when the next request succeeds", async () => {
    render(
      <StrictMode>
        <Harness />
      </StrictMode>,
    );
    expect(await screen.findByText("The board is down.")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Retry" }));

    expect(await screen.findByText("ok")).toBeInTheDocument();
    expect(screen.queryByText("The board is down.")).not.toBeInTheDocument();
  });
});
