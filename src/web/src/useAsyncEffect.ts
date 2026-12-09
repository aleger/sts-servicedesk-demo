import { useEffect, useState, type DependencyList } from "react";
import { ApiError } from "./api";

export function problemMessage(caught: unknown, fallback: string): string {
  return caught instanceof ApiError ? caught.message : fallback;
}

/**
 * useEffect cannot be async, so the load is a separate function.
 * `void` marks that call. The try/catch is what the page shows in the banner.
 * deps lists the values that should start a new request. The function is omitted
 * on purpose: it is a new closure every render, and listing it would refetch forever.
 */
export function useAsyncEffect(run: (isCurrent: () => boolean) => Promise<void>, deps: DependencyList): string | null {
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let ignore = false;
    setError(null);

    async function execute() {
      try {
        await run(() => ignore);
      } catch (caught) {
        if (!ignore) setError(problemMessage(caught, "The request failed."));
      }
    }

    void execute();
    return () => {
      ignore = true;
    };
  }, deps);

  return error;
}
