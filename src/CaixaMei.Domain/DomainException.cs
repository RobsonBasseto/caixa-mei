namespace CaixaMei.Domain;

/// <summary>Violação de uma regra de negócio. A API devolve 400 com a mensagem.</summary>
public sealed class DomainException(string mensagem) : Exception(mensagem);
