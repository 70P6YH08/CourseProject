namespace ReplicaLibrary.Services.Interfaces
{
    public interface IAuthService
    {
        Guid SavePreliminaryAuthorization(Guid userId);
        Guid? GetUserId(Guid preliminaryId);
        void RemovePreliminarySession(Guid preliminaryId);
    }
}
