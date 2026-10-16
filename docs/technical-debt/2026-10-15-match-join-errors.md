# Match Join Error Classification

Status: recorded; no implementation changes in the agent setup refresh.

Evidence: `src/FulboUY.API/Controllers/MatchController.cs`, in `Join`, catches `InvalidOperationException` and checks `ex.Message.Contains("inscripto")` to choose HTTP 409 rather than HTTP 400.

Risk: changing or translating the exception message can change the HTTP response without changing the underlying business failure. The controller depends on wording instead of an explicit failure category.

Future task: use an agreed typed error or result from Application and map it to the HTTP status in API. Keep the scope minimal and preserve existing client behavior.

Acceptance checks for that future task:

- Duplicate registration returns HTTP 409 independently of error-message wording.
- Other unavailable-match conditions retain their agreed status codes.
- Application behavior tests and an API boundary test verify the distinction.

No fix or new tests were made for this debt in the current task.
