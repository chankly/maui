namespace HSoft.Boardgame.Api.Domain.Exceptions
{
    public class UserAlreadyJoinedGameSessionException : DomainException
    {
        public UserAlreadyJoinedGameSessionException()
            : base("El usuario ya está apuntado a la partida.")
        {
        }
    }
}
