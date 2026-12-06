namespace CaixaMei.Application;

/// <summary>Recurso inexistente ou de outro usuário. A API devolve 404.</summary>
public sealed class NaoEncontradoException(string mensagem) : Exception(mensagem);
