namespace LibraryHub.Application.Common.Exceptions;

// DAY 4 - these live in Application (moved from Api) so handlers can throw them; GlobalExceptionHandler maps them: NotFound -> 404, Conflict -> 409, Unauthorized -> 401.
public class NotFoundException(string message) : Exception(message);

public class ConflictException(string message) : Exception(message);

public class UnauthorizedException(string message) : Exception(message);
