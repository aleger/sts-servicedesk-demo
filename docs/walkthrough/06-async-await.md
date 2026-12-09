# Async and await

Every service method that touches the database is `async Task` and takes a `CancellationToken`. The controller passes the token from the action. EF methods (`ToListAsync`, `SaveChangesAsync`, `MigrateAsync`) receive it.

## What the token is for

When the browser disconnects, or Cloud Run cancels the request, the token fires. The SQL command is aborted instead of running to the end and then writing a response nobody will read. You only get that if you pass the token through. A token you never use is documentation, not behavior.

## Why there is no `.Result`

`.Result` and `.Wait()` block the calling thread. They also wrap exceptions in `AggregateException`, so a 409 becomes a 500 if something catches the wrong type. On older ASP.NET they could deadlock: the thread blocked waiting for the continuation, and the continuation needed that thread. ASP.NET Core has no synchronization context, so the deadlock is less likely. Blocking is still wrong. It ties up a thread-pool thread for the whole round trip to SQL Server. Under load that is how you run out of threads while the CPU is idle.

The planted-bug branch (see `docs/demo/planted-bugs.md`) uses `.Result` on purpose so you can point at it.

## `ConfigureAwait(false)`

You will be asked. In library code that must run on a UI thread or on old ASP.NET, `ConfigureAwait(false)` avoids resuming on the captured context. ASP.NET Core does not capture a context. We do not sprinkle `ConfigureAwait(false)` through the services. It would add noise and not change behavior.

## Async all the way

`QuoteService.ApproveAsync` awaits the load, then calls the synchronous `quote.Approve(...)`. That call is CPU-only: it checks a dictionary and sets properties. It does not need to be async. The I/O around it is async. Do not mark a pure domain method `async` just to look consistent.

`DatabaseBootstrap.ApplyAsync` is async and is awaited from `Program.cs` before `app.Run()`. We do not fire-and-forget the migration.

## Likely questions

**What does `await` actually do?** It registers the rest of the method as a continuation and returns the thread to the pool until the database responds. It is not a thread. It is not parallel by itself. Two awaits in a row are sequential.

**Can I use `Task.Run` to make EF faster?** No. The driver is already asynchronous. `Task.Run` would use another thread to block on `.Result`, which is the same bug with extra steps.
