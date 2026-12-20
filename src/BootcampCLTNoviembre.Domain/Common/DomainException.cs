namespace BootcampCLTNoviembre.Domain.Common;

// Se lanza cuando una operación viola una regla de negocio (precio o stock negativos, etc.).
public sealed class DomainException(string message) : Exception(message);
