import { useEffect, useState, type DependencyList } from "react";
import { ApiError } from "./api";

export function problemMessage(caught: unknown, fallback: string): string {
  return caught instanceof ApiError ? caught.message : fallback;
}

function sameDeps(left: DependencyList, right: DependencyList): boolean {
  return left.length === right.length && left.every((item, index) => Object.is(item, right[index]));
}

/**
 * useEffect cannot be async, so the load is a separate function.
 * `void` marks that call. The try/catch is what the page shows in the banner.
 * deps lists the values that should start a new request. The function is omitted
 * on purpose: it is a new closure every render, and listing it would refetch forever.
 * The dependency argument is the caller's list, not an array literal, so the
 * exhaustive-deps rule cannot check it. That warning is disabled on the effect.
 */
export function useAsyncEffect(run: (isCurrent: () => boolean) => Promise<void>, deps: DependencyList): string | null {
  const [error, setError] = useState<string | null>(null);
  // Drop a stale banner on the render that starts a new request. setState in the
  // effect would paint the old message and then clear it.
  const [requestDeps, setRequestDeps] = useState(deps);
  if (!sameDeps(requestDeps, deps)) {
    setRequestDeps(deps);
    setError(null);
  }

  useEffect(() => {
    let ignore = false;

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
    // Caller-owned deps, and `run` is omitted so a new closure does not refetch forever.
    // eslint-disable-next-line react-hooks/exhaustive-deps -- see useAsyncEffect's comment
  }, deps);

  return error;
}
