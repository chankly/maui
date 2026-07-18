namespace HSoft.Boardgame.Api.Domain.Exceptions
{
    public class GameSessionFullException : DomainException
    {
        public GameSessionFullException()
            : base("La partida está completa.")
        {
        }
    }
}
