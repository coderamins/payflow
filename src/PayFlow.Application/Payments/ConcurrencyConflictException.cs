namespace PayFlow.Application.Payments;

public sealed class ConcurrencyConflictException(Exception inner) 
    : Exception("The payment was modified by another request.", inner);
