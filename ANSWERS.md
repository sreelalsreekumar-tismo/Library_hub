# Day 4 – MediatR, behaviors, validators, error handling

- [x] Directory.Packages.props has MediatR 12.5.0 with a comment explaining the pin.
- [x] No *Service classes remain in Application; controllers only call `sender.Send(...)`.
- [x] POST /api/books with empty title + ISBN "123" → 400, `errors.Title` and `errors.Isbn`.
- [x] POST /api/books with an existing ISBN → 400, `errors.Isbn`.
- [x] POST /api/books → 201 with the real id (verified: id 7).
- [x] GET /api/books/9999 → 404 ProblemDetails with `traceId`.
- [x] Borrowing a book with 0 available copies → 400 "Business rule violated".
- [x] POST /api/loans with `days: 45` → 400; without days → 201, due in 14 days.
- [ ] Login with a wrong password → 401 – **skipped: Day 3 authentication is not in this project.** `UnauthorizedException` and its 401 mapping exist in `GlobalExceptionHandler`.
- [x] Unexpected exception → 500 with generic detail (mapping in `GlobalExceptionHandler`; not triggered in a live run).
- [x] Console shows `Handling BorrowBookCommand` / `Handled BorrowBookCommand in N ms`.
- [x] GET /health/live and /health/ready → Healthy, no token.

## Stretch
- [x] GET /api/books/{id}/catalog with a typed `BookCatalogClient`, `AddStandardResilienceHandler` (2 retries, 2 s attempt, 10 s total) and a fake upstream `/fake-catalog/books/{isbn}` that returns 503 on every second call. The retry shows up in the logs.
