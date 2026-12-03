namespace ReplicaLibrary.Services.Interfaces
{
    public interface IAuthorizationService
    {
        Guid SavePreliminaryAuthorization(Guid userId);
        Guid? GetUserId(Guid preliminaryId);
        void RemovePreliminarySession(Guid preliminaryId);
    }
}
