namespace HSoft.Boardgame.Api.Domain.Exceptions
{
    public class CreatorCannotLeaveOwnGameSessionException : DomainException
    {
        public CreatorCannotLeaveOwnGameSessionException()
            : base("El creador no puede desapuntarse de su propia partida.")
        {
        }
    }
}
